namespace DuanNet.Tests.UI;

[TestFixture]
public class LoginTests : UiTestBase
{
    [Test, Description("Trang đăng nhập có ô tên đăng nhập, mật khẩu và nút Đăng nhập")]
    public void LoginPage_ShowsForm()
    {
        Open("/Auth/Login");
        Assert.Multiple(() =>
        {
            Assert.That(Find("#UserName").Displayed, Is.True, "Thiếu ô Tên đăng nhập");
            Assert.That(Find("#Password").Displayed, Is.True, "Thiếu ô Mật khẩu");
            Assert.That(Find("button.login-submit").Text, Does.Contain("Đăng nhập"));
        });
    }

    [Test, Description("Nút 'Hiện' đổi ô mật khẩu sang dạng văn bản, bấm lại thì ẩn")]
    public void PasswordToggle_ShowsAndHidesPassword()
    {
        Open("/Auth/Login");
        Type("#Password", "Abc12345");
        Assert.That(Find("#Password").GetAttribute("type"), Is.EqualTo("password"));

        Click("[data-password-toggle]");
        Assert.That(Find("#Password").GetAttribute("type"), Is.EqualTo("text"));
        Assert.That(Find("[data-password-toggle]").Text, Is.EqualTo("Ẩn"));

        Click("[data-password-toggle]");
        Assert.That(Find("#Password").GetAttribute("type"), Is.EqualTo("password"));
    }

    [Test, Description("Sai tên đăng nhập / mật khẩu phải hiện thông báo lỗi")]
    public void Login_WithWrongCredentials_ShowsError()
    {
        Open("/Auth/Login");
        Type("#UserName", "khong_ton_tai_" + Guid.NewGuid().ToString("N")[..6]);
        Type("#Password", "SaiMatKhau@123");
        Click("button.login-submit");

        WaitUntil(() => Find(".validation-summary").Text.Contains("Tên đăng nhập hoặc mật khẩu không đúng"),
            "Không thấy thông báo sai đăng nhập");
    }

    [Test, Description("Đăng nhập đúng tài khoản admin thì vào Dashboard (cần DUANNET_ADMIN_USER/PASS)")]
    public void Login_WithValidAdmin_GoesToDashboard()
    {
        if (UiSettings.AdminUser is null || UiSettings.AdminPass is null)
            Assert.Ignore("Chưa khai báo DUANNET_ADMIN_USER / DUANNET_ADMIN_PASS trong test.runsettings.");

        Open("/Auth/Login");
        Type("#UserName", UiSettings.AdminUser!);
        Type("#Password", UiSettings.AdminPass!);
        Click("button.login-submit");

        WaitUntil(() => CurrentPath.StartsWith("/Dashboard", StringComparison.OrdinalIgnoreCase),
            "Đăng nhập xong nhưng không vào Dashboard");
    }
}
