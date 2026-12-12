// LAB 3 – PHẦN B (bản nộp ở thời điểm Bài 3: CHƯA có POM / BaseTest, nên test còn locator By).
// Cách dùng: copy file này vào Tests/ ở commit của Bài 3. Sang Bài 4 thì thay bằng Tests/SortPriceTests.cs (POM).
// Cần: dotnet add package Selenium.Support
using System.Globalization;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;

namespace FirstTests;

public class SortPriceScriptTests
{
    private IWebDriver driver = null!;
    private WebDriverWait wait = null!;

    [SetUp]
    public void SetUp()
    {
        var opt = new ChromeOptions();
        opt.AddArgument("--window-size=1920,1080");              // đặt cỡ tường minh, không Maximize()
        driver = new ChromeDriver(opt);
        wait   = new WebDriverWait(driver, TimeSpan.FromSeconds(10));   // Explicit Wait, KHÔNG dùng Implicit/Thread.Sleep
        driver.Navigate().GoToUrl("https://www.saucedemo.com/");
    }

    [TearDown]
    public void TearDown()
    {
        driver.Quit();
        driver.Dispose();
    }

    private List<decimal> LayDanhSachGia() =>
        driver.FindElements(By.ClassName("inventory_item_price"))
              .Select(e => decimal.Parse(e.Text.Replace("$", ""), CultureInfo.InvariantCulture))  // "$29.99" -> 29.99
              .ToList();

    [Test]
    public void SapXepGiaThapDenCao_DanhSachGiaTangDanThatSu()
    {
        // Đăng nhập
        wait.Until(d => d.FindElement(By.Id("user-name"))).SendKeys("standard_user");
        driver.FindElement(By.Id("password")).SendKeys("secret_sauce");
        driver.FindElement(By.Id("login-button")).Click();

        // Chờ trang sản phẩm có dropdown rồi chọn Price (low to high)
        var combo = wait.Until(d => d.FindElement(By.ClassName("product_sort_container")));
        var giaMacDinh = LayDanhSachGia();                       // thứ tự trước khi sắp xếp
        new SelectElement(combo).SelectByValue("lohi");

        var gia = LayDanhSachGia();

        Assert.Multiple(() =>
        {
            Assert.That(giaMacDinh, Is.Not.EqualTo(gia), "Thứ tự mặc định phải khác sau khi sắp xếp");
            Assert.That(gia, Has.Count.EqualTo(6));
            // So sánh danh sách với CHÍNH NÓ sau khi sắp xếp -> tăng dần thật sự, không chỉ đếm số lượng
            Assert.That(gia, Is.EqualTo(gia.OrderBy(x => x).ToList()));
        });
    }
}
