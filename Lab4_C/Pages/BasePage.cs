using System.Globalization;
using System.Text.RegularExpressions;
using FirstTests.Config;
using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;

namespace FirstTests.Pages;

/// <summary>Lab 4 – Phần A. Mọi Page kế thừa lớp này; KHÔNG tự khai báo lại driver/wait.</summary>
public abstract class BasePage
{
    protected readonly IWebDriver    driver;
    protected readonly WebDriverWait wait;

    protected BasePage(IWebDriver driver)
    {
        this.driver = driver;
        wait = new WebDriverWait(driver, TimeSpan.FromSeconds(ConfigReader.Load().TimeoutSeconds));
    }

    /// <summary>Tìm 1 phần tử KÈM chờ tường minh (Explicit Wait).</summary>
    protected IWebElement Tim(By by) => wait.Until(d => d.FindElement(by));

    /// <summary>Tìm danh sách, chờ tới khi có ít nhất 1 phần tử.</summary>
    protected IReadOnlyList<IWebElement> TimTatCa(By by) =>
        wait.Until(d =>
        {
            var ds = d.FindElements(by);
            return ds.Count > 0 ? (IReadOnlyList<IWebElement>)ds : null!;
        });

    protected void Nhap(By by, string chu)
    {
        var o = Tim(by);
        o.Clear();
        o.SendKeys(chu);
    }

    protected void Bam(By by) => Tim(by).Click();

    /// <summary>"Item total: $29.99" -> 29.99. InvariantCulture BẮT BUỘC: máy vi-VN đọc "29.99" thành 2999.</summary>
    protected static decimal TachSo(string chu)
    {
        var m = Regex.Match(chu, @"\d+(\.\d+)?");
        return decimal.Parse(m.Value, CultureInfo.InvariantCulture);
    }
}
