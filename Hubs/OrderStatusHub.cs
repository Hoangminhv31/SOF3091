using DuanNet.Controllers;
using DuanNet.Data;
using DuanNet.Models;
using DuanNet.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace DuanNet.Hubs;

[AllowAnonymous]
public sealed class OrderStatusHub(StoreDbContext db, IShipperLocationStore shipperLocationStore) : Hub
{
    private const string FailedAttemptsKey = "WatchOrderFailedAttempts";
    private const int MaxFailedAttempts = 10;

    public async Task<OrderStatusUpdate?> WatchOrder(string code, string phone)
    {
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(phone))
        {
            RecordFailedAttempt();
            return null;
        }

        code = code.Trim().ToUpperInvariant();
        phone = phone.Trim();
        if (code.Length > 32 || phone.Length > 30)
        {
            RecordFailedAttempt();
            return null;
        }

        var orderId = await db.Orders.AsNoTracking()
            .Where(x => x.OrderCode == code && x.Phone == phone)
            .Select(x => (int?)x.OrderId)
            .SingleOrDefaultAsync(Context.ConnectionAborted);
        if (!orderId.HasValue)
        {
            RecordFailedAttempt();
            return null;
        }

        Context.Items[FailedAttemptsKey] = 0;

        await Groups.AddToGroupAsync(Context.ConnectionId, OrderStatusNotifier.GroupName(orderId.Value), Context.ConnectionAborted);

        var order = await db.Orders.AsNoTracking()
            .Where(x => x.OrderId == orderId.Value)
            .Select(x => new { x.Status, x.PaymentStatus, x.CancellationReason, x.DeliveryStatus, x.TrackingNumber })
            .SingleOrDefaultAsync(Context.ConnectionAborted);

        if (order is null)
            return null;

        var loc = shipperLocationStore.Get(orderId.Value);
        return OrderStatusUpdate.Create(
            order.Status,
            order.PaymentStatus,
            order.CancellationReason,
            order.DeliveryStatus,
            order.TrackingNumber,
            loc?.Lat,
            loc?.Lng);
    }

    private void RecordFailedAttempt()
    {
        var attempts = Context.Items.TryGetValue(FailedAttemptsKey, out var value) && value is int count ? count + 1 : 1;
        Context.Items[FailedAttemptsKey] = attempts;
        if (attempts >= MaxFailedAttempts)
            Context.Abort();
    }
}

/// <summary>Current order state returned to a customer who has verified the order code and phone.</summary>
public sealed record OrderStatusUpdate(
    string Status,
    string StatusLabel,
    string PaymentStatus,
    string PaymentStatusLabel,
    string? CancellationReason,
    string? DeliveryStatus,
    string? DeliveryStatusLabel,
    string? TrackingNumber,
    double? ShipperLat,
    double? ShipperLng)
{
    public static OrderStatusUpdate Create(
        string status,
        string paymentStatus,
        string? cancellationReason,
        DeliveryStatus? deliveryStatus = null,
        string? trackingNumber = null,
        double? shipperLat = null,
        double? shipperLng = null) =>
        new(
            status,
            StatusLabels.All.GetValueOrDefault(status, status),
            paymentStatus,
            PaymentStatusLabels.All.GetValueOrDefault(paymentStatus, paymentStatus),
            cancellationReason,
            deliveryStatus?.ToString(),
            deliveryStatus.HasValue ? DeliveryStatusLabels.All.GetValueOrDefault(deliveryStatus.Value, deliveryStatus.Value.ToString()) : null,
            trackingNumber,
            shipperLat,
            shipperLng);
}
