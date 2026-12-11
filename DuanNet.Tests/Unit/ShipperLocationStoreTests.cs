using DuanNet.Services;

namespace DuanNet.Tests.Unit;

[TestFixture]
public class ShipperLocationStoreTests
{
    [Test, Description("Đơn chưa có vị trí shipper → Get trả về null")]
    public void Get_UnknownOrder_ReturnsNull() =>
        Assert.That(new ShipperLocationStore().Get(999), Is.Null);

    [Test, Description("Set rồi Get trả về đúng toạ độ và thời gian cập nhật gần hiện tại")]
    public void SetThenGet_ReturnsLocation()
    {
        var store = new ShipperLocationStore();
        store.Set(1, 10.7769, 106.7009);

        var location = store.Get(1);
        Assert.That(location, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(location!.Lat, Is.EqualTo(10.7769));
            Assert.That(location.Lng, Is.EqualTo(106.7009));
            Assert.That(location.UpdatedAtUtc, Is.EqualTo(DateTime.UtcNow).Within(TimeSpan.FromSeconds(5)));
        });
    }

    [Test, Description("Set lần hai ghi đè vị trí cũ")]
    public void Set_Twice_OverwritesPreviousLocation()
    {
        var store = new ShipperLocationStore();
        store.Set(1, 1, 1);
        store.Set(1, 2, 3);
        Assert.That(store.Get(1)!.Lat, Is.EqualTo(2));
    }

    [Test, Description("Remove xoá vị trí; Remove đơn không tồn tại không gây lỗi")]
    public void Remove_DeletesLocation_AndIsSafeForUnknown()
    {
        var store = new ShipperLocationStore();
        store.Set(5, 1, 1);
        store.Remove(5);
        Assert.Multiple(() =>
        {
            Assert.That(store.Get(5), Is.Null);
            Assert.DoesNotThrow(() => store.Remove(12345));
        });
    }

    [Test, Description("Mỗi đơn hàng lưu vị trí riêng, không lẫn nhau")]
    public void DifferentOrders_AreIndependent()
    {
        var store = new ShipperLocationStore();
        store.Set(1, 1, 1);
        store.Set(2, 9, 9);
        Assert.Multiple(() =>
        {
            Assert.That(store.Get(1)!.Lat, Is.EqualTo(1));
            Assert.That(store.Get(2)!.Lat, Is.EqualTo(9));
        });
    }
}
