using OpenQA.Selenium;

namespace SOF3091.Pages;

public class CheckoutPage : BasePage
{
    private readonly By oTen        = By.Id("first-name");
    private readonly By oHo         = By.Id("last-name");
    private readonly By oMaBuuChinh = By.Id("postal-code");
    private readonly By nutContinue = By.Id("continue");
    private readonly By nutFinish   = By.Id("finish");
    private readonly By loi         = By.CssSelector("[data-test='error']");
    private readonly By tongHang    = By.ClassName("summary_subtotal_label");
    private readonly By thue        = By.ClassName("summary_tax_label");
    private readonly By tongCong    = By.ClassName("summary_total_label");
    private readonly By giaSanPham  = By.ClassName("inventory_item_price");
    private readonly By loiCamOn    = By.ClassName("complete-header");

    public CheckoutPage(IWebDriver d) : base(d) { }

    /// <summary>
    /// Nhập thông tin giao hàng rồi bấm Continue.
    /// Hiệu ứng hợp lệ có HAI khả năng: sang bước tổng kết, hoặc ở lại và báo lỗi.
    /// </summary>
    public CheckoutPage NhapThongTin(string ten, string ho, string maBuuChinh)
    {
        if (!string.IsNullOrEmpty(ten))        Nhap(oTen, ten);
        if (!string.IsNullOrEmpty(ho))         Nhap(oHo, ho);
        if (!string.IsNullOrEmpty(maBuuChinh)) Nhap(oMaBuuChinh, maBuuChinh);

        Click(nutContinue, d => d.FindElements(nutFinish).Count > 0
                                || d.FindElements(loi).Count > 0);
        return this;
    }

    public bool DangOBuocTongKet() =>
        driver.Url.Contains("checkout-step-two", StringComparison.OrdinalIgnoreCase);

    public string LayThongBaoLoi() => LayChu(loi);

    public decimal TongTienHang() => LayTien(LayChu(tongHang));
    public decimal Thue()         => LayTien(LayChu(thue));
    public decimal TongCong()     => LayTien(LayChu(tongCong));

    public List<decimal> GiaCacSanPham() =>
        wait.Until(d =>
        {
            var ds = d.FindElements(giaSanPham).Select(e => LayTien(e.Text)).ToList();
            return ds.Count > 0 ? ds : null;
        })!;

    /// <summary>Bấm Finish, trả về dòng cảm ơn ở trang hoàn tất.</summary>
    public string HoanTat()
    {
        Click(nutFinish, d => d.Url.Contains("checkout-complete", StringComparison.OrdinalIgnoreCase));
        return LayChu(loiCamOn);
    }
}
