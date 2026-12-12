using System.Diagnostics;
using FirstTests.Config;
using FirstTests.Utilities;
using NUnit.Framework.Interfaces;
using OpenQA.Selenium;

namespace FirstTests.Core;

public abstract class BaseTest
{
    protected IWebDriver driver = null!;
    protected TestConfig cfg    = null!;
    private Stopwatch dongHo    = null!;

    /// <summary>Trang mở đầu mỗi test. Class nào test trang khác thì override (VD the-internet).</summary>
    protected virtual string TrangBatDau => cfg.BaseUrl;

    [SetUp]
    public void BaseSetup()
    {
        Log.Info($"===== BẮT ĐẦU: {TestContext.CurrentContext.Test.Name} =====");
        dongHo = Stopwatch.StartNew();

        cfg    = ConfigReader.Load();
        driver = DriverFactory.Create(cfg);
        Log.Info($"Mở {cfg.Browser} (headless={cfg.Headless}), tới {TrangBatDau}");
        driver.Navigate().GoToUrl(TrangBatDau);
    }

    [TearDown]
    public void BaseTearDown()
    {
        try
        {
            var ket = TestContext.CurrentContext.Result.Outcome.Status;
            if (ket == TestStatus.Failed)
            {
                Log.Error($"RỚT: {TestContext.CurrentContext.Test.Name}");
                ScreenshotHelper.Chup(driver);          // chỉ chụp khi Failed
            }
        }
        finally
        {
            driver?.Quit();                              // chụp lỗi KHÔNG được ngăn việc đóng trình duyệt
            driver?.Dispose();
            dongHo.Stop();
            Log.Info($"----- KẾT THÚC: {TestContext.CurrentContext.Test.Name} " +
                     $"[{TestContext.CurrentContext.Result.Outcome.Status}] {dongHo.Elapsed.TotalSeconds:F1}s -----");
        }
    }
}
