using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using System.Globalization;
using System.Text.RegularExpressions;
using SOF3091.Config;
using SOF3091.Utilities;

namespace SOF3091.Pages;

/// <summary>
/// Lớp cha của mọi Page Object. Mọi thao tác tìm / click / nhập đều có CHỜ TƯỜNG MINH
/// (WebDriverWait), dự án không dùng lệnh ngủ cố định ở bất cứ đâu.
/// </summary>
public abstract class BasePage
{
    protected readonly IWebDriver    driver;
    protected readonly WebDriverWait wait;

    protected BasePage(IWebDriver driver)
    {
        this.driver = driver;
        wait = TaoWait(TimeSpan.FromSeconds(ConfigReader.Load().TimeoutSeconds));
    }

    private WebDriverWait TaoWait(TimeSpan thoiGian)
    {
        var w = new WebDriverWait(driver, thoiGian);
        // saucedemo là ứng dụng React: nó vẽ lại DOM liên tục nên phần tử vừa tìm thấy
        // có thể bị thay bằng node mới (Stale). Bỏ qua 2 lỗi này để wait tự thử lại.
        w.IgnoreExceptionTypes(typeof(NoSuchElementException),
                               typeof(StaleElementReferenceException));
        return w;
    }

    /// <summary>Tìm phần tử KÈM chờ.</summary>
    protected IWebElement Tim(By by) => wait.Until(d => d.FindElement(by));

    /// <summary>Tìm phần tử đang hiện và đang bật (click được thật).</summary>
    protected IWebElement TimCoTheClick(By by) =>
        wait.Until(d =>
        {
            var e = d.FindElement(by);
            return e.Displayed && e.Enabled ? e : null;   // null = chưa đạt -> chờ tiếp
        });

    /// <summary>Lấy chữ của phần tử (tự thử lại nếu phần tử bị vẽ lại giữa chừng).</summary>
    protected string LayChu(By by) => wait.Until(d => d.FindElement(by).Text);

    protected bool CoPhanTu(By by) => driver.FindElements(by).Count > 0;

    /// <summary>
    /// Click RỒI KIỂM TRA hiệu ứng của cú click. Nếu click "rơi" (trang chưa xử lý) thì thử lại.
    /// Lần thử cuối mới dùng click bằng JavaScript. Đây là cách giúp test ổn định trên CI.
    /// </summary>
    protected void Click(By by, Func<IWebDriver, bool> hieuUng, int soLanThu = 3)
    {
        for (var lan = 1; lan <= soLanThu; lan++)
        {
            try
            {
                var e = TimCoTheClick(by);
                if (lan == soLanThu)
                {
                    Log.Info($"Click thật vào {by} không ăn, chuyển sang click bằng JS");
                    ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", e);
                }
                else
                {
                    e.Click();
                }
            }
            catch (StaleElementReferenceException)       { continue; }
            catch (ElementClickInterceptedException)     { continue; }

            if (ChoHieuUng(hieuUng)) return;
        }

        throw new WebDriverTimeoutException(
            $"Đã click {soLanThu} lần vào {by} nhưng không thấy hiệu ứng mong đợi.");
    }

    private bool ChoHieuUng(Func<IWebDriver, bool> hieuUng)
    {
        try   { return TaoWait(TimeSpan.FromSeconds(5)).Until(hieuUng); }
        catch (WebDriverTimeoutException) { return false; }
    }

    /// <summary>Nhập chữ RỒI KIỂM TRA ô đã nhận đúng giá trị (React có thể làm mất chữ vừa gõ).</summary>
    protected void Nhap(By by, string chu, int soLanThu = 3)
    {
        for (var lan = 1; lan <= soLanThu; lan++)
        {
            try
            {
                var o = TimCoTheClick(by);

                if (lan == soLanThu)
                {
                    Log.Info($"Gõ thật vào {by} không ăn, chuyển sang gán bằng JS");
                    ((IJavaScriptExecutor)driver).ExecuteScript(JsGanGiaTri, o, chu);
                }
                else
                {
                    o.Clear();
                    o.SendKeys(chu);
                }

                if (o.GetDomProperty("value") == chu) return;
            }
            catch (StaleElementReferenceException)
            {
                // node bị thay giữa lúc gõ -> thử lại
            }
        }

        throw new WebDriverException($"Không nhập được '{chu}' vào {by} sau {soLanThu} lần thử.");
    }

    // React giữ state riêng nên phải gọi setter gốc rồi tự bắn sự kiện input/change.
    private const string JsGanGiaTri = """
        var o = arguments[0], v = arguments[1];
        var setter = Object.getOwnPropertyDescriptor(window.HTMLInputElement.prototype, 'value').set;
        setter.call(o, v);
        o.dispatchEvent(new Event('input',  { bubbles: true }));
        o.dispatchEvent(new Event('change', { bubbles: true }));
        """;

    /// <summary>Đọc số tiền từ chữ như "Item total: $39.98". InvariantCulture để máy vi-VN không đọc sai.</summary>
    protected static decimal LayTien(string chu)
    {
        var m = Regex.Match(chu, @"\d+(\.\d+)?");
        return decimal.Parse(m.Value, CultureInfo.InvariantCulture);
    }
}
