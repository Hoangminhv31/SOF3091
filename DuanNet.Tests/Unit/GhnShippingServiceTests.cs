using DuanNet.Data;
using DuanNet.Models;
using DuanNet.Options;
using DuanNet.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DuanNet.Tests.Unit;

[TestFixture]
public class GhnShippingServiceTests
{
    private sealed class FakeNotifier : IOrderStatusNotifier
    {
        public int NotifyCount { get; private set; }
        public Task NotifyAsync(SalesOrder order, CancellationToken cancellationToken = default)
        {
            NotifyCount++;
            return Task.CompletedTask;
        }
        public Task NotifyShipperLocationAsync(int orderId, double lat, double lng, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private StoreDbContext _db = null!;
    private FakeNotifier _notifier = null!;
    private GhnShippingService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _db = TestDb.Create();
        _notifier = new FakeNotifier();
        _service = new GhnShippingService(
            new HttpClient(),
            _db,
            Microsoft.Extensions.Options.Options.Create(new GhnShippingOptions { DemoMode = true }),
            _notifier,
            NullLogger<GhnShippingService>.Instance);
    }

    [TearDown]
    public void TearDown()
    {
        _service = null!;
        _db.Dispose();
    }

    private SalesOrder AddOrder(string tracking = "GHN123", DeliveryStatus? status = null)
    {
        var order = new SalesOrder
        {
            OrderCode = "MC-" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant(),
            CustomerName = "Khách",
            Phone = "0900000000",
            FulfillmentType = "Delivery",
            ShippingProvider = "GHN",
            TrackingNumber = tracking,
            DeliveryStatus = status,
            CreatedAt = DateTime.UtcNow
        };
        _db.Orders.Add(order);
        _db.SaveChanges();
        return order;
    }

    [TestCase("ready_to_pick", DeliveryStatus.AwaitingPickup)]
    [TestCase("picked", DeliveryStatus.PickedUp)]
    [TestCase("delivering", DeliveryStatus.InTransit)]
    [TestCase("delivered", DeliveryStatus.Delivered)]
    [TestCase("delivery_fail", DeliveryStatus.DeliveryFailed)]
    [TestCase("returned", DeliveryStatus.Returned)]
    [TestCase("cancel", DeliveryStatus.Cancelled)]
    [TestCase("  DELIVERED  ", DeliveryStatus.Delivered)]
    [Description("Ánh xạ trạng thái của GHN sang DeliveryStatus của hệ thống (không phân biệt hoa thường)")]
    public async Task MapAndUpdate_KnownProviderStatus_UpdatesOrder(string providerStatus, DeliveryStatus expected)
    {
        var order = AddOrder();

        var changed = await _service.MapAndUpdateStatusAsync("GHN123", providerStatus);

        Assert.Multiple(() =>
        {
            Assert.That(changed, Is.True);
            Assert.That(_db.Orders.Single(x => x.OrderId == order.OrderId).DeliveryStatus, Is.EqualTo(expected));
            Assert.That(_notifier.NotifyCount, Is.EqualTo(1), "Phải thông báo realtime đúng 1 lần");
        });
    }

    [Test, Description("Trạng thái không đổi → trả về false và không gửi thông báo")]
    public async Task MapAndUpdate_SameStatus_ReturnsFalse_AndDoesNotNotify()
    {
        AddOrder(status: DeliveryStatus.InTransit);

        var changed = await _service.MapAndUpdateStatusAsync("GHN123", "delivering");

        Assert.Multiple(() =>
        {
            Assert.That(changed, Is.False);
            Assert.That(_notifier.NotifyCount, Is.Zero);
        });
    }

    [Test, Description("Giao thất bại → lưu lý do (đã cắt khoảng trắng)")]
    public async Task MapAndUpdate_DeliveryFailed_StoresTrimmedReason()
    {
        var order = AddOrder();

        await _service.MapAndUpdateStatusAsync("GHN123", "delivery_fail", "  Khách không nghe máy  ");

        Assert.That(_db.Orders.Single(x => x.OrderId == order.OrderId).ShippingFailureReason, Is.EqualTo("Khách không nghe máy"));
    }

    [Test, Description("Trạng thái lạ từ đối tác → ArgumentException")]
    public void MapAndUpdate_UnknownProviderStatus_Throws()
    {
        AddOrder();
        Assert.ThrowsAsync<ArgumentException>(() => _service.MapAndUpdateStatusAsync("GHN123", "trang_thai_la"));
    }

    [Test, Description("Mã vận đơn không tồn tại → KeyNotFoundException")]
    public void MapAndUpdate_UnknownTrackingNumber_Throws()
    {
        AddOrder();
        Assert.ThrowsAsync<KeyNotFoundException>(() => _service.MapAndUpdateStatusAsync("KHONG-CO", "delivered"));
    }
}
