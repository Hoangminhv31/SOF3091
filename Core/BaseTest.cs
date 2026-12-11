using NUnit.Framework.Interfaces;
using OpenQA.Selenium;
using SOF3091.Config;
using SOF3091.Data;
using SOF3091.Pages;
using SOF3091.Utilities;

namespace SOF3091.Core;

/// <summary>
/// Lớp cha của mọi class test: khởi tạo trình duyệt trước mỗi test và đóng sau mỗi test.
/// Class test chỉ KẾ THỪA lớp này, không tự tạo driver.
/// </summary>
public abstract class BaseTest
{
    protected IWebDriver driver = null!;
    protected TestConfig cfg    = null!;

    [SetUp]
    public void KhoiTaoTrinhDuyet()
    {
        Log.Info($"===== BẮT ĐẦU: {TestContext.CurrentContext.Test.Name} =====");

        cfg    = ConfigReader.Load();
        driver = DriverFactory.Create(cfg);
        driver.Navigate().GoToUrl(cfg.BaseUrl);

        Log.Info($"Đã mở {cfg.Browser} tại {cfg.BaseUrl}");
    }

    [TearDown]
    public void DongTrinhDuyet()
    {
        try
        {
            if (TestContext.CurrentContext.Result.Outcome.Status == TestStatus.Failed)
            {
                Log.Error($"RỚT: {TestContext.CurrentContext.Test.Name} - {TestContext.CurrentContext.Result.Message}");
                ScreenshotHelper.Chup(driver);
            }
            else
            {
                Log.Info($"XONG: {TestContext.CurrentContext.Test.Name} - OK");
            }
        }
        finally
        {
            driver?.Quit();
            driver?.Dispose();
        }
    }

    /// <summary>Đăng nhập bằng tài khoản mặc định (đánh dấu trong users.json) rồi trả về trang Products.</summary>
    protected InventoryPage DangNhapMacDinh()
    {
        var u = DataLoader.Doc<UserData>("users.json").First(x => x.TaiKhoanMacDinh);
        var trangSanPham = new LoginPage(driver).DangNhap(u.Username, u.Password);

        Assert.That(trangSanPham.DaHienThi(), Is.True,
            "Không đăng nhập được bằng tài khoản mặc định, các bước sau không thể chạy.");
        return trangSanPham;
    }
}
