namespace SauceDemoTests;

public class CheckoutTests : BaseTest
{
    [Test]
    public void Thanh_Toan_Thanh_Cong()
    {
        new LoginPage(Driver).DangNhap("standard_user", "secret_sauce");

        var sp = new ProductsPage(Driver);
        sp.ThemBalo();
        sp.MoGioHang();

        var co = new CheckoutPage(Driver);
        co.BamCheckout();
        co.DienThongTin("An", "Nguyen", "70000");
        co.Tiep();
        co.HoanTat();

        Assert.That(co.LayThongBao(), Is.EqualTo("Thank you for your order!"));
    }
}
