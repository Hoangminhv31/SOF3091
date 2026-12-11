using System.Data;
using System.Text.Json;
using DuanNet.Data;
using DuanNet.Hubs;
using DuanNet.Models;
using DuanNet.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using QRCoder;

namespace DuanNet.Controllers;

public class HomeController(
    StoreDbContext db,
    IConfiguration configuration,
    IOrderStatusNotifier orderStatusNotifier,
    DeliveryAreaService deliveryAreaService,
    ITelegramNotificationService telegramNotificationService,
    ILogger<HomeController> logger) : Controller
{
    public IActionResult Index()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Dashboard");

        ViewBag.MenuUrl = GetPublicMenuUrl();
        return View();
    }

    [HttpGet("/menu")]
    public async Task<IActionResult> Menu(CancellationToken ct)
    {
        var model = new ShopViewModel
        {
            Categories = await db.Categories.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Name).ToListAsync(ct),
            Products = await db.Products.AsNoTracking().Include(x => x.Category)
                .Where(x => x.IsAvailable && x.Category.IsActive).OrderBy(x => x.Category.Name).ThenBy(x => x.Name).ToListAsync(ct)
        };
        return View("Menu", model);
    }

    [HttpGet("/customer")]
    public IActionResult Customer(int? tableNumber)
    {
        return View(new CustomerLandingViewModel
        {
            TableNumber = tableNumber is >= 1 and <= 100 ? tableNumber : null
        });
    }

    [HttpGet("/track-order")]
    public IActionResult TrackOrder() => View(new OrderLookupViewModel());

    [HttpPost("/track-order"), ValidateAntiForgeryToken, EnableRateLimiting("order-lookup")]
    public async Task<IActionResult> TrackOrder(OrderLookupViewModel model, CancellationToken ct)
    {
        model.OrderCode = model.OrderCode?.Trim().ToUpperInvariant() ?? "";
        model.Phone = model.Phone?.Trim() ?? "";
        if (!ModelState.IsValid) return View(model);

        model.SearchCompleted = true;
        model.Result = await db.Orders.AsNoTracking()
            .Include(x => x.Items)
            .SingleOrDefaultAsync(x => x.OrderCode == model.OrderCode && x.Phone == model.Phone, ct);
        ViewBag.PaymentQrUrl = model.Result is not null ? BuildPaymentQrUrl(model.Result) : null;
        return View(model);
    }

    [HttpGet("/track-order/status"), EnableRateLimiting("order-lookup")]
    public async Task<IActionResult> TrackOrderStatus(
        [FromQuery] string code,
        [FromQuery] string phone,
        CancellationToken ct)
    {
        code = code.Trim().ToUpperInvariant();
        phone = phone.Trim();
        if (code.Length is 0 or > 32 || phone.Length is 0 or > 30)
            return BadRequest();

        var order = await db.Orders.AsNoTracking()
            .Where(x => x.OrderCode == code && x.Phone == phone)
            .Select(x => new { x.Status, x.PaymentStatus, x.CancellationReason, x.DeliveryStatus, x.TrackingNumber })
            .SingleOrDefaultAsync(ct);
        return order is null
            ? NotFound()
            : Ok(OrderStatusUpdate.Create(order.Status, order.PaymentStatus, order.CancellationReason, order.DeliveryStatus, order.TrackingNumber));
    }

    public IActionResult Qr()
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(GetPublicMenuUrl(), QRCodeGenerator.ECCLevel.Q);
        return File(new PngByteQRCode(data).GetGraphic(12), "image/png");
    }

    [HttpGet("/Home/StatusCode/{code:int}")]
    public IActionResult StatusCodePage(int code)
    {
        Response.StatusCode = code;
        return View("StatusCode", code);
    }

    private string GetPublicMenuUrl()
    {
        var configured = configuration["PublicBaseUrl"]?.TrimEnd('/');
        return !string.IsNullOrWhiteSpace(configured) ? configured + "/menu" : Url.ActionLink(nameof(Menu)) ?? "/menu";
    }

    [HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("qr-orders")]
    public async Task<IActionResult> PlaceOrder(OrderSubmissionViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) { TempData["Error"] = "Vui lòng nhập đúng tên, số điện thoại và thông tin giỏ hàng."; return RedirectToAction("Index", "Cart"); }
        var fulfillmentType = FulfillmentLabels.All.ContainsKey(model.FulfillmentType) ? model.FulfillmentType : "Pickup";
        var paymentMethod = PaymentLabels.All.ContainsKey(model.PaymentMethod) ? model.PaymentMethod : "Cash";
        if (fulfillmentType == "Delivery")
        {
            if (!deliveryAreaService.IsDeliverable(model.City ?? ""))
            {
                TempData["Error"] = deliveryAreaService.GetUnavailableMessage(string.IsNullOrWhiteSpace(model.City) ? "Chưa chọn" : model.City.Trim());
                return RedirectToAction("Index", "Cart");
            }
            if (string.IsNullOrWhiteSpace(model.DeliveryAddress))
            { TempData["Error"] = "Vui lòng nhập địa chỉ giao hàng."; return RedirectToAction("Index", "Cart"); }
        }
        if (fulfillmentType == "DineIn" && (!model.TableNumber.HasValue || model.TableNumber.Value <= 0))
        { TempData["Error"] = "Vui lòng nhập số bàn hợp lệ."; return RedirectToAction("Index", "Cart"); }
        List<CartLineInput>? lines;
        try { lines = JsonSerializer.Deserialize<List<CartLineInput>>(model.CartJson); }
        catch (JsonException) { lines = null; }
        if (lines is null || lines.Count is 0 or > 30 || lines.Any(x => x.ProductId <= 0 || x.Quantity is < 1 or > 20))
        { TempData["Error"] = "Giỏ hàng không hợp lệ. Vui lòng chọn lại sản phẩm."; return RedirectToAction("Index", "Cart"); }
        var quantities = lines.GroupBy(x => x.ProductId).ToDictionary(x => x.Key, x => x.Sum(y => y.Quantity));
        if (quantities.Values.Any(x => x > 20)) { TempData["Error"] = "Mỗi sản phẩm chỉ được đặt tối đa 20 phần."; return RedirectToAction("Index", "Cart"); }

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var products = await db.Products.Include(x => x.Category).Where(x => quantities.Keys.Contains(x.ProductId)).ToListAsync(ct);
        if (products.Count != quantities.Count || products.Any(x => !x.IsAvailable || !x.Category.IsActive))
        { await tx.RollbackAsync(ct); TempData["Error"] = "Món hiện đang tạm hết hoặc không còn bán. Vui lòng cập nhật giỏ hàng."; return RedirectToAction("Index", "Cart"); }

        var orderCode = $"DN{Guid.NewGuid():N}"[..30].ToUpperInvariant();
        var order = new SalesOrder
        {
            OrderCode = orderCode, CustomerName = model.CustomerName.Trim(), Phone = model.Phone.Trim(),
            Note = string.IsNullOrWhiteSpace(model.Note) ? null : model.Note.Trim(), Status = "Pending",
            PaymentMethod = paymentMethod, PaymentStatus = "Unpaid",
            TransferMemo = paymentMethod == "BankTransfer" ? orderCode : null,
            FulfillmentType = fulfillmentType,
            City = fulfillmentType == "Delivery" ? model.City!.Trim() : null,
            DeliveryAddress = fulfillmentType == "Delivery" ? model.DeliveryAddress!.Trim() : null,
            TableNumber = fulfillmentType == "DineIn" ? model.TableNumber : null,
            CreatedAt = DateTime.UtcNow
        };
        foreach (var p in products)
        {
            var quantity = quantities[p.ProductId];
            order.Items.Add(new SalesOrderItem { ProductId = p.ProductId, ProductName = p.Name, UnitPrice = p.Price, Quantity = quantity, LineTotal = p.Price * quantity });
        }
        order.Total = order.Items.Sum(x => x.LineTotal);
        db.Orders.Add(order); await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        await orderStatusNotifier.NotifyAsync(order, ct);
        try
        {
            await telegramNotificationService.SendOrderNotificationAsync(order, ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Không gửi được thông báo Telegram cho đơn mới {OrderCode}.", order.OrderCode);
        }
        TempData["Success"] = "Đặt hàng thành công. Cửa hàng sẽ xác nhận đơn của bạn.";
        return RedirectToAction(nameof(OrderComplete), new { code = order.OrderCode });
    }

    public async Task<IActionResult> OrderComplete(string? code, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(code)) return NotFound();
        var order = await db.Orders.AsNoTracking().Include(x => x.Items).SingleOrDefaultAsync(x => x.OrderCode == code, ct);
        if (order is null) return NotFound();
        ViewBag.PaymentQrUrl = BuildPaymentQrUrl(order);
        return View(order);
    }

    private string? BuildPaymentQrUrl(SalesOrder order)
    {
        var bankCode = configuration["Payment:BankCode"]?.Trim();
        var accountNumber = configuration["Payment:AccountNumber"]?.Trim();
        var accountName = configuration["Payment:AccountName"]?.Trim();
        if (!string.IsNullOrWhiteSpace(bankCode) && !string.IsNullOrWhiteSpace(accountNumber))
        {
            var amount = Math.Max(0, decimal.Truncate(order.Total));
            var memo = Uri.EscapeDataString(order.TransferMemo ?? order.OrderCode);
            var url = $"https://img.vietqr.io/image/{Uri.EscapeDataString(bankCode)}-{Uri.EscapeDataString(accountNumber)}-compact2.png?amount={amount}&addInfo={memo}";
            if (!string.IsNullOrWhiteSpace(accountName))
                url += $"&accountName={Uri.EscapeDataString(accountName)}";
            return url;
        }

        var staticUrl = configuration["Payment:QrUrl"]?.Trim();
        return string.IsNullOrWhiteSpace(staticUrl) ? null : staticUrl;
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View(new ErrorViewModel { RequestId = HttpContext.TraceIdentifier });
}
