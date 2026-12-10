using SOF3091.Core;
using SOF3091.Data;
using SOF3091.Pages;

namespace SOF3091.Tests;

[TestFixture]
public class InventoryTests : BaseTest
{
    private InventoryPage trangSanPham = null!;

    [SetUp]
    public void VaoTrangSanPham() => trangSanPham = DangNhapMacDinh();

    [Test]
    public void TrangSanPham_HienDuSoSanPham()
    {
        Assert.That(trangSanPham.SoSanPham(), Is.EqualTo(SanPham.TongSo));
    }

    [Test]
    public void SapXep_GiaTangDan()
    {
        trangSanPham.SapXep(KieuSapXep.GiaTang);

        Assert.That(() => trangSanPham.LayDanhSachGia(), Is.Ordered.After(5000, 100));
    }

    [Test]
    public void SapXep_GiaGiamDan()
    {
        trangSanPham.SapXep(KieuSapXep.GiaGiam);

        Assert.That(() => trangSanPham.LayDanhSachGia(), Is.Ordered.Descending.After(5000, 100));
    }

    [Test]
    public void SapXep_TenZDenA()
    {
        var tenTruoc = trangSanPham.LayDanhSachTen();
        var mongDoi  = tenTruoc.OrderByDescending(t => t, StringComparer.Ordinal).ToList();

        trangSanPham.SapXep(KieuSapXep.TenZA);

        Assert.That(() => trangSanPham.LayDanhSachTen(), Is.EqualTo(mongDoi).After(5000, 100));
    }
}
