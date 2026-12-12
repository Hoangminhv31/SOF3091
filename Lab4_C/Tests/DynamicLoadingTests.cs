using FirstTests.Core;
using FirstTests.Pages;
using OpenQA.Selenium;

namespace FirstTests.Tests;

/// <summary>Lab 3 phần A — chứng minh vấn đề đồng bộ.</summary>
public class DynamicLoadingTests : BaseTest
{
    protected override string TrangBatDau => cfg.TheInternetUrl + "dynamic_loading/2";

    [Test, Category("Wait")]
    public void CoChoTuongMinh_ThayHelloWorld()
    {
        var chu = new DynamicLoadingPage(driver).BatDau().LayKetQua();

        Assert.That(chu, Is.EqualTo("Hello World!"));
    }

    // Bước 1 của đề: KHÔNG chờ -> NoSuchElementException. [Explicit] = chỉ chạy khi chọn tay, không làm đỏ cả bộ test.
    [Test, Explicit("Demo flaky: tìm phần tử ngay sau Start, không chờ"), Category("Demo")]
    public void KhongCho_NemNoSuchElementException()
    {
        var trang = new DynamicLoadingPage(driver).BatDau();

        Assert.Throws<NoSuchElementException>(() => trang.LayKetQuaNgayKhongCho());
    }
}
