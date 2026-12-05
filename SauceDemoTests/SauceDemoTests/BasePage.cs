using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;

namespace SauceDemoTests;

public abstract class BasePage
{
    protected readonly IWebDriver Driver;
    protected BasePage(IWebDriver driver) => Driver = driver;

    // Hàm tìm có chờ tường minh
    protected IWebElement Tim(By by, int giay = 10)
    {
        var wait = new WebDriverWait(Driver, TimeSpan.FromSeconds(giay));
        wait.IgnoreExceptionTypes(typeof(NoSuchElementException));
        return wait.Until(d =>
        {
            var e = d.FindElement(by);
            return e.Displayed ? e : null!;
        });
    }
}
