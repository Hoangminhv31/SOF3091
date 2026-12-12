using System.Text.Json;
using FirstTests.Core;
using FirstTests.Data;
using FirstTests.Pages;

namespace FirstTests.Tests;

/// <summary>Thanh toán data-driven: thêm 1 bộ dữ liệu vào checkout_cases.json -> thêm 1 ca test, không sửa .cs.</summary>
public class DataDrivenCheckoutTests : BaseTest
{
    private static IEnumerable<TestCaseData> TuJson()         // static: NUnit gọi trước khi tạo đối tượng
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Data", "checkout_cases.json");
        var ds = JsonSerializer.Deserialize<List<CheckoutCase>>(File.ReadAllText(path))
                 ?? throw new InvalidOperationException("checkout_cases.json rỗng hoặc sai định dạng");

        var i = 0;
        foreach (var c in ds)
        {
            i++;
            yield return new TestCaseData(c).SetName($"ThanhToan_{i:00}_{c.TenCa}");
        }
    }

    [TestCaseSource(nameof(TuJson))]
    public void ThanhToan_TuFileJson(CheckoutCase ca)
    {
        var checkout = new LoginPage(driver)
            .DangNhap("standard_user", "secret_sauce")
            .ThemVaoGio("sauce-labs-backpack")
            .MoGioHang()
            .BatDauThanhToan()
            .NhapThongTin(ca.Ten, ca.Ho, ca.MaBuuChinh);

        if (!ca.MongDoiThanhCong)
        {
            Assert.That(checkout.LayThongBaoLoi(), Is.EqualTo(ca.ThongBaoLoi));
            return;
        }

        Assert.That(checkout.DangOBuocXacNhan(), Is.True);
        Assert.That(checkout.LayTongTien(), Is.EqualTo(checkout.LayTienHang() + checkout.LayTienThue()));

        checkout.HoanTat();
        Assert.Multiple(() =>
        {
            Assert.That(checkout.LayTieuDeHoanTat(), Is.EqualTo("Checkout: Complete!"));
            Assert.That(checkout.LayLoiCamOn(), Is.EqualTo("Thank you for your order!"));
        });
    }
}
