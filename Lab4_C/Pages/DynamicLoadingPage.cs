using OpenQA.Selenium;

namespace FirstTests.Pages;

/// <summary>the-internet /dynamic_loading/2 — phần tử #finish do JavaScript tạo ra sau vài giây.</summary>
public class DynamicLoadingPage : BasePage
{
    private readonly By nutStart = By.CssSelector("#start button");
    private readonly By ketQua   = By.Id("finish");

    public DynamicLoadingPage(IWebDriver d) : base(d) { }

    public DynamicLoadingPage BatDau()
    {
        Bam(nutStart);
        return this;
    }

    /// <summary>CÓ chờ tường minh: đợi tới khi #finish xuất hiện rồi mới đọc.</summary>
    public string LayKetQua() => Tim(ketQua).Text;

    /// <summary>CHỈ DÙNG ĐỂ DEMO LỖI ĐỒNG BỘ (Lab 3 phần A, bước 1): tìm NGAY, không chờ -> NoSuchElementException.</summary>
    public string LayKetQuaNgayKhongCho() => driver.FindElement(ketQua).Text;
}
