using NUnit.Framework;
using OpenQA.Selenium;
using FirstTests.Config;
using FirstTests.Utilities;

namespace FirstTests.Core
{
    public abstract class BaseTest
    {
        protected IWebDriver Driver = null!;
        protected AppConfig Config = null!;

        [SetUp]
        public void Setup()
        {
            Config = ConfigReader.Load();
            Driver = DriverFactory.CreateDriver(Config.Browser);

            Driver.Manage().Window.Maximize();
            Driver.Navigate().GoToUrl(Config.BaseUrl);
        }

        [TearDown]
        public void Cleanup()
        {
            if (Driver != null)
            {
                Driver.Quit();
                Driver.Dispose();
            }
        }
    }
}
