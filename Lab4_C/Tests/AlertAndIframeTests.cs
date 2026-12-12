using FirstTests.Core;
using FirstTests.Pages;

namespace FirstTests.Tests;

public class JavaScriptAlertsTests : BaseTest
{
    protected override string TrangBatDau => cfg.TheInternetUrl + "javascript_alerts";

    [Test, Category("Alert")]
    public void Alert_ChapNhan_KetQuaGhiNhanDaBam()
    {
        var trang = new JavaScriptAlertsPage(driver).MoAlert();

        Assert.That(trang.DocNoiDungHopThoai(), Is.EqualTo("I am a JS Alert"));
        Assert.That(trang.ChapNhan().LayKetQua(), Is.EqualTo("You successfully clicked an alert"));
    }

    [Test, Category("Alert")]
    public void Confirm_TuChoi_KetQuaLaCancel()
    {
        var trang = new JavaScriptAlertsPage(driver).MoConfirm();

        Assert.That(trang.DocNoiDungHopThoai(), Is.EqualTo("I am a JS Confirm"));
        Assert.That(trang.TuChoi().LayKetQua(), Is.EqualTo("You clicked: Cancel"));
    }

    [Test, Category("Alert")]
    public void Prompt_NhapChuRoiChapNhan_KetQuaCoChuDaNhap()
    {
        var trang = new JavaScriptAlertsPage(driver).MoPrompt();

        Assert.That(trang.DocNoiDungHopThoai(), Is.EqualTo("I am a JS prompt"));
        Assert.That(trang.NhapChu("xin chao").ChapNhan().LayKetQua(), Is.EqualTo("You entered: xin chao"));
    }
}

public class IframeTests : BaseTest
{
    protected override string TrangBatDau => cfg.TheInternetUrl + "iframe";

    [Test, Category("Iframe")]
    public void GoChuVaoTrinhSoanThao_DocLaiDuocDungChu()
    {
        var chu = new IframePage(driver).NhapVaDocVanBan("Xin chao iframe");

        Assert.That(chu, Is.EqualTo("Xin chao iframe"));
    }
}
