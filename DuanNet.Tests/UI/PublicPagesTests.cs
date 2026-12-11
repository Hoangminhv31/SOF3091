using OpenQA.Selenium;

namespace DuanNet.Tests.UI;

[TestFixture]
public class PublicPagesTests : UiTestBase
{
    [Test, Description("Trang chủ mở được, có tiêu đề Mộc và không lỗi máy chủ")]
    public void HomePage_Loads()
    {
        Open("/");
        Assert.That(Driver.Title, Does.Contain("Mộc"), "Tiêu đề trang chủ phải chứa 'Mộc'");
        Assert.That(Driver.PageSource, Does.Not.Contain("An unhandled exception"));
    }

    [Test, Description("Trang /menu hiển thị tiêu đề 'Thực đơn' và banner MỘC MARKET")]
    public void MenuPage_ShowsHero()
    {
        Open("/menu");
        Assert.That(Driver.Title, Does.Contain("Thực đơn"));
        Assert.That(Find(".hero-copy h1").Text, Is.EqualTo("MỘC MARKET"));
    }

    [Test, Description("Trang /customer có đúng 3 thẻ: Thực đơn, Giỏ hàng, Tra cứu đơn")]
    public void CustomerPage_HasThreeCards()
    {
        Open("/customer");
        Find(".customer-portal-card");
        Assert.That(Driver.FindElements(By.CssSelector(".customer-portal-card")), Has.Count.EqualTo(3));
    }

    [Test, Description("Bấm thẻ 'Thực đơn' ở trang /customer chuyển sang /menu")]
    public void CustomerPage_MenuCard_NavigatesToMenu()
    {
        Open("/customer");
        DismissPaymentDialogIfOpen();
        Click(".customer-portal-card");
        WaitUntil(() => CurrentPath == "/menu", "Không chuyển sang trang /menu");
    }

    [Test, Description("Trang /Dashboard yêu cầu đăng nhập, chưa đăng nhập phải chuyển về /Auth/Login")]
    public void Dashboard_WithoutLogin_RedirectsToLogin()
    {
        Open("/Dashboard");
        WaitUntil(() => CurrentPath.Equals("/Auth/Login", StringComparison.OrdinalIgnoreCase),
            "Dashboard không chuyển về trang đăng nhập");
    }

    [Test, Explicit("Cố ý làm lỗi để kiểm tra việc tự chụp ảnh. Chọn riêng test này trong Test Explorer rồi chạy."),
     Description("DEMO: cố ý lỗi để xem ảnh chụp tự động xuất hiện trong báo cáo")]
    public void Demo_IntentionalFailure_ProducesScreenshot()
    {
        Open("/menu");
        Assert.That(Find(".hero-copy h1").Text, Is.EqualTo("CHỮ NÀY CỐ TÌNH SAI"));
    }
}
