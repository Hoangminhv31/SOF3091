using DuanNet.Data;
using DuanNet.Models;
using DuanNet.Options;
using DuanNet.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DuanNet.Tests.Unit;

/// <summary>Kiểm thử Trợ lý AI ở chế độ ngoại tuyến (không cần API key / Internet): hiểu tiếng Việt → gọi đúng công cụ.</summary>
[TestFixture]
public class AssistantServiceTests
{
    private StoreDbContext _db = null!;
    private AssistantService _assistant = null!;

    [SetUp]
    public void SetUp()
    {
        _db = TestDb.Create();
        var tools = new AssistantTools(_db, new ReportQueryService(_db), new FakeNotifier());
        _assistant = new AssistantService(new HttpClient(), Microsoft.Extensions.Options.Options.Create(new AssistantOptions()), tools, NullLogger<AssistantService>.Instance);

        var cat = new Category { Name = "Trà" };
        var tea = new Product { Name = "Trà đào cam sả", Price = 45000, Category = cat };
        var order = new SalesOrder { OrderCode = "DN0123456789", CustomerName = "An", Phone = "0900000001", Status = "Pending", CreatedAt = DateTime.UtcNow, Total = 45000 };
        order.Items.Add(new SalesOrderItem { Product = tea, ProductName = tea.Name, UnitPrice = 45000, Quantity = 1, LineTotal = 45000 });
        var done = new SalesOrder { OrderCode = "DN9999999999", CustomerName = "Bình", Phone = "0900000002", Status = "Completed", CreatedAt = DateTime.UtcNow, CompletedAt = DateTime.UtcNow, Total = 90000 };
        done.Items.Add(new SalesOrderItem { Product = tea, ProductName = tea.Name, UnitPrice = 45000, Quantity = 2, LineTotal = 90000 });
        _db.AddRange(cat, tea, order, done);
        _db.SaveChanges();
    }

    [TearDown]
    public void TearDown() => _db.Dispose();

    private Task<AssistantReply> Ask(string msg, bool allow = false) => _assistant.OfflineAsync(msg, allow, 1, CancellationToken.None);

    [Test, Description("Không có API key → HasApiKey = false (chạy chế độ ngoại tuyến)")]
    public void NoApiKey_IsOffline() => Assert.That(_assistant.HasApiKey, Is.False);

    [Test, Description("'Doanh thu hôm nay' → gọi get_revenue_report và nêu số tiền 90.000")]
    public async Task Revenue_Today_CallsReportTool()
    {
        var r = await Ask("Doanh thu hôm nay là bao nhiêu?");
        Assert.Multiple(() =>
        {
            Assert.That(r.ToolCalls.Any(c => c.StartsWith("get_revenue_report")), Is.True);
            Assert.That(r.Text, Does.Contain("90"));
            Assert.That(r.Text, Does.Contain("/Reports/ExportExcel"));
        });
    }

    [Test, Description("'Đơn nào đang chờ xác nhận?' → liệt kê đơn Pending")]
    public async Task PendingOrders_AreListed()
    {
        var r = await Ask("Đơn nào đang chờ xác nhận?");
        Assert.That(r.Text, Does.Contain("DN0123456789"));
    }

    [Test, Description("'Top món bán chạy' → trả về tên món")]
    public async Task TopProducts_ReturnsProductName()
    {
        var r = await Ask("Top món bán chạy hôm nay");
        Assert.That(r.Text, Does.Contain("Trà đào cam sả"));
    }

    [Test, Description("Tra cứu đơn theo mã")]
    public async Task OrderLookup_ByCode()
    {
        var r = await Ask("Xem đơn DN0123456789");
        Assert.Multiple(() =>
        {
            Assert.That(r.Text, Does.Contain("Chờ xác nhận"));
            Assert.That(r.Text, Does.Contain("An"));
        });
    }

    [Test, Description("[Positive] Bật quyền + 'Xác nhận đơn <mã>' → đơn chuyển sang Đã xác nhận")]
    public async Task ConfirmByChat_WhenAllowed()
    {
        var r = await Ask("Xác nhận đơn DN0123456789", allow: true);
        Assert.Multiple(() =>
        {
            Assert.That(r.Text, Does.StartWith("✅"));
            Assert.That(_db.Orders.Single(o => o.OrderCode == "DN0123456789").Status, Is.EqualTo("Confirmed"));
        });
    }

    [Test, Description("[Negative] Tắt quyền thao tác → 'Xác nhận đơn' bị chặn, đơn giữ nguyên")]
    public async Task ConfirmByChat_WhenNotAllowed_Blocked()
    {
        var r = await Ask("Xác nhận đơn DN0123456789", allow: false);
        Assert.Multiple(() =>
        {
            Assert.That(r.Text, Does.StartWith("❌"));
            Assert.That(_db.Orders.Single(o => o.OrderCode == "DN0123456789").Status, Is.EqualTo("Pending"));
        });
    }

    [Test, Description("[Negative] 'Hủy đơn' không nêu lý do → trợ lý hỏi lại, không hủy")]
    public async Task CancelByChat_WithoutReason_AsksAgain()
    {
        var r = await Ask("Hủy đơn DN0123456789", allow: true);
        Assert.Multiple(() =>
        {
            Assert.That(r.Text, Does.Contain("lý do"));
            Assert.That(_db.Orders.Single(o => o.OrderCode == "DN0123456789").Status, Is.EqualTo("Pending"));
        });
    }

    [Test, Description("Hủy đơn kèm lý do → thành công")]
    public async Task CancelByChat_WithReason_Succeeds()
    {
        var r = await Ask("Hủy đơn DN0123456789 lý do: khách đổi ý", allow: true);
        var o = _db.Orders.Single(x => x.OrderCode == "DN0123456789");
        Assert.Multiple(() =>
        {
            Assert.That(r.Text, Does.StartWith("✅"));
            Assert.That(o.Status, Is.EqualTo("Cancelled"));
            Assert.That(o.CancellationReason, Does.Contain("khách đổi ý"));
        });
    }

    [Test, Description("[Negative] Câu hỏi ngoài phạm vi → trả lời hướng dẫn, không gọi công cụ")]
    public async Task OutOfScope_ReturnsHelp()
    {
        var r = await Ask("Hôm nay trời đẹp không?");
        Assert.Multiple(() =>
        {
            Assert.That(r.ToolCalls, Is.Empty);
            Assert.That(r.Text, Does.Contain("Mình hỗ trợ"));
        });
    }

    [Test, Description("Bỏ dấu tiếng Việt để so khớp từ khóa (Đ → d)")]
    public void Normalize_RemovesDiacritics()
        => Assert.That(AssistantService.Normalize("Đơn chờ xác nhận"), Is.EqualTo("don cho xac nhan"));

    [Test, Description("Nhận diện khoảng thời gian: hôm nay, 7 ngày, tháng này, tháng trước")]
    public void Period_ParsesVietnamesePhrases()
    {
        var today = new DateTime(2026, 12, 8);
        Assert.Multiple(() =>
        {
            Assert.That(AssistantService.Period("hom nay", today).From, Is.EqualTo(today));
            Assert.That(AssistantService.Period("7 ngay qua", today).From, Is.EqualTo(today.AddDays(-6)));
            Assert.That(AssistantService.Period("thang nay", today).From, Is.EqualTo(new DateTime(2026, 12, 1)));
            Assert.That(AssistantService.Period("thang truoc", today).To, Is.EqualTo(new DateTime(2026, 11, 30)));
        });
    }
}
