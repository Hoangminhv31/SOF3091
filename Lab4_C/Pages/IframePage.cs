using OpenQA.Selenium;

namespace FirstTests.Pages;

public class IframePage : BasePage
{
    private readonly By khungSoanThao = By.CssSelector("iframe[id$='_ifr']");   // mce_0_ifr
    private readonly By thanSoanThao  = By.Id("tinymce");

    public IframePage(IWebDriver d) : base(d) { }

    /// <summary>Vào khung -> gõ -> đọc lại -> LUÔN ra khỏi khung (vào thì phải ra, như đóng ngoặc).</summary>
    public string NhapVaDocVanBan(string chu)
    {
        driver.SwitchTo().Frame(Tim(khungSoanThao));
        try
        {
            var than = Tim(thanSoanThao);
            than.Click();
            than.SendKeys(Keys.Control + "a");     // chọn hết rồi xóa; Clear() làm mất đoạn <p> của TinyMCE
            than.SendKeys(Keys.Delete);
            than.SendKeys(chu);
            wait.Until(d => than.Text.Length > 0);   // chờ chữ hiện ra rồi mới đọc
            return than.Text;
        }
        finally
        {
            driver.SwitchTo().DefaultContent();
        }
    }
}
