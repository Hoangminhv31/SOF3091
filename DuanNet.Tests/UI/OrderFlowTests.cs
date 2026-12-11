using OpenQA.Selenium;

namespace DuanNet.Tests.UI;

[TestFixture]
public class OrderFlowTests : UiTestBase
{
    [Test, Description("Giỏ hàng trống hiện thông báo 'Giỏ hàng đang trống' và 0 món")]
    public void Cart_WhenEmpty_ShowsEmptyMessage()
    {
        Open("/Cart");
        WaitUntil(() => Find("#cart-empty").Displayed, "Không hiện thông báo giỏ hàng trống");
        Assert.That(Find("#cart-page-count").Text, Is.EqualTo("0"));
    }

    [Test, Description("Chọn giao hàng + thành phố ngoài vùng (Hà Nội) phải hiện cảnh báo không hỗ trợ")]
    public void Cart_DeliveryToUnsupportedCity_ShowsWarning()
    {
        Open("/Cart");
        Find("#FulfillmentType");

        SetSelectValue("FulfillmentType", "Delivery");
        WaitUntil(() => Find("#delivery-address-group").Displayed, "Ô địa chỉ giao hàng không hiện");

        SetSelectValue("City", "Hà Nội");
        WaitUntil(() => Find("#city-unavailable-warning").Displayed, "Không hiện cảnh báo vùng không giao");

        SetSelectValue("City", "TP.HCM");
        WaitUntil(() => !Find("#city-unavailable-warning").Displayed, "Cảnh báo không biến mất khi chọn TP.HCM");
    }

    [Test, Description("Tra cứu mã đơn không tồn tại phải báo 'Không tìm thấy đơn phù hợp'")]
    public void TrackOrder_WithUnknownCode_ShowsNotFound()
    {
        Open("/track-order");
        Type("#OrderCode", "KHONG-CO-DON-NAY");
        Type("#Phone", "0900000000");
        Click("button.button-primary[type=submit]");

        WaitUntil(() => Find(".notice-error").Text.Contains("Không tìm thấy đơn phù hợp"),
            "Không thấy thông báo không tìm thấy đơn");
    }

    [Test, Description("Form tra cứu đơn có đủ 2 ô: Mã đơn hàng và Số điện thoại")]
    public void TrackOrder_PageShowsForm()
    {
        Open("/track-order");
        Assert.Multiple(() =>
        {
            Assert.That(Find("#OrderCode").Displayed, Is.True);
            Assert.That(Find("#Phone").Displayed, Is.True);
            Assert.That(Driver.Title, Does.Contain("Tra cứu đơn hàng"));
        });
    }
}
