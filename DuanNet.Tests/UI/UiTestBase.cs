using DuanNet.Tests.Reporting;
using NUnit.Framework.Interfaces;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Edge;

namespace DuanNet.Tests.UI;

/// <summary>
/// Lớp cơ sở cho UI test: mở trình duyệt cho từng test và TỰ ĐỘNG CHỤP ẢNH MÀN HÌNH khi test lỗi.
/// Ảnh lưu ở TestReports/&lt;lần chạy&gt;/screenshots và được nhúng vào báo cáo HTML + Excel.
/// </summary>
public abstract class UiTestBase
{
    private IWebDriver? _driver;

    protected IWebDriver Driver => _driver ?? throw new InvalidOperationException("Trình duyệt chưa được khởi động.");

    [SetUp]
    public void StartBrowser()
    {
        if (!UiSettings.IsServerReachable(out var reason))
            Assert.Ignore(reason); // Bỏ qua (không tính là lỗi) khi web chưa chạy

        _driver = CreateDriver();
        _driver.Manage().Timeouts().PageLoad = TimeSpan.FromSeconds(30);
    }

    [TearDown]
    public void StopBrowser()
    {
        try
        {
            if (_driver is not null && TestContext.CurrentContext.Result.Outcome.Status == TestStatus.Failed)
                CaptureFailureScreenshot();
        }
        finally
        {
            try { _driver?.Quit(); } catch { /* bỏ qua */ }
            _driver?.Dispose();
            _driver = null;
        }
    }

    // ---------- Chụp ảnh khi lỗi ----------
    private void CaptureFailureScreenshot()
    {
        try
        {
            Directory.CreateDirectory(ReportPaths.ScreenshotDirectory);
            var name = $"{DateTime.Now:HHmmss_fff}_{ReportPaths.SafeFileName(TestContext.CurrentContext.Test.Name)}.png";
            var path = Path.Combine(ReportPaths.ScreenshotDirectory, name);

            var bytes = ((ITakesScreenshot)Driver).GetScreenshot().AsByteArray;
            File.WriteAllBytes(path, bytes);

            TestRunCollector.RegisterScreenshot(TestContext.CurrentContext.Test.ID, path);
            TestContext.AddTestAttachment(path, "Ảnh chụp màn hình lúc lỗi");
            TestContext.Progress.WriteLine($"[Ảnh lỗi] {TestContext.CurrentContext.Test.Name} → {path} (URL: {SafeUrl()})");
        }
        catch (Exception ex)
        {
            TestContext.Progress.WriteLine($"[Ảnh lỗi] Không chụp được ảnh: {ex.Message}");
        }
    }

    /// <summary>Chụp ảnh màn hình một BƯỚC của kịch bản demo (kể cả khi test đạt) → TestReports/&lt;lần chạy&gt;/screenshots/demo.</summary>
    protected void Snap(string step) => TakeSnap(step);

    private string? TakeSnap(string step)
    {
        try
        {
            var dir = Path.Combine(ReportPaths.ScreenshotDirectory, "demo");
            Directory.CreateDirectory(dir);
            var name = $"{DateTime.Now:HHmmss_fff}_{ReportPaths.SafeFileName(TestContext.CurrentContext.Test.Name)}_{ReportPaths.SafeFileName(step)}.png";
            var path = Path.Combine(dir, name);
            File.WriteAllBytes(path, ((ITakesScreenshot)Driver).GetScreenshot().AsByteArray);
            TestContext.AddTestAttachment(path, step);
            TestContext.Progress.WriteLine($"[Demo] {step} → {path}");
            return path;
        }
        catch (Exception ex)
        {
            TestContext.Progress.WriteLine($"[Demo] Không chụp được bước '{step}': {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Chạy MỘT BƯỚC của kịch bản workflow và ghi vào báo cáo (HTML + PDF): tên bước, kết quả MONG ĐỢI,
    /// kết quả THỰC TẾ và ảnh chụp màn hình. <paramref name="action"/> thực hiện thao tác + Assert rồi trả về
    /// chuỗi mô tả kết quả thực tế. Nếu bước lỗi: ghi bước LỖI (kèm ảnh) rồi để test dừng tại đó.
    /// </summary>
    protected void Step(string name, string expected, Func<string> action)
    {
        var testId = TestContext.CurrentContext.Test.ID;
        try
        {
            var actual = action();
            TestRunCollector.AddStep(testId, new StepRecord
            {
                Name = name, Expected = expected, Actual = actual, Passed = true, ScreenshotPath = TakeSnap(name)
            });
            RunLog.Step(TestContext.CurrentContext.Test.Name, name, true, expected, actual);
        }
        catch (Exception ex) when (ex is not IgnoreException)
        {
            var message = ex.Message.Replace("\r", "").Trim();
            if (message.Length > 500) message = message[..500] + "…";
            TestRunCollector.AddStep(testId, new StepRecord
            {
                Name = name, Expected = expected, Actual = "LỖI: " + message, Passed = false, ScreenshotPath = TakeSnap(name + " (lỗi)")
            });
            RunLog.Step(TestContext.CurrentContext.Test.Name, name, false, expected, "LỖI: " + message);
            throw;
        }
    }

    /// <summary>Đăng nhập bằng tài khoản admin trong test.runsettings; bỏ qua test nếu chưa khai báo.</summary>
    protected void LoginAsAdmin()
    {
        if (string.IsNullOrWhiteSpace(UiSettings.AdminUser) || string.IsNullOrWhiteSpace(UiSettings.AdminPass))
            Assert.Ignore("Chưa khai báo DUANNET_ADMIN_USER / DUANNET_ADMIN_PASS trong test.runsettings.");
        Open("/Auth/Login");
        Type("#UserName", UiSettings.AdminUser!);
        Type("#Password", UiSettings.AdminPass!);
        Click("button.login-submit");
        WaitUntil(() => CurrentPath.StartsWith("/Dashboard", StringComparison.OrdinalIgnoreCase),
            "Đăng nhập admin xong nhưng không vào Dashboard (kiểm tra DUANNET_ADMIN_USER/PASS)");
    }

    /// <summary>Gọi GET bằng chính phiên đăng nhập của trình duyệt, trả về "mã trạng thái|Content-Type|số byte".</summary>
    protected string FetchInBrowser(string path) =>
        (string)((IJavaScriptExecutor)Driver).ExecuteScript(
            "var x=new XMLHttpRequest();x.open('GET',arguments[0],false);x.overrideMimeType('text/plain; charset=x-user-defined');x.send();" +
            "return x.status+'|'+x.getResponseHeader('Content-Type')+'|'+(x.responseText||'').length;", path);

    private string SafeUrl()
    {
        try { return Driver.Url; } catch { return "?"; }
    }

    // ---------- Tiện ích dùng chung ----------
    protected static string Url(string path) => UiSettings.BaseUrl + path;

    /// <summary>Dừng ngắn sau mỗi thao tác để mắt người kịp nhìn thấy trình duyệt chạy.</summary>
    private static void SlowMo() => Thread.Sleep(1200);

    protected void Open(string path)
    {
        Driver.Navigate().GoToUrl(Url(path));
        SlowMo();
    }

    protected string CurrentPath => new Uri(Driver.Url).AbsolutePath;

    protected void WaitUntil(Func<bool> condition, string failMessage, int seconds = 10)
    {
        var deadline = DateTime.UtcNow.AddSeconds(seconds);
        while (DateTime.UtcNow < deadline)
        {
            try { if (condition()) return; }
            catch (WebDriverException) { /* phần tử chưa sẵn sàng → thử lại */ }
            Thread.Sleep(200);
        }
        Assert.Fail($"{failMessage} (quá {seconds}s). URL hiện tại: {SafeUrl()}");
    }

    protected IWebElement Find(string css, int seconds = 10)
    {
        IWebElement? found = null;
        WaitUntil(() =>
        {
            var items = Driver.FindElements(By.CssSelector(css));
            found = items.FirstOrDefault();
            return found is not null;
        }, $"Không tìm thấy phần tử '{css}'", seconds);
        return found!;
    }

    protected void Type(string css, string text)
    {
        var element = Find(css);
        element.Clear();
        element.SendKeys(text);
        SlowMo();
    }

    protected void Click(string css)
    {
        ClickAfterScroll(Find(css));
        SlowMo();
    }

    /// <summary>
    /// Cuộn TỨC THÌ tới phần tử rồi mới click. Cần vì CSS của web có `html { scroll-behavior: smooth }`:
    /// cuộn mượt chưa xong mà Selenium đã click thì bị "element click intercepted".
    /// Nếu vẫn bị che (ví dụ bởi thanh menu dính) thì click bằng JavaScript.
    /// </summary>
    protected void ClickAfterScroll(IWebElement element)
    {
        var js = (IJavaScriptExecutor)Driver;
        js.ExecuteScript("arguments[0].scrollIntoView({block:'center', behavior:'instant'});", element);
        Thread.Sleep(300);
        try
        {
            element.Click();
        }
        catch (ElementClickInterceptedException)
        {
            js.ExecuteScript("arguments[0].click();", element);
        }
    }

    protected void SetSelectValue(string id, string value) =>
        ((IJavaScriptExecutor)Driver).ExecuteScript(
            "var s=document.getElementById(arguments[0]); s.value=arguments[1]; s.dispatchEvent(new Event('change',{bubbles:true}));",
            id, value);

    /// <summary>Trang khách có hộp thoại "Lưu ý thanh toán" bật sẵn, cần đóng trước khi bấm.</summary>
    protected void DismissPaymentDialogIfOpen()
    {
        var dialogs = Driver.FindElements(By.CssSelector("dialog.payment-policy-dialog[open]"));
        if (dialogs.Count == 0) return;
        dialogs[0].FindElement(By.CssSelector("button[type=submit]")).Click();
        WaitUntil(() => Driver.FindElements(By.CssSelector("dialog.payment-policy-dialog[open]")).Count == 0,
            "Hộp thoại lưu ý thanh toán không đóng");
    }

    private static IWebDriver CreateDriver()
    {
        const string size = "--window-size=1366,900";
        // Nếu bạn đã tự tải msedgedriver.exe / chromedriver.exe vào C:\drivers thì dùng nó;
        // nếu không có thư mục này, Selenium sẽ tự tải driver như cũ.
        var driverDir = Directory.Exists(@"C:\drivers") ? @"C:\drivers" : null;

        if (UiSettings.Browser == "chrome")
        {
            var options = new ChromeOptions();
            if (UiSettings.Headless) options.AddArgument("--headless=new");
            options.AddArguments(size, "--ignore-certificate-errors", "--disable-gpu", "--lang=vi");
            return driverDir is null ? new ChromeDriver(options) : new ChromeDriver(driverDir, options);
        }
        else
        {
            var options = new EdgeOptions();
            if (UiSettings.Headless) options.AddArgument("--headless=new");
            options.AddArguments(size, "--ignore-certificate-errors", "--disable-gpu", "--lang=vi");
            return driverDir is null ? new EdgeDriver(options) : new EdgeDriver(driverDir, options);
        }
    }
}