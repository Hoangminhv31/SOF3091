using OpenQA.Selenium;

namespace FirstTests.Pages;

public class JavaScriptAlertsPage : BasePage
{
    private readonly By nutAlert   = By.XPath("//button[contains(text(),'JS Alert')]");
    private readonly By nutConfirm = By.XPath("//button[contains(text(),'JS Confirm')]");
    private readonly By nutPrompt  = By.XPath("//button[contains(text(),'JS Prompt')]");
    private readonly By ketQua     = By.Id("result");

    public JavaScriptAlertsPage(IWebDriver d) : base(d)
    {
        wait.IgnoreExceptionTypes(typeof(NoAlertPresentException));
    }

    public JavaScriptAlertsPage MoAlert()   { Bam(nutAlert);   return this; }
    public JavaScriptAlertsPage MoConfirm() { Bam(nutConfirm); return this; }
    public JavaScriptAlertsPage MoPrompt()  { Bam(nutPrompt);  return this; }

    private IAlert ChoHopThoai() => wait.Until(d => d.SwitchTo().Alert());

    /// <summary>Đọc nội dung TRƯỚC khi Accept/Dismiss (sau khi đóng thì không đọc được nữa).</summary>
    public string DocNoiDungHopThoai() => ChoHopThoai().Text;

    public JavaScriptAlertsPage ChapNhan() { ChoHopThoai().Accept();  return this; }
    public JavaScriptAlertsPage TuChoi()   { ChoHopThoai().Dismiss(); return this; }

    public JavaScriptAlertsPage NhapChu(string chu)
    {
        ChoHopThoai().SendKeys(chu);
        return this;
    }

    public string LayKetQua() => Tim(ketQua).Text;
}
