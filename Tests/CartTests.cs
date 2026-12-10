using SOF3091.Core;
using SOF3091.Data;
using SOF3091.Pages;

namespace SOF3091.Tests;

[TestFixture]
public class CartTests : BaseTest
{
    private InventoryPage trangSanPham = null!;

    [SetUp]
    public void VaoTrangSanPham() => trangSanPham = DangNhapMacDinh();

    [Test]
    public void ThemHaiSanPham_BieuTuongGioHienSo2()
    {
        trangSanPham.ThemVaoGio(SanPham.MaBackpack)
                    .ThemVaoGio(SanPham.MaBikeLight);

        Assert.That(() => trangSanPham.LaySoLuongGio(), Is.EqualTo(2).After(5000, 100));
    }

    [Test]
    public void GioHang_ChuaDungCacSanPhamDaThem()
    {
        trangSanPham.ThemVaoGio(SanPham.MaBackpack)
                    .ThemVaoGio(SanPham.MaBikeLight);

        var gio = trangSanPham.MoGioHang();

        Assert.That(gio.LayDanhSachTen(),
            Is.EquivalentTo(new[] { SanPham.TenBackpack, SanPham.TenBikeLight }));
    }

    [Test]
    public void XoaSanPham_GioHangTroNenTrong()
    {
        trangSanPham.ThemVaoGio(SanPham.MaBackpack);
        var gio = trangSanPham.MoGioHang();

        gio.Xoa(SanPham.MaBackpack);

        Assert.That(() => gio.SoSanPham(), Is.EqualTo(0).After(5000, 100));
    }
}
