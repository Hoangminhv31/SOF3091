using System.Net.Http.Json;
using System.Text.Json;
using DuanNet.Data;
using DuanNet.Models;
using DuanNet.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DuanNet.Services;

public sealed class GhnShippingService(
    HttpClient httpClient,
    StoreDbContext db,
    IOptions<GhnShippingOptions> options,
    IOrderStatusNotifier orderStatusNotifier,
    ILogger<GhnShippingService> logger) : IShippingService
{
    private const string ProviderName = "GHN";

    public async Task<string> CreateShippingOrder(SalesOrder order, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(order);

        var existingOrder = await db.Orders.AsNoTracking()
            .Include(x => x.Items)
            .SingleOrDefaultAsync(x => x.OrderId == order.OrderId, cancellationToken);

        if (existingOrder is null)
            throw new KeyNotFoundException($"Không tìm thấy đơn hàng {order.OrderId}.");
        if (existingOrder.FulfillmentType != "Delivery" || string.IsNullOrWhiteSpace(existingOrder.DeliveryAddress))
            throw new InvalidOperationException("Chỉ tạo vận đơn cho đơn giao hàng có địa chỉ hợp lệ.");
        if (existingOrder.Status != "Confirmed" || existingOrder.Items.Count == 0)
            throw new InvalidOperationException("Chỉ tạo vận đơn cho đơn đã xác nhận và có ít nhất một sản phẩm.");
        if (!string.IsNullOrWhiteSpace(existingOrder.TrackingNumber))
            throw new InvalidOperationException("Đơn hàng đã có mã vận đơn.");

        var claimTime = DateTime.UtcNow;
        var claimed = await db.Orders
            .Where(x => x.OrderId == order.OrderId
                && x.TrackingNumber == null
                && (x.ShippingCreationStartedAt == null || x.ShippingCreationStartedAt < claimTime.AddMinutes(-10)))
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(x => x.ShippingCreationStartedAt, claimTime),
                cancellationToken);
        if (claimed == 0)
            throw new InvalidOperationException("Đơn hàng đang được tạo vận đơn hoặc đã có mã vận đơn.");

        var persisted = false;
        try
        {
            var savedOrder = await db.Orders
                .Include(x => x.Items)
                .SingleAsync(x => x.OrderId == order.OrderId, cancellationToken);
            if (savedOrder.FulfillmentType != "Delivery" || string.IsNullOrWhiteSpace(savedOrder.DeliveryAddress)
                || savedOrder.Status != "Confirmed" || savedOrder.Items.Count == 0)
                throw new InvalidOperationException("Đơn hàng không còn đủ điều kiện để tạo vận đơn.");

            var settings = options.Value;
            string trackingNumber;
            decimal? shippingFee;
            if (settings.DemoMode)
            {
                trackingNumber = $"DEMO-{Guid.NewGuid():N}"[..18].ToUpperInvariant();
                shippingFee = 15000m;
                logger.LogInformation("Đã tạo vận đơn demo {TrackingNumber} cho đơn {OrderCode}.", trackingNumber, savedOrder.OrderCode);
            }
            else
            {
                if (!Uri.TryCreate(settings.BaseUrl, UriKind.Absolute, out var baseUri) ||
                    baseUri.Scheme != Uri.UriSchemeHttps ||
                    string.IsNullOrWhiteSpace(settings.Token) ||
                    string.IsNullOrWhiteSpace(settings.ShopId) ||
                    string.IsNullOrWhiteSpace(settings.CreateOrderPath))
                {
                    throw new InvalidOperationException("Cấu hình tích hợp GHN chưa đầy đủ.");
                }

                var baseAddress = new Uri(settings.BaseUrl.EndsWith('/') ? settings.BaseUrl : settings.BaseUrl + '/');
                if (Uri.TryCreate(settings.CreateOrderPath, UriKind.Absolute, out _)
                    || !Uri.TryCreate(settings.CreateOrderPath.TrimStart('/'), UriKind.Relative, out var relativePath))
                    throw new InvalidOperationException("Đường dẫn tạo vận đơn GHN phải là đường dẫn tương đối.");

                var requestUri = new Uri(baseAddress, relativePath);
                if (requestUri.Scheme != Uri.UriSchemeHttps
                    || !string.Equals(requestUri.Host, baseUri.Host, StringComparison.OrdinalIgnoreCase)
                    || requestUri.Port != baseUri.Port)
                    throw new InvalidOperationException("Đường dẫn tạo vận đơn GHN phải dùng cùng máy chủ HTTPS đã cấu hình.");
                using var request = new HttpRequestMessage(HttpMethod.Post, requestUri);
                request.Headers.TryAddWithoutValidation("Token", settings.Token);
                request.Headers.TryAddWithoutValidation("ShopId", settings.ShopId);
                request.Content = JsonContent.Create(new
                {
                    client_order_code = savedOrder.OrderCode,
                    to_name = savedOrder.CustomerName,
                    to_phone = savedOrder.Phone,
                    to_address = savedOrder.DeliveryAddress,
                    cod_amount = savedOrder.PaymentStatus == "Paid" ? 0 : savedOrder.Total,
                    items = savedOrder.Items.Select(item => new
                    {
                        name = item.ProductName,
                        quantity = item.Quantity,
                        price = item.UnitPrice
                    })
                });

                try
                {
                    using var response = await httpClient.SendAsync(request, cancellationToken);
                    response.EnsureSuccessStatusCode();
                    await using var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);
                    using var document = await JsonDocument.ParseAsync(responseStream, cancellationToken: cancellationToken);
                    var data = document.RootElement.TryGetProperty("data", out var dataElement)
                        ? dataElement
                        : document.RootElement;

                    trackingNumber = ReadString(data, "order_code")
                        ?? ReadString(data, "trackingNumber")
                        ?? throw new InvalidDataException("Phản hồi GHN không có mã vận đơn.");
                    if (string.IsNullOrWhiteSpace(trackingNumber))
                        throw new InvalidDataException("Phản hồi GHN không có mã vận đơn hợp lệ.");
                    shippingFee = ReadDecimal(data, "total_fee") ?? ReadDecimal(data, "shippingFee");
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                    logger.LogError("Yêu cầu tạo vận đơn GHN hết thời gian chờ cho đơn {OrderCode}.", savedOrder.OrderCode);
                    throw new HttpRequestException("Yêu cầu tạo vận đơn GHN hết thời gian chờ.");
                }
                catch (HttpRequestException exception)
                {
                    logger.LogError(exception, "GHN không tạo được vận đơn cho đơn {OrderCode}.", savedOrder.OrderCode);
                    throw;
                }
                catch (JsonException exception)
                {
                    logger.LogError(exception, "GHN trả về JSON không hợp lệ cho đơn {OrderCode}.", savedOrder.OrderCode);
                    throw new InvalidDataException("Phản hồi từ GHN không hợp lệ.", exception);
                }
                catch (InvalidDataException exception)
                {
                    logger.LogError(exception, "GHN trả về dữ liệu vận đơn không hợp lệ cho đơn {OrderCode}.", savedOrder.OrderCode);
                    throw;
                }
            }

            savedOrder.ShippingProvider = ProviderName;
            savedOrder.TrackingNumber = trackingNumber;
            savedOrder.ShippingFee = shippingFee;
            savedOrder.DeliveryStatus = DeliveryStatus.AwaitingPickup;
            savedOrder.ShippingFailureReason = null;
            savedOrder.ShippingCreationStartedAt = null;
            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException exception)
            {
                logger.LogError(exception, "Không lưu được mã vận đơn {TrackingNumber} cho đơn {OrderCode}.", trackingNumber, savedOrder.OrderCode);
                throw;
            }
            persisted = true;
            return trackingNumber;
        }
        finally
        {
            if (!persisted)
            {
                await db.Orders
                    .Where(x => x.OrderId == order.OrderId
                        && x.TrackingNumber == null
                        && x.ShippingCreationStartedAt == claimTime)
                    .ExecuteUpdateAsync(
                        setters => setters.SetProperty(x => x.ShippingCreationStartedAt, (DateTime?)null),
                        CancellationToken.None);
            }
        }
    }

    public async Task<bool> MapAndUpdateStatusAsync(
        string trackingNumber,
        string providerStatus,
        string? failureReason = null,
        CancellationToken cancellationToken = default)
    {
        var mappedStatus = MapStatus(providerStatus);
        var order = await db.Orders.SingleOrDefaultAsync(
            x => x.ShippingProvider == ProviderName && x.TrackingNumber == trackingNumber,
            cancellationToken);

        if (order is null)
            throw new KeyNotFoundException("Không tìm thấy đơn hàng theo mã vận đơn.");
        if (order.DeliveryStatus == mappedStatus)
            return false;

        order.DeliveryStatus = mappedStatus;
        if (mappedStatus == DeliveryStatus.DeliveryFailed && !string.IsNullOrWhiteSpace(failureReason))
            order.ShippingFailureReason = failureReason.Trim();

        await db.SaveChangesAsync(cancellationToken);
        await orderStatusNotifier.NotifyAsync(order, cancellationToken);
        return true;
    }

    private static DeliveryStatus MapStatus(string providerStatus) =>
        providerStatus.Trim().ToLowerInvariant() switch
        {
            "ready_to_pick" or "waiting_for_pickup" or "pending_pickup" or "picking" => DeliveryStatus.AwaitingPickup,
            "picked" or "picked_up" => DeliveryStatus.PickedUp,
            "delivering" or "transporting" or "in_transit" or "storing" => DeliveryStatus.InTransit,
            "delivered" or "delivered_success" => DeliveryStatus.Delivered,
            "delivery_fail" or "delivery_failed" or "undeliverable" => DeliveryStatus.DeliveryFailed,
            "return" or "returning" or "returned" or "waiting_to_return" => DeliveryStatus.Returned,
            "cancel" or "cancelled" or "canceled" => DeliveryStatus.Cancelled,
            _ => throw new ArgumentException("Trạng thái vận chuyển từ đối tác không được hỗ trợ.", nameof(providerStatus))
        };

    private static string? ReadString(JsonElement element, string propertyName) =>
        element.ValueKind == JsonValueKind.Object &&
        element.TryGetProperty(propertyName, out var value) &&
        value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static decimal? ReadDecimal(JsonElement element, string propertyName) =>
        element.ValueKind == JsonValueKind.Object &&
        element.TryGetProperty(propertyName, out var value) &&
        value.TryGetDecimal(out var result)
            ? result
            : null;
}
