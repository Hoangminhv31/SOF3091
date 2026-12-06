using NUnit.Framework;
using FirstTests.Core;
using FirstTests.Pages;
using FirstTests.Data;

namespace FirstTests.Tests
{
    [TestFixture]
    public class LoginTest : BaseTest
    {
        [Test]
        public void LoginThanhCong()
        {
            LoginData data = LoginData.Load();

            LoginPage loginPage = new LoginPage(Driver);

            loginPage.NhapUsername(data.Username);
            loginPage.NhapPassword(data.Password);
            loginPage.BamLogin();

            Assert.That(
                Driver.Url,
                Does.Contain("inventory")
            );
        }
    }
}
