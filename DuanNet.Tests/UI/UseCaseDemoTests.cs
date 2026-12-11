using OpenQA.Selenium;

namespace DuanNet.Tests.UI;

/// <summary>
/// Kịch bản DEMO use case chạy tự động trên trình duyệt thật (mỗi bước chụp ảnh vào TestReports/.../screenshots/demo).
/// Mã UC khớp với docs/DEMO_USECASE.md. Cần: web đang chạy, đã chạy Database/03_DemoData.sql,
/// và khai báo DUANNET_ADMIN_USER / DUANNET_ADMIN_PASS trong test.runsettings.
/// </summary>
[TestFixture]
public class UseCaseDemoTests : UiTestBase
{
    [Test, Description("UC01 [Positive] Quản lý đăng nhập và vào Tổng quan")]
    public void UC01_AdminLogin()
    {
        LoginAsAdmin();
        Snap("Dashboard sau đăng nhập");
        Assert.That(CurrentPath, Does.StartWith("/Dashboard").IgnoreCase);
    }

    [Test, Description("UC02 [Negative] Chưa đăng nhập mà vào /Reports thì bị chuyển về trang đăng nhập")]
    public void UC02_Reports_RequiresLogin()
    {
        Open("/Reports");
        Snap("Bị chuyển về đăng nhập");
        Assert.That(CurrentPath, Does.StartWith("/Auth/Login").IgnoreCase);
    }

    [Test, Description("UC03 [Positive] Khách tra cứu đơn demo DEMOPEND01 bằng Mã đơn + SĐT")]
    public void UC03_Customer_TracksDemoOrder()
    {
        Open("/track-order");
        Type("#OrderCode", "DEMOPEND01");
        Type("#Phone", "0900000001");
        Click("button.button-primary[type=submit]");
        Snap("Kết quả tra cứu đơn");
        if (Driver.PageSource.Contains("Không tìm thấy đơn phù hợp"))
            Assert.Ignore("Chưa có dữ liệu demo: hãy chạy Database/03_DemoData.sql.");
        Assert.That(Driver.PageSource, Does.Contain("DEMOPEND01"));
    }

    [Test, Description("UC04 [Positive] Quản lý xem báo cáo: có biểu đồ và 3 nút xuất Excel / PDF / PNG")]
    public void UC04_Reports_ShowsChartAndExportButtons()
    {
        LoginAsAdmin();
        Open("/Reports");
        Snap("Trang báo cáo có biểu đồ");
        Assert.Multiple(() =>
        {
            Assert.That(Find("#report-chart").Displayed, Is.True, "Thiếu biểu đồ");
            Assert.That(Find("#export-excel").GetAttribute("href"), Does.Contain("/Reports/ExportExcel"));
            Assert.That(Find("#export-pdf").GetAttribute("href"), Does.Contain("/Reports/ExportPdf"));
            Assert.That(Find("#export-png").Displayed, Is.True, "Thiếu nút PNG");
        });
    }

    [Test, Description("UC05 [Positive] Xuất báo cáo: Excel trả về .xlsx, PDF trả về application/pdf")]
    public void UC05_Reports_ExportEndpointsWork()
    {
        LoginAsAdmin();
        Open("/Reports");
        var excel = FetchInBrowser("/Reports/ExportExcel").Split('|');
        var pdf = FetchInBrowser("/Reports/ExportPdf").Split('|');
        Snap("Đã gọi xuất Excel/PDF");
        Assert.Multiple(() =>
        {
            Assert.That(excel[0], Is.EqualTo("200"), "Xuất Excel không thành công");
            Assert.That(excel[1], Does.Contain("spreadsheetml"));
            Assert.That(pdf[0], Is.EqualTo("200"), "Xuất PDF không thành công");
            Assert.That(pdf[1], Does.Contain("application/pdf"));
        });
    }

    [Test, Description("UC06 [Negative] Xuất báo cáo với khoảng ngày sai (từ > đến) bị từ chối, không sinh file")]
    public void UC06_Reports_ExportWithInvalidRange_Rejected()
    {
        LoginAsAdmin();
        Open("/Reports");
        var res = FetchInBrowser("/Reports/ExportPdf?from=2026-12-31&to=2026-01-01").Split('|');
        Assert.That(res[0], Is.EqualTo("400"));
    }

    [Test, Description("UC07 [Positive] Trợ lý AI trả lời câu hỏi về đơn chờ xác nhận (đọc dữ liệu SQL)")]
    public void UC07_Assistant_AnswersPendingOrders()
    {
        LoginAsAdmin();
        Open("/Assistant");
        Snap("Trang Trợ lý AI");
        Click("[data-q='Đơn nào đang chờ xác nhận?']");
        WaitUntil(() => Driver.FindElements(By.CssSelector(".assistant-bot")).Count >= 2
                        && !Driver.FindElements(By.CssSelector(".assistant-bot")).Last().Text.Contains("Đang xử lý"),
            "Trợ lý không trả lời", seconds: 30);
        Snap("Trợ lý trả lời");
        var reply = Driver.FindElements(By.CssSelector(".assistant-bot")).Last().Text;
        Assert.That(reply, Does.Not.Contain("❌"));
        Assert.That(reply, Does.Contain("đơn").IgnoreCase);
    }

    [Test, Description("UC08 [Negative] Trợ lý AI từ chối xác nhận đơn khi chưa bật quyền thao tác")]
    public void UC08_Assistant_BlocksActionsWhenDisabled()
    {
        LoginAsAdmin();
        Open("/Assistant");
        Type("#chat-input", "Xác nhận đơn DEMOPEND01");
        Click("#chat-send");
        WaitUntil(() => Driver.FindElements(By.CssSelector(".assistant-bot")).Count >= 2
                        && !Driver.FindElements(By.CssSelector(".assistant-bot")).Last().Text.Contains("Đang xử lý"),
            "Trợ lý không trả lời", seconds: 30);
        Snap("Trợ lý từ chối thao tác");
        var reply = Driver.FindElements(By.CssSelector(".assistant-bot")).Last().Text;
        Assert.That(reply, Does.Contain("bị tắt").Or.Contain("đang bị tắt").Or.Contain("Thao tác"));
    }
}
