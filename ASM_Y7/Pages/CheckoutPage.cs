using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;

namespace FirstTests.Pages;

/// <summary>Gom 3 bước thanh toán: nhập thông tin -> xác nhận (overview) -> hoàn tất.</summary>
public class CheckoutPage : BasePage
{
    private readonly By oTen        = By.Id("first-name");
    private readonly By oHo         = By.Id("last-name");
    private readonly By oMaBuuChinh = By.Id("postal-code");
    private readonly By nutContinue = By.Id("continue");
    private readonly By nutCancel   = By.Id("cancel");
    private readonly By nutFinish   = By.Id("finish");
    private readonly By tieuDe      = By.ClassName("title");
    private readonly By loi         = By.CssSelector("h3[data-test='error']");
    private readonly By tienHang    = By.ClassName("summary_subtotal_label");
    private readonly By tienThue    = By.ClassName("summary_tax_label");
    private readonly By tongTien    = By.ClassName("summary_total_label");
    private readonly By loiCamOn    = By.ClassName("complete-header");

    public CheckoutPage(IWebDriver d) : base(d) { }

    /// <summary>Ô rỗng thì bỏ qua (không gõ gì) để test được ca "để trống".</summary>
    public CheckoutPage NhapThongTin(string ten, string ho, string maBuuChinh)
    {
        if (!string.IsNullOrEmpty(ten))         Nhap(oTen, ten);
        if (!string.IsNullOrEmpty(ho))          Nhap(oHo, ho);
        if (!string.IsNullOrEmpty(maBuuChinh))  Nhap(oMaBuuChinh, maBuuChinh);
        Bam(nutContinue);
        return this;
    }

    public CartPage Huy()
    {
        Bam(nutCancel);
        return new CartPage(driver);
    }

    public string LayThongBaoLoi() => Tim(loi).Text;

    public bool DangOBuocXacNhan()
    {
        var w = new WebDriverWait(driver, TimeSpan.FromSeconds(3));
        try
        {
            return w.Until(d => d.FindElements(tieuDe).Count > 0
                             && d.FindElement(tieuDe).Text == "Checkout: Overview");
        }
        catch (WebDriverTimeoutException)
        {
            return false;
        }
    }

    public decimal LayTienHang() => TachSo(Tim(tienHang).Text);   // "Item total: $29.99"
    public decimal LayTienThue() => TachSo(Tim(tienThue).Text);   // "Tax: $2.40"
    public decimal LayTongTien() => TachSo(Tim(tongTien).Text);   // "Total: $32.39"

    public CheckoutPage HoanTat()
    {
        Bam(nutFinish);
        return this;
    }

    public string LayTieuDeHoanTat() => Tim(tieuDe).Text;          // "Checkout: Complete!"
    public string LayLoiCamOn() => Tim(loiCamOn).Text;             // "Thank you for your order!"
}
