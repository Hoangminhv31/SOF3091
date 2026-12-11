using SOF3091.Core;
using SOF3091.Data;
using SOF3091.Pages;

namespace SOF3091.Tests;

[TestFixture]
public class LoginTests : BaseTest
{
    // 6 ca đăng nhập đọc từ Data/users.json (thêm ca mới = thêm 1 dòng JSON)
    public static IEnumerable<TestCaseData> DuLieuDangNhap() =>
        DataLoader.Doc<UserData>("users.json")
                  .Select(u => new TestCaseData(u).SetName($"DangNhap_{u.TenCa}"));

    [TestCaseSource(nameof(DuLieuDangNhap))]
    public void DangNhap_TheoDuLieuJson(UserData u)
    {
        var login = new LoginPage(driver);
        var trangSanPham = login.DangNhap(u.Username, u.Password);

        if (u.ThanhCong)
        {
            Assert.That(trangSanPham.DaHienThi(), Is.True, "Đáng lẽ phải vào được trang Products");
        }
        else
        {
            Assert.That(login.LayThongBaoLoi(), Does.Contain(u.ThongBaoLoi));
            Assert.That(driver.Url, Does.Not.Contain("inventory"), "Không được vào trang Products");
        }
    }

    [Test]
    public void DangXuat_QuayVeTrangDangNhap()
    {
        var trangLogin = DangNhapMacDinh().DangXuat();

        Assert.That(trangLogin.DaHienThiForm(), Is.True);
    }
}
