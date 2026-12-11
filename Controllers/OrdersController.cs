using System.Data;
using System.Security.Claims;
using System.Text.Json;
using DuanNet.Data;
using DuanNet.Models;
using DuanNet.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DuanNet.Controllers;

[Authorize(Roles = "Admin,Staff")]
public class OrdersController(
    StoreDbContext db,
    IOrderStatusNotifier orderStatusNotifier,
    ITelegramNotificationService telegramNotificationService,
    IShippingService shippingService,
    IShipperLocationStore shipperLocationStore) : Controller
{
    [HttpGet]
    public async Task<IActionResult> PendingQrCount(CancellationToken ct)
    {
        var count = await db.Orders.AsNoTracking()
            .CountAsync(x => x.StaffUserId == null && x.Status == "Pending", ct);
        return Ok(new { count });
    }

    public async Task<IActionResult> Index(string? status, string? search, DateTime? from, DateTime? to, int? staffId, int page = 1, CancellationToken ct = default)
    {
        var query = db.Orders.AsNoTracking().Include(x => x.StaffUser).AsQueryable();
        var isAdmin = User.IsInRole("Admin");
        if (!isAdmin) query = query.Where(x => x.StaffUserId == CurrentUserId() || x.StaffUserId == null);
        if (!string.IsNullOrWhiteSpace(status) && StatusLabels.All.ContainsKey(status)) query = query.Where(x => x.Status == status);
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(x => x.OrderCode.Contains(search.Trim()) || x.CustomerName.Contains(search.Trim()));
        if (from.HasValue && to.HasValue && from.Value.Date > to.Value.Date) ModelState.AddModelError("", "Ngày bắt đầu phải trước hoặc bằng ngày kết thúc.");
        if (from.HasValue) query = query.Where(x => x.CreatedAt >= StoreClock.VietnamDateToUtc(from.Value));
        if (to.HasValue) query = query.Where(x => x.CreatedAt < StoreClock.VietnamDateToUtc(to.Value.Date.AddDays(1)));
        if (isAdmin && staffId.HasValue)
            query = staffId.Value == 0 ? query.Where(x => x.StaffUserId == null) : query.Where(x => x.StaffUserId == staffId);
        var totalCount = await query.CountAsync(ct);
        const int pageSize = 50;
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);
        ViewBag.SelectedStatus = status; ViewBag.Search = search; ViewBag.From = from?.ToString("yyyy-MM-dd"); ViewBag.To = to?.ToString("yyyy-MM-dd");
        ViewBag.StaffId = staffId; ViewBag.Staff = isAdmin ? await db.StaffUsers.AsNoTracking().Where(x => x.Role == "Staff").OrderBy(x => x.FullName).ToListAsync(ct) : [];
        ViewBag.IsAdmin = isAdmin; ViewBag.Page = page; ViewBag.TotalPages = totalPages; ViewBag.TotalCount = totalCount;
        return View(await query.OrderByDescending(x => x.CreatedAt).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct));
    }

    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var query = db.Orders.AsNoTracking().Include(x => x.Items).Include(x => x.CancelledByStaffUser).AsQueryable();
        if (!User.IsInRole("Admin")) query = query.Where(x => x.StaffUserId == CurrentUserId() || x.StaffUserId == null);
        var order = await query.SingleOrDefaultAsync(x => x.OrderId == id, ct);
        return order is null ? NotFound() : View(order);
    }

    public async Task<IActionResult> Create(CancellationToken ct) => View("Edit", await BuildFormAsync(new SalesOrderEditViewModel(), ct));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SalesOrderEditViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View("Edit", await BuildFormAsync(model, ct));
        var lines = ParseLines(model.LinesJson);
        if (!ValidateLines(lines)) { ModelState.AddModelError(nameof(model.LinesJson), "Chọn ít nhất một món và nhập số lượng hợp lệ."); return View("Edit", await BuildFormAsync(model, ct)); }
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var products = await db.Products.Include(x => x.Category).Where(x => lines!.Select(l => l.ProductId).Contains(x.ProductId)).ToListAsync(ct);
        if (!ProductsAvailable(products, lines!)) { ModelState.AddModelError("", "Món hiện đang tạm hết hoặc đã ngừng bán."); await tx.RollbackAsync(ct); return View("Edit", await BuildFormAsync(model, ct)); }
        var order = new SalesOrder { OrderCode = NewOrderCode(), CustomerName = model.CustomerName.Trim(), Phone = model.Phone.Trim(), Note = model.Note?.Trim(), Status = "Pending", StaffUserId = CurrentUserId(), CreatedAt = DateTime.UtcNow };
        FillItems(order, products, lines!);
        db.Orders.Add(order); await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        TempData["Success"] = "Đã lập phiếu bán hàng.";
        return RedirectToAction(nameof(Details), new { id = order.OrderId });
    }

    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var q = db.Orders.AsNoTracking().Include(x => x.Items).AsQueryable();
        if (!User.IsInRole("Admin")) q = q.Where(x => x.StaffUserId == CurrentUserId());
        var order = await q.SingleOrDefaultAsync(x => x.OrderId == id, ct);
        if (order is null) return NotFound();
        if (order.PaymentStatus == "Paid" || !string.IsNullOrWhiteSpace(order.TrackingNumber))
        { TempData["Error"] = "Không thể sửa phiếu đã thanh toán hoặc đã tạo vận đơn."; return RedirectToAction(nameof(Details), new { id }); }
        if (order.Status != "Pending" && !(User.IsInRole("Admin") && order.Status == "Confirmed")) { TempData["Error"] = "Phiếu này đã khóa chỉnh sửa."; return RedirectToAction(nameof(Details), new { id }); }
        return View(await BuildFormAsync(new SalesOrderEditViewModel { OrderId = id, OrderCode = order.OrderCode, CustomerName = order.CustomerName, Phone = order.Phone, Note = order.Note, LinesJson = JsonSerializer.Serialize(order.Items.Select(i => new CartLineInput { ProductId = i.ProductId, Quantity = i.Quantity })) }, ct));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, SalesOrderEditViewModel model, CancellationToken ct)
    {
        if (id != model.OrderId) return BadRequest();
        if (!ModelState.IsValid) return View(await BuildFormAsync(model, ct));
        var lines = ParseLines(model.LinesJson);
        if (!ValidateLines(lines)) { ModelState.AddModelError(nameof(model.LinesJson), "Chọn ít nhất một món và nhập số lượng hợp lệ."); return View(await BuildFormAsync(model, ct)); }
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var q = db.Orders.Include(x => x.Items).ThenInclude(x => x.Product).AsQueryable();
        if (!User.IsInRole("Admin")) q = q.Where(x => x.StaffUserId == CurrentUserId());
        var order = await q.SingleOrDefaultAsync(x => x.OrderId == id, ct);
        if (order is null) return NotFound();
        if (order.PaymentStatus == "Paid" || !string.IsNullOrWhiteSpace(order.TrackingNumber)) { await tx.RollbackAsync(ct); TempData["Error"] = "Không thể sửa phiếu đã thanh toán hoặc đã tạo vận đơn."; return RedirectToAction(nameof(Details), new { id }); }
        if (order.Status != "Pending" && !(User.IsInRole("Admin") && order.Status == "Confirmed")) { await tx.RollbackAsync(ct); return Forbid(); }
        var products = await db.Products.Include(x => x.Category).Where(x => lines!.Select(l => l.ProductId).Contains(x.ProductId)).ToListAsync(ct);
        if (!ProductsAvailable(products, lines!)) { await tx.RollbackAsync(ct); ModelState.AddModelError("", "Món hiện đang tạm hết hoặc đã ngừng bán."); return View(await BuildFormAsync(model, ct)); }
        foreach (var item in order.Items.ToList()) db.OrderItems.Remove(item);
        order.CustomerName = model.CustomerName.Trim(); order.Phone = model.Phone.Trim(); order.Note = model.Note?.Trim(); order.Total = 0;
        FillItems(order, products, lines!);
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        TempData["Success"] = "Đã cập nhật phiếu bán hàng.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = "Admin,Staff")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, string status, string? cancellationReason, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(status) || !StatusLabels.All.ContainsKey(status)) return BadRequest();
        if (status == "Cancelled" && string.IsNullOrWhiteSpace(cancellationReason))
        {
            TempData["Error"] = "Vui lòng nhập lý do hủy hóa đơn.";
            return RedirectToAction(nameof(Details), new { id });
        }
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var order = await db.Orders.Include(x => x.Items).ThenInclude(x => x.Product).SingleOrDefaultAsync(x => x.OrderId == id, ct);
        if (order is null) return NotFound();
        var isAdmin = User.IsInRole("Admin");
        var isQrOrder = order.StaffUserId is null;
        if (!isAdmin && !isQrOrder)
        {
            await tx.RollbackAsync(ct);
            TempData["Error"] = "Nhân viên chỉ được xử lý đơn khách đặt qua QR.";
            return RedirectToAction(nameof(Details), new { id });
        }
        var allowed = OrderWorkflow.IsAllowedStatusTransition(order.Status, status, isAdmin, isQrOrder);
        if (!allowed) { TempData["Error"] = "Không thể chuyển hóa đơn sang trạng thái này."; return RedirectToAction(nameof(Details), new { id }); }
        if (status == "Completed" && order.PaymentMethod == "BankTransfer" && order.PaymentStatus != "Paid")
        {
            await tx.RollbackAsync(ct);
            TempData["Error"] = "Hãy xác nhận đã nhận tiền chuyển khoản trước khi hoàn tất đơn.";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (status == "Cancelled" && !string.IsNullOrWhiteSpace(order.TrackingNumber)
            && order.DeliveryStatus is > DeliveryStatus.AwaitingPickup)
        {
            await tx.RollbackAsync(ct);
            TempData["Error"] = "Đơn đang được giao, không thể hủy.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var cancelNotes = new List<string>();
        if (status == "Cancelled")
        {
            if (order.PaymentStatus == "Paid")
                cancelNotes.Add("Cần hoàn tiền thủ công cho khách");
            if (!string.IsNullOrWhiteSpace(order.TrackingNumber))
                cancelNotes.Add("Cần hủy vận đơn GHN thủ công");
        }

        order.Status = status;
        order.CancellationReason = status == "Cancelled"
            ? (cancelNotes.Count > 0 ? $"{cancellationReason!.Trim()} ({string.Join("; ", cancelNotes)})" : cancellationReason!.Trim())
            : null;
        order.CancelledByStaffUserId = status == "Cancelled" ? CurrentUserId() : null;
        order.CancelledAt = status == "Cancelled" ? DateTime.UtcNow : null;
        if (status == "Completed")
        {
            order.PaymentStatus = "Paid";
            order.CompletedAt = DateTime.UtcNow;
            await AssignOpenShiftIfMissingAsync(order, ct);
            if (order.FulfillmentType == "Delivery")
                order.DeliveryStatus = DeliveryStatus.Delivered;
        }
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        await orderStatusNotifier.NotifyAsync(order, ct);
        TempData["Success"] = status switch
        {
            "Confirmed" => "Đã xác nhận hóa đơn.",
            "Completed" => "Đã hoàn tất hóa đơn.",
            "Cancelled" => cancelNotes.Count > 0
                ? $"Đã hủy hóa đơn. Lưu ý: {string.Join("; ", cancelNotes)}."
                : "Đã hủy hóa đơn.",
            _ => "Đã cập nhật hóa đơn."
        };
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = "Admin,Staff")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CompleteSale(int id, CancellationToken ct)
    {
        var order = await db.Orders.SingleOrDefaultAsync(x => x.OrderId == id && x.StaffUserId == CurrentUserId(), ct);
        if (order is null) return NotFound();
        if (order.Status != "Pending") return BadRequest();
        order.Status = "Completed";
        order.PaymentMethod = "Cash";
        order.PaymentStatus = "Paid";
        order.CompletedAt = DateTime.UtcNow;
        await AssignOpenShiftIfMissingAsync(order, ct);
        await db.SaveChangesAsync(ct);
        await orderStatusNotifier.NotifyAsync(order, ct);
        TempData["Success"] = "Đã hoàn tất phiếu bán hàng.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = "Admin,Staff")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkReadyForDelivery(int id, CancellationToken ct)
    {
        var order = await db.Orders
            .Include(x => x.Items)
            .SingleOrDefaultAsync(x => x.OrderId == id, ct);
        if (order is null) return NotFound();

        if (!CanManageDelivery(order))
        {
            TempData["Error"] = "Bạn không có quyền xử lý giao hàng cho đơn này.";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (order.FulfillmentType != "Delivery" || order.Status != "Confirmed")
        {
            TempData["Error"] = "Chỉ báo sẵn sàng giao cho đơn giao hàng đã xác nhận.";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (order.PaymentMethod == "BankTransfer" && order.PaymentStatus != "Paid")
        {
            TempData["Error"] = "Hãy xác nhận đã nhận tiền chuyển khoản trước khi tạo vận đơn.";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (string.IsNullOrWhiteSpace(order.TrackingNumber))
        {
            try
            {
                await shippingService.CreateShippingOrder(order, ct);
                await db.Entry(order).ReloadAsync(ct);
            }
            catch (Exception ex) when (ex is InvalidOperationException or HttpRequestException or InvalidDataException)
            {
                TempData["Error"] = $"Chưa tạo được vận đơn GHN: {ex.Message}";
                return RedirectToAction(nameof(Details), new { id });
            }
        }
        else if (order.DeliveryStatus is null)
        {
            order.DeliveryStatus = DeliveryStatus.AwaitingPickup;
            await db.SaveChangesAsync(ct);
        }

        var sentTelegram = await telegramNotificationService.SendReadyForDeliveryNotificationAsync(order, ct);
        await orderStatusNotifier.NotifyAsync(order, ct);
        if (sentTelegram)
            TempData["Success"] = "Đã báo sẵn sàng giao và gửi thông báo về Telegram.";
        else
            TempData["Error"] = "Đã chuyển sang Sẵn sàng giao nhưng CHƯA gửi được Telegram (kiểm tra Telegram:BotToken/ChatId hoặc chạy bằng `dotnet run` ở môi trường Development).";
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = "Admin,Staff")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateDeliveryStatus(int id, DeliveryStatus deliveryStatus, CancellationToken ct)
    {
        if (!Enum.IsDefined(deliveryStatus))
            return BadRequest();

        var order = await db.Orders.SingleOrDefaultAsync(x => x.OrderId == id, ct);
        if (order is null) return NotFound();

        if (!CanManageDelivery(order))
        {
            TempData["Error"] = "Bạn không có quyền cập nhật trạng thái giao hàng cho đơn này.";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (order.FulfillmentType != "Delivery" || order.Status != "Confirmed")
        {
            TempData["Error"] = "Chỉ cập nhật giao hàng cho đơn giao hàng đang xác nhận.";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (!IsAllowedDeliveryTransition(order.DeliveryStatus, deliveryStatus))
        {
            TempData["Error"] = "Không thể chuyển sang trạng thái giao hàng này.";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (deliveryStatus == DeliveryStatus.Delivered
            && order.PaymentMethod == "BankTransfer"
            && order.PaymentStatus != "Paid")
        {
            TempData["Error"] = "Đơn chuyển khoản phải được xác nhận đã nhận tiền trước khi đánh dấu giao thành công.";
            return RedirectToAction(nameof(Details), new { id });
        }

        order.DeliveryStatus = deliveryStatus;
        var markedPaidNow = false;
        if (deliveryStatus == DeliveryStatus.Delivered)
        {
            order.Status = "Completed";
            if (order.PaymentStatus != "Paid")
            {
                order.PaymentStatus = "Paid";
                markedPaidNow = true;
            }
            order.CompletedAt = DateTime.UtcNow;
            await AssignOpenShiftIfMissingAsync(order, ct);
            shipperLocationStore.Remove(id);
        }

        await db.SaveChangesAsync(ct);
        await orderStatusNotifier.NotifyAsync(order, ct);
        if (markedPaidNow)
            await telegramNotificationService.SendPaymentConfirmedNotificationAsync(order, ct);
        TempData["Success"] = deliveryStatus == DeliveryStatus.Delivered
            ? "Đã giao xong và xác nhận ĐÃ THANH TOÁN."
            : $"Đã cập nhật giao hàng: {DeliveryStatusLabels.All.GetValueOrDefault(deliveryStatus, deliveryStatus.ToString())}.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = "Admin,Staff")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAsPaid(int id, CancellationToken ct)
    {
        var order = await db.Orders.SingleOrDefaultAsync(x => x.OrderId == id, ct);
        if (order is null) return NotFound();

        if (!CanManageDelivery(order))
        {
            TempData["Error"] = "Bạn không có quyền xác nhận thanh toán cho đơn này.";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (order.Status == "Cancelled")
        {
            TempData["Error"] = "Không thể xác nhận thanh toán cho đơn đã hủy.";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (order.PaymentStatus != "Paid")
        {
            order.PaymentStatus = "Paid";
            await db.SaveChangesAsync(ct);
            await orderStatusNotifier.NotifyAsync(order, ct);
            await telegramNotificationService.SendPaymentConfirmedNotificationAsync(order, ct);
        }

        TempData["Success"] = "Đã xác nhận đơn hàng ĐÃ THANH TOÁN.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = "Admin,Staff")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateShipperLocation(int id, [FromBody] ShipperLocationInput input, CancellationToken ct)
    {
        if (input is null || double.IsNaN(input.Lat) || double.IsNaN(input.Lng)
            || input.Lat is < -90 or > 90 || input.Lng is < -180 or > 180)
            return BadRequest();

        var order = await db.Orders.AsNoTracking().SingleOrDefaultAsync(x => x.OrderId == id, ct);
        if (order is null) return NotFound();
        if (!CanManageDelivery(order) || order.FulfillmentType != "Delivery")
            return Forbid();

        shipperLocationStore.Set(id, input.Lat, input.Lng);
        await orderStatusNotifier.NotifyShipperLocationAsync(id, input.Lat, input.Lng, ct);
        return Ok(new { ok = true });
    }

    public sealed record ShipperLocationInput(double Lat, double Lng);

    private async Task AssignOpenShiftIfMissingAsync(SalesOrder order, CancellationToken ct)
    {
        if (order.ShiftId.HasValue) return;
        order.ShiftId = await db.SalesShifts.AsNoTracking()
            .Where(x => x.StaffUserId == CurrentUserId() && x.ClosedAt == null)
            .Select(x => (int?)x.ShiftId)
            .SingleOrDefaultAsync(ct);
    }

    private static bool IsAllowedDeliveryTransition(DeliveryStatus? current, DeliveryStatus next) =>
        OrderWorkflow.IsAllowedDeliveryTransition(current, next);

    private bool CanManageDelivery(SalesOrder order) =>
        User.IsInRole("Admin") || order.StaffUserId is null || order.StaffUserId == CurrentUserId();

    private async Task<SalesOrderEditViewModel> BuildFormAsync(SalesOrderEditViewModel model, CancellationToken ct)
    {
        model.Products = await db.Products.AsNoTracking().Where(x => x.IsAvailable && x.Category.IsActive).OrderBy(x => x.Name).ToListAsync(ct);
        return model;
    }
    private int CurrentUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private static List<CartLineInput>? ParseLines(string json) { try { return JsonSerializer.Deserialize<List<CartLineInput>>(json); } catch (JsonException) { return null; } }
    private static bool ValidateLines(List<CartLineInput>? lines) => lines is { Count: > 0 and <= 50 } && lines.All(x => x.ProductId > 0 && x.Quantity is >= 1 and <= 100) && lines.GroupBy(x => x.ProductId).All(g => g.Sum(x => x.Quantity) <= 100) && lines.Select(x => x.ProductId).Distinct().Count() == lines.Count;
    private static bool ProductsAvailable(List<Product> products, List<CartLineInput> lines) => products.Count == lines.Count && products.All(p => p.IsAvailable && p.Category.IsActive);
    private static string NewOrderCode() => $"DN{Guid.NewGuid():N}"[..30].ToUpperInvariant();
    private static void FillItems(SalesOrder order, List<Product> products, List<CartLineInput> lines)
    {
        order.Items.Clear();
        foreach (var product in products) { var qty = lines.Single(x => x.ProductId == product.ProductId).Quantity; order.Items.Add(new SalesOrderItem { ProductId = product.ProductId, ProductName = product.Name, UnitPrice = product.Price, Quantity = qty, LineTotal = product.Price * qty }); }
        order.Total = order.Items.Sum(x => x.LineTotal);
    }
}

public static class StatusLabels
{
    public static readonly IReadOnlyDictionary<string, string> All = new Dictionary<string, string>
    {
        ["Pending"] = "Chờ xác nhận", ["Confirmed"] = "Đã xác nhận", ["Completed"] = "Hoàn tất", ["Cancelled"] = "Đã hủy"
    };
}
