using FirstTests.Core;
using FirstTests.Pages;

namespace FirstTests.Tests;

/// <summary>Bài 2 (luồng thứ hai): thêm sản phẩm vào giỏ và mở giỏ hàng.</summary>
public class ShoppingCartTests : BaseTest
{
    private const string Balo = "sauce-labs-backpack";

    private InventoryPage DangNhapHopLe() =>
        new LoginPage(driver).DangNhap("standard_user", "secret_sauce");

    [Test, Category("Cart")]
    public void ThemMotSanPham_HuyHieuGioHangBang1()
    {
        var trangSP = DangNhapHopLe().ThemVaoGio(Balo);

        Assert.That(trangSP.LaySoLuongTrongGio(), Is.EqualTo(1));
    }

    [Test, Category("Cart")]
    public void ThemSanPham_MoGioHang_ThayDungSanPhamDaChon()
    {
        var gio = DangNhapHopLe().ThemVaoGio(Balo).MoGioHang();

        Assert.Multiple(() =>
        {
            Assert.That(gio.LayTieuDe(), Is.EqualTo("Your Cart"));
            Assert.That(gio.LayTenSanPham(), Is.EqualTo(new[] { "Sauce Labs Backpack" }));
        });
    }

    [Test, Category("Cart")]
    public void XoaSanPhamKhoiGio_GioTroNenRong()
    {
        var gio = DangNhapHopLe().ThemVaoGio(Balo).MoGioHang().Xoa(Balo);

        Assert.That(gio.LayTenSanPham(), Is.Empty);
    }
}
