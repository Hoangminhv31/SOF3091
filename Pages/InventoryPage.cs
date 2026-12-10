using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;

namespace SOF3091.Pages;

public enum KieuSapXep { TenAZ, TenZA, GiaTang, GiaGiam }

public class InventoryPage : BasePage
{
    private readonly By tieuDe       = By.ClassName("title");
    private readonly By sanPham      = By.ClassName("inventory_item");
    private readonly By tenSanPham   = By.ClassName("inventory_item_name");
    private readonly By gia          = By.ClassName("inventory_item_price");
    private readonly By comboSapXep  = By.ClassName("product_sort_container");
    private readonly By lienKetGio   = By.ClassName("shopping_cart_link");
    private readonly By soLuongGio   = By.ClassName("shopping_cart_badge");
    private readonly By nutMenu      = By.Id("react-burger-menu-btn");
    private readonly By lienKetThoat = By.Id("logout_sidebar_link");
    private readonly By nutLogin     = By.Id("login-button");

    private static By NutThem(string ma) => By.Id($"add-to-cart-{ma}");
    private static By NutBo(string ma)   => By.Id($"remove-{ma}");

    public InventoryPage(IWebDriver d) : base(d) { }

    /// <summary>Trả lời được cả "KHÔNG": không vào được trang thì trả false, không ném lỗi.</summary>
    public bool DaHienThi()
    {
        try
        {
            return new WebDriverWait(driver, TimeSpan.FromSeconds(10))
                .Until(d => d.FindElements(tieuDe).Count > 0
                            && d.FindElement(tieuDe).Text == "Products");
        }
        catch (WebDriverTimeoutException) { return false; }
        catch (StaleElementReferenceException) { return false; }
    }

    public int SoSanPham() => driver.FindElements(sanPham).Count;

    /// <summary>Thêm sản phẩm vào giỏ. Hiệu ứng: nút đổi thành "Remove".</summary>
    public InventoryPage ThemVaoGio(string maSanPham)
    {
        Click(NutThem(maSanPham), d => d.FindElements(NutBo(maSanPham)).Count > 0);
        return this;
    }

    /// <summary>Số trên biểu tượng giỏ hàng; 0 nếu giỏ trống; -1 nếu trang đang vẽ lại (thử lại sau).</summary>
    public int LaySoLuongGio()
    {
        try
        {
            var ds = driver.FindElements(soLuongGio);
            return ds.Count == 0 ? 0 : int.Parse(ds[0].Text);
        }
        catch (StaleElementReferenceException) { return -1; }
    }

    public CartPage MoGioHang()
    {
        Click(lienKetGio, d => d.Url.Contains("cart", StringComparison.OrdinalIgnoreCase));
        return new CartPage(driver);
    }

    public InventoryPage SapXep(KieuSapXep kieu)
    {
        var giaTri = kieu switch
        {
            KieuSapXep.TenAZ   => "az",
            KieuSapXep.TenZA   => "za",
            KieuSapXep.GiaTang => "lohi",
            KieuSapXep.GiaGiam => "hilo",
            _ => throw new ArgumentOutOfRangeException(nameof(kieu))
        };

        wait.Until(d =>
        {
            new SelectElement(d.FindElement(comboSapXep)).SelectByValue(giaTri);
            return true;
        });
        return this;
    }

    public List<string> LayDanhSachTen() =>
        wait.Until(d =>
        {
            var ds = d.FindElements(tenSanPham).Select(e => e.Text).ToList();
            return ds.Count > 0 ? ds : null;
        })!;

    public List<decimal> LayDanhSachGia() =>
        wait.Until(d =>
        {
            var ds = d.FindElements(gia).Select(e => LayTien(e.Text)).ToList();
            return ds.Count > 0 ? ds : null;
        })!;

    /// <summary>Mở menu bên trái rồi bấm Logout.</summary>
    public LoginPage DangXuat()
    {
        Click(nutMenu, d => d.FindElements(lienKetThoat).Any(e => e.Displayed));
        Click(lienKetThoat, d => d.FindElements(nutLogin).Count > 0);
        return new LoginPage(driver);
    }
}
