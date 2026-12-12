using OpenQA.Selenium;

namespace FirstTests.Pages;

public class CartPage : BasePage
{
    private readonly By tieuDe        = By.ClassName("title");
    private readonly By sanPhamTrongGio = By.CssSelector(".cart_item .inventory_item_name");  // chỉ lấy trong GIỎ
    private readonly By nutCheckout   = By.Id("checkout");

    public CartPage(IWebDriver d) : base(d)
    {
        // Saucedemo là SPA: bấm giỏ hàng KHÔNG tải lại trang, nên phải chờ URL đổi rồi mới đọc gì đó
        wait.Until(x => x.Url.Contains("cart.html"));
    }

    private static By NutXoa(string slug) => By.Id($"remove-{slug}");

    public string LayTieuDe() => Tim(tieuDe).Text;              // "Your Cart"

    public List<string> LayTenSanPham() =>
        driver.FindElements(sanPhamTrongGio).Select(e => e.Text).ToList();   // giỏ rỗng -> danh sách rỗng

    public CartPage Xoa(string slug)
    {
        Bam(NutXoa(slug));
        wait.Until(d => d.FindElements(NutXoa(slug)).Count == 0);   // chờ sản phẩm thật sự biến mất
        return this;
    }

    public CheckoutPage BatDauThanhToan()
    {
        Bam(nutCheckout);
        return new CheckoutPage(driver);
    }
}
