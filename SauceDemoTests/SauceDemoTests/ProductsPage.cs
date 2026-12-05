using OpenQA.Selenium;
namespace SauceDemoTests;

public class ProductsPage : BasePage
{
    private readonly By _themBalo = By.Id("add-to-cart-backpack");
    private readonly By _gioHang  = By.ClassName("shopping_cart_link");

    public ProductsPage(IWebDriver d) : base(d) { }

    public void ThemBalo()  => Tim(_themBalo).Click();
    public void MoGioHang() => Tim(_gioHang).Click();
}
