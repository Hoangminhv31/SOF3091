using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;

namespace FirstTests.Core
{
    public abstract class BasePage
    {
        protected IWebDriver driver;
        protected WebDriverWait wait;

        public BasePage(IWebDriver driver)
        {
            this.driver = driver;
            wait = new WebDriverWait(driver, TimeSpan.FromSeconds(10));
        }

        // Tim phan tu kem cho
        protected IWebElement Tim(By locator)
        {
            return wait.Until(d =>
            {
                var element = d.FindElement(locator);
                return element.Displayed ? element : null;
            })!;
        }
    }
}
