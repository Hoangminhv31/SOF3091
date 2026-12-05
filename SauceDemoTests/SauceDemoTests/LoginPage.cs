using OpenQA.Selenium;
namespace SauceDemoTests;

public class LoginPage : BasePage
{
    private readonly By _user = By.Id("user-name");
    private readonly By _pass = By.Id("password");
    private readonly By _btn  = By.Id("login-button");

    public LoginPage(IWebDriver d) : base(d) { }

    public void DangNhap(string user, string pass)
    {
        Tim(_user).SendKeys(user);
        Tim(_pass).SendKeys(pass);
        Tim(_btn).Click();
    }
}
