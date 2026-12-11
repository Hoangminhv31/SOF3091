using DuanNet.Hubs;
using DuanNet.Models;
using Microsoft.AspNetCore.SignalR;

namespace DuanNet.Services;

public interface IOrderStatusNotifier
{
    Task NotifyAsync(SalesOrder order, CancellationToken cancellationToken = default);
    Task NotifyShipperLocationAsync(int orderId, double lat, double lng, CancellationToken cancellationToken = default);
}

public sealed class OrderStatusNotifier(IHubContext<OrderStatusHub> hubContext, IShipperLocationStore shipperLocationStore) : IOrderStatusNotifier
{
    public Task NotifyAsync(SalesOrder order, CancellationToken cancellationToken = default)
    {
        var loc = shipperLocationStore.Get(order.OrderId);
        return hubContext.Clients
            .Group(GroupName(order.OrderId))
            .SendAsync(
                "OrderUpdated",
                OrderStatusUpdate.Create(
                    order.Status,
                    order.PaymentStatus,
                    order.CancellationReason,
                    order.DeliveryStatus,
                    order.TrackingNumber,
                    loc?.Lat,
                    loc?.Lng),
                cancellationToken);
    }

    public Task NotifyShipperLocationAsync(int orderId, double lat, double lng, CancellationToken cancellationToken = default) =>
        hubContext.Clients
            .Group(GroupName(orderId))
            .SendAsync("ShipperLocationUpdated", new { lat, lng, updatedAtUtc = DateTime.UtcNow }, cancellationToken);

    internal static string GroupName(int orderId) => $"order-status-{orderId}";
}
