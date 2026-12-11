using DuanNet.Services;

namespace DuanNet.Tests.Unit;

[TestFixture]
public class DeliveryAreaServiceTests
{
    private readonly DeliveryAreaService _service = new();

    [TestCase("TP.HCM")]
    [TestCase("TP. Hồ Chí Minh")]
    [TestCase("Đồng Nai")]
    [TestCase("Bình Dương")]
    [TestCase("  Đồng Nai  ")]
    [TestCase("bình dương")]
    [Description("Các tỉnh/thành trong vùng giao hàng (không phân biệt hoa thường, bỏ khoảng trắng thừa)")]
    public void IsDeliverable_SupportedCity_ReturnsTrue(string city) =>
        Assert.That(_service.IsDeliverable(city), Is.True);

    [TestCase("Hà Nội")]
    [TestCase("Đà Nẵng")]
    [TestCase("")]
    [TestCase("   ")]
    [Description("Tỉnh/thành ngoài vùng hoặc rỗng thì không giao")]
    public void IsDeliverable_UnsupportedOrBlank_ReturnsFalse(string city) =>
        Assert.That(_service.IsDeliverable(city), Is.False);

    [Test, Description("Thông báo không giao được có tên thành phố và danh sách khu vực hỗ trợ")]
    public void GetUnavailableMessage_ContainsCityAndSupportedAreas()
    {
        var message = _service.GetUnavailableMessage("Hà Nội");
        Assert.Multiple(() =>
        {
            Assert.That(message, Does.Contain("Hà Nội"));
            Assert.That(message, Does.Contain(DeliveryAreaService.SupportedAreasLabel));
        });
    }

    [Test, Description("Danh sách thành phố demo chứa các vùng giao được")]
    public void DemoCityOptions_ContainsSupportedCities() =>
        Assert.That(DeliveryAreaService.DemoCityOptions, Does.Contain("TP.HCM").And.Contain("Đồng Nai").And.Contain("Bình Dương"));
}
