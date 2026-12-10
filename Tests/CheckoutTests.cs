using SOF3091.Core;
using SOF3091.Data;
using SOF3091.Pages;

namespace SOF3091.Tests;

[TestFixture]
public class CheckoutTests : BaseTest
{
    private CheckoutPage trangThanhToan = null!;

    // Mỗi test bắt đầu ở form nhập thông tin giao hàng, giỏ đã có 1 sản phẩm.
    [SetUp]
    public void DenFormThanhToan()
    {
        trangThanhToan = DangNhapMacDinh()
            .ThemVaoGio(SanPham.MaBackpack)
            .MoGioHang()
            .BamCheckout();
    }

    // 4 ca đọc từ Data/checkout_cases.json
    public static IEnumerable<TestCaseData> DuLieuThanhToan() =>
        DataLoader.Doc<CheckoutCase>("checkout_cases.json")
                  .Select(c => new TestCaseData(c).SetName($"ThanhToan_{c.TenCa}"));

    [TestCaseSource(nameof(DuLieuThanhToan))]
    public void ThanhToan_TheoDuLieuJson(CheckoutCase c)
    {
        trangThanhToan.NhapThongTin(c.Ten, c.Ho, c.MaBuuChinh);

        if (c.MongDoiThanhCong)
        {
            Assert.That(trangThanhToan.DangOBuocTongKet(), Is.True);
            Assert.That(trangThanhToan.HoanTat(), Does.Contain(c.ThongBaoMongDoi));
        }
        else
        {
            Assert.That(trangThanhToan.LayThongBaoLoi(), Does.Contain(c.ThongBaoMongDoi));
        }
    }

    [Test]
    public void TrangTongKet_TongCongBangTienHangCongThue()
    {
        var caHopLe = DataLoader.Doc<CheckoutCase>("checkout_cases.json").First(c => c.MongDoiThanhCong);

        trangThanhToan.NhapThongTin(caHopLe.Ten, caHopLe.Ho, caHopLe.MaBuuChinh);

        Assert.That(trangThanhToan.TongTienHang(), Is.EqualTo(trangThanhToan.GiaCacSanPham().Sum()),
            "Tiền hàng phải bằng tổng giá các sản phẩm");
        Assert.That(trangThanhToan.TongCong(),
            Is.EqualTo(trangThanhToan.TongTienHang() + trangThanhToan.Thue()),
            "Tổng cộng phải bằng tiền hàng + thuế");
    }
}
