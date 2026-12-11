using DuanNet.Controllers;

namespace DuanNet.Tests.Unit;

/// <summary>
/// TEST CỐ TÌNH SAI để xem báo cáo HTML hiện "kết quả mong đợi" khác "kết quả thực tế".
/// Bỏ qua khi chạy thật:   dotnet test --filter "Category!=DemoLoi"
/// Demo xong thì xóa file này.
/// </summary>
[TestFixture, Category("DemoLoi")]
public class DemoLoiBaoCaoTests
{
    [Test, Description("DEMO LỖI: nhãn của trạng thái Confirmed phải là 'Chờ xác nhận' (cố tình sai)")]
    [Property("Expected", "Trạng thái Confirmed hiển thị nhãn \"Chờ xác nhận\"")]
    public void Demo_StatusLabel_Confirmed_CoTinhSai()
    {
        Assert.That(StatusLabels.All["Confirmed"], Is.EqualTo("Chờ xác nhận"),
            "Nhãn trạng thái Confirmed không đúng");
    }
}
