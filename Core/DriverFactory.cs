using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Edge;
using OpenQA.Selenium.Firefox;
using SOF3091.Config;

namespace SOF3091.Core;

public static class DriverFactory
{
    /// <summary>Trả về IWebDriver (kiểu chung), trình duyệt cụ thể chọn theo cấu hình.</summary>
    public static IWebDriver Create(TestConfig cfg) => cfg.Browser.Trim().ToLowerInvariant() switch
    {
        "chrome"  => new ChromeDriver(ChromeOpts(cfg)),
        "firefox" => new FirefoxDriver(FirefoxOpts(cfg)),
        "edge"    => new EdgeDriver(EdgeOpts(cfg)),
        _ => throw new ArgumentException(
                 $"Trình duyệt không hỗ trợ: '{cfg.Browser}'. Hợp lệ: chrome | firefox | edge")
    };

    // GitHub Actions luôn đặt biến môi trường CI=true -> tự chạy ẩn trên CI.
    private static bool ChayAn(TestConfig cfg) =>
        cfg.Headless || Environment.GetEnvironmentVariable("CI") == "true";

    private static ChromeOptions ChromeOpts(TestConfig cfg)
    {
        var o = new ChromeOptions();
        if (ChayAn(cfg))
        {
            o.AddArgument("--headless=new");
            o.AddArgument("--no-sandbox");
            o.AddArgument("--disable-dev-shm-usage");
            o.AddArgument("--disable-gpu");
        }
        o.AddArgument($"--window-size={cfg.WindowWidth},{cfg.WindowHeight}");
        o.AddArgument("--disable-notifications");
        o.AddArgument("--incognito");
        // Tắt hộp thoại "đổi mật khẩu / mật khẩu bị lộ" của Chrome (làm che trang khi test)
        o.AddUserProfilePreference("credentials_enable_service", false);
        o.AddUserProfilePreference("profile.password_manager_enabled", false);
        o.AddUserProfilePreference("profile.password_manager_leak_detection", false);
        return o;
    }

    private static FirefoxOptions FirefoxOpts(TestConfig cfg)
    {
        var o = new FirefoxOptions();
        if (ChayAn(cfg)) o.AddArgument("--headless");      // Firefox: không có "=new"
        o.AddArgument($"--width={cfg.WindowWidth}");
        o.AddArgument($"--height={cfg.WindowHeight}");
        return o;
    }

    private static EdgeOptions EdgeOpts(TestConfig cfg)
    {
        var o = new EdgeOptions();
        if (ChayAn(cfg)) o.AddArgument("--headless=new");
        o.AddArgument($"--window-size={cfg.WindowWidth},{cfg.WindowHeight}");
        return o;
    }
}
