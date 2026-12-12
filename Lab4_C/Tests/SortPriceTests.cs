using FirstTests.Core;
using FirstTests.Pages;

namespace FirstTests.Tests;

/// <summary>Lab 3 phần B (đã refactor POM – Lab 4 phần D): sắp xếp giá, Assert THỰC SỰ tăng dần.</summary>
public class SortPriceTests : BaseTest
{
    [Test, Category("Sort")]
    public void SapXepGiaThapDenCao_DanhSachGiaTangDan()
    {
        var trangSP = new LoginPage(driver).DangNhap("standard_user", "secret_sauce");

        var truoc = trangSP.LayDanhSachGia();
        var sau   = trangSP.SapXep("lohi").LayDanhSachGia();

        Assert.Multiple(() =>
        {
            Assert.That(truoc, Is.Not.Ordered, "Thứ tự mặc định không được tình cờ đã tăng dần (test sẽ vô nghĩa)");
            Assert.That(sau, Has.Count.EqualTo(6));
            Assert.That(sau, Is.Ordered);                                       // tăng dần thật sự
            Assert.That(sau, Is.EqualTo(truoc.Order().ToList()));       // cùng tập giá, chỉ đổi thứ tự
        });
    }

    [Test, Category("Sort")]
    public void SapXepGiaCaoDenThap_DanhSachGiaGiamDan()
    {
        var gia = new LoginPage(driver)
            .DangNhap("standard_user", "secret_sauce")
            .SapXep("hilo")
            .LayDanhSachGia();

        Assert.That(gia, Is.Ordered.Descending);
    }
}
