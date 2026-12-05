using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;

namespace SauceDemoTests;

public abstract class BaseTest
{
    protected IWebDriver Driver = null!;

    [SetUp]
    public void Khoi_Tao()
    {
        Driver = new ChromeDriver();
        Driver.Manage().Window.Maximize();
        Driver.Navigate().GoToUrl("https://www.saucedemo.com");
    }

    [TearDown]
    public void Don_Dep() => Driver.Quit();
}
