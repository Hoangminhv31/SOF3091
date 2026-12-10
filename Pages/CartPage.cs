using OpenQA.Selenium;

namespace SOF3091.Pages;

public class CartPage : BasePage
{
    private readonly By muc        = By.ClassName("cart_item");
    private readonly By tenSanPham = By.ClassName("inventory_item_name");
    private readonly By nutCheckout = By.Id("checkout");

    private static By NutBo(string ma) => By.Id($"remove-{ma}");

    public CartPage(IWebDriver d) : base(d) { }

    public int SoSanPham() => driver.FindElements(muc).Count;

    public List<string> LayDanhSachTen() =>
        wait.Until(d =>
        {
            var ds = d.FindElements(tenSanPham).Select(e => e.Text).ToList();
            return ds.Count > 0 ? ds : null;
        })!;

    /// <summary>Xóa sản phẩm khỏi giỏ. Hiệu ứng: nút Remove của sản phẩm đó biến mất.</summary>
    public CartPage Xoa(string maSanPham)
    {
        Click(NutBo(maSanPham), d => d.FindElements(NutBo(maSanPham)).Count == 0);
        return this;
    }

    public CheckoutPage BamCheckout()
    {
        Click(nutCheckout, d => d.Url.Contains("checkout-step-one", StringComparison.OrdinalIgnoreCase));
        return new CheckoutPage(driver);
    }
}
