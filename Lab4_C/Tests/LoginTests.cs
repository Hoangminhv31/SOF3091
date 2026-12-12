using FirstTests.Core;
using FirstTests.Pages;

namespace FirstTests.Tests;

public class LoginTests : BaseTest
{
    [Test, Category("Login")]
    public void DangNhap_DungTaiKhoan_VaoDuocTrangSanPham()
    {
        var trangSP = new LoginPage(driver).DangNhap("standard_user", "secret_sauce");

        Assert.That(trangSP.DaHienThi(), Is.True);
    }

    [Test, Category("Smoke")]
    public void DangNhap_TaiKhoanBiKhoa_HienLoi()
    {
        var trangDN = new LoginPage(driver);
        trangDN.DangNhap("locked_out_user", "secret_sauce");

        Assert.That(trangDN.LayThongBaoLoi(), Does.Contain("locked out"));
    }

    [Test, Category("Login")]
    public void DangNhap_SaiMatKhau_KhongVaoDuocTrangSanPham()
    {
        var trangSP = new LoginPage(driver).DangNhap("standard_user", "sai_mat_khau");

        Assert.That(trangSP.DaHienThi(), Is.False);
    }
}
