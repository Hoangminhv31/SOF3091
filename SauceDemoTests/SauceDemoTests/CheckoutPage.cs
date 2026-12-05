using OpenQA.Selenium;
namespace SauceDemoTests;

public class CheckoutPage : BasePage
{
    private readonly By _checkout = By.Id("checkout");
    private readonly By _ho       = By.Id("first-name");
    private readonly By _ten      = By.Id("last-name");
    private readonly By _zip      = By.Id("postal-code");
    private readonly By _tiep     = By.Id("continue");
    private readonly By _hoanTat  = By.Id("finish");
    private readonly By _thongBao = By.ClassName("complete-header");

    public CheckoutPage(IWebDriver d) : base(d) { }

    public void BamCheckout() => Tim(_checkout).Click();

    public void DienThongTin(string ho, string ten, string zip)
    {
        Tim(_ho).SendKeys(ho);
        Tim(_ten).SendKeys(ten);
        Tim(_zip).SendKeys(zip);
    }

    public void Tiep()    => Tim(_tiep).Click();
    public void HoanTat() => Tim(_hoanTat).Click();
    public string LayThongBao() => Tim(_thongBao).Text;
}
