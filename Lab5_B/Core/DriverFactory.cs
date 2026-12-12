using FirstTests.Config;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Edge;
using OpenQA.Selenium.Firefox;

namespace FirstTests.Core;

/// <summary>
/// Lab 5 – Phần B. Hàm Create trả về IWebDriver (KHÔNG phải ChromeDriver):
/// test chỉ biết "một trình duyệt", ai được tạo ra là việc của factory -> đa hình.
/// Đổi trình duyệt = đổi 1 chữ "Browser" trong appsettings.json, không đụng file .cs nào.
/// </summary>
public static class DriverFactory
{
    public static IWebDriver Create(TestConfig cfg) => cfg.Browser.Trim().ToLowerInvariant() switch
    {
        "chrome"  => new ChromeDriver(ChromeOpts(cfg)),     // có options => headless áp dụng được
        "firefox" => new FirefoxDriver(FirefoxOpts(cfg)),   // KHÔNG phải new FirefoxDriver()
        "edge"    => new EdgeDriver(EdgeOpts(cfg)),
        _ => throw new ArgumentException(
                 $"Trình duyệt không hỗ trợ: '{cfg.Browser}'. Hợp lệ: chrome | firefox | edge",
                 nameof(cfg))
    };

    // Chrome & Edge (cùng nhân Chromium): --headless=new  và  --window-size=W,H
    private static ChromeOptions ChromeOpts(TestConfig cfg)
    {
        var o = new ChromeOptions();
        if (cfg.Headless)
        {
            o.AddArgument("--headless=new");
            o.AddArgument("--no-sandbox");               // cần cho máy ảo CI (Linux)
            o.AddArgument("--disable-dev-shm-usage");
        }
        o.AddArgument($"--window-size={cfg.WindowWidth},{cfg.WindowHeight}");   // đặt cỡ tường minh, KHÔNG Maximize()
        o.AddArgument("--disable-notifications");
        return o;
    }

    private static EdgeOptions EdgeOpts(TestConfig cfg)
    {
        var o = new EdgeOptions();
        if (cfg.Headless) o.AddArgument("--headless=new");
        o.AddArgument($"--window-size={cfg.WindowWidth},{cfg.WindowHeight}");
        return o;
    }

    // Firefox: --headless (KHÔNG có =new)  và  --width / --height (KHÔNG phải --window-size)
    private static FirefoxOptions FirefoxOpts(TestConfig cfg)
    {
        var o = new FirefoxOptions();
        if (cfg.Headless) o.AddArgument("--headless");
        o.AddArgument($"--width={cfg.WindowWidth}");
        o.AddArgument($"--height={cfg.WindowHeight}");
        return o;
    }
}
