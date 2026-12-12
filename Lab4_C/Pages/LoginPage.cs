using OpenQA.Selenium;

namespace FirstTests.Pages;

public class LoginPage : BasePage
{
    private readonly By oTaiKhoan = By.Id("user-name");
    private readonly By oMatKhau  = By.Id("password");
    private readonly By nutLogin  = By.Id("login-button");
    private readonly By loi       = By.CssSelector("h3[data-test='error']");

    public LoginPage(IWebDriver d) : base(d) { }

    /// <summary>Hành vi chuyển trang -> trả về TRANG TIẾP THEO.</summary>
    public InventoryPage DangNhap(string tk, string mk)
    {
        Nhap(oTaiKhoan, tk);
        Nhap(oMatKhau, mk);
        Bam(nutLogin);
        return new InventoryPage(driver);
    }

    public string LayThongBaoLoi() => Tim(loi).Text;
}
