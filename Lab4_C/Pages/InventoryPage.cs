using System.Globalization;
using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;

namespace FirstTests.Pages;

public class InventoryPage : BasePage
{
    private readonly By tieuDe   = By.ClassName("title");
    private readonly By gia      = By.ClassName("inventory_item_price");
    private readonly By combo    = By.ClassName("product_sort_container");
    private readonly By huyHieu  = By.ClassName("shopping_cart_badge");
    private readonly By nutGio   = By.ClassName("shopping_cart_link");

    public InventoryPage(IWebDriver d) : base(d) { }

    // Locator có tham số -> dùng hàm private, vẫn nằm trong Page
    private static By NutThem(string slug) => By.Id($"add-to-cart-{slug}");

    /// <summary>Hàm trả bool phải trả lời được cả KHÔNG: không vào được trang = false, không ném lỗi.</summary>
    public bool DaHienThi()
    {
        var w = new WebDriverWait(driver, TimeSpan.FromSeconds(3));   // ngắn vì ca nghịch nào cũng chờ hết
        try
        {
            return w.Until(d => d.FindElements(tieuDe).Count > 0
                             && d.FindElement(tieuDe).Text == "Products");
        }
        catch (WebDriverTimeoutException)
        {
            return false;
        }
    }

    public InventoryPage SapXep(string value)               // "az" | "za" | "lohi" | "hilo"
    {
        new SelectElement(Tim(combo)).SelectByValue(value);
        return this;                                         // ở lại trang -> return this
    }

    public List<decimal> LayDanhSachGia() =>
        TimTatCa(gia)
            .Select(e => decimal.Parse(e.Text.Replace("$", ""), CultureInfo.InvariantCulture))
            .ToList();

    public InventoryPage ThemVaoGio(string slug)            // VD "sauce-labs-backpack"
    {
        Bam(NutThem(slug));
        return this;
    }

    /// <summary>Số trên huy hiệu giỏ hàng; huy hiệu không có = giỏ rỗng = 0.</summary>
    public int LaySoLuongTrongGio() =>
        driver.FindElements(huyHieu) is { Count: > 0 } ds ? int.Parse(ds[0].Text) : 0;

    public CartPage MoGioHang()
    {
        Bam(nutGio);
        return new CartPage(driver);
    }
}
