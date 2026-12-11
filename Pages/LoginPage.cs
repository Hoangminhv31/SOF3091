using OpenQA.Selenium;

namespace SOF3091.Pages;

public class LoginPage : BasePage
{
    private readonly By oTaiKhoan = By.Id("user-name");
    private readonly By oMatKhau  = By.Id("password");
    private readonly By nutLogin  = By.Id("login-button");
    private readonly By loi       = By.CssSelector("[data-test='error']");

    public LoginPage(IWebDriver d) : base(d) { }

    /// <summary>Đăng nhập. Hiệu ứng hợp lệ: sang trang Products HOẶC hiện thông báo lỗi.</summary>
    public InventoryPage DangNhap(string taiKhoan, string matKhau)
    {
        Nhap(oTaiKhoan, taiKhoan);
        Nhap(oMatKhau, matKhau);
        Click(nutLogin, d => d.Url.Contains("inventory", StringComparison.OrdinalIgnoreCase)
                             || d.FindElements(loi).Count > 0);
        return new InventoryPage(driver);
    }

    public string LayThongBaoLoi() => LayChu(loi);

    public bool DaHienThiForm() => CoPhanTu(oTaiKhoan) && CoPhanTu(nutLogin);
}
