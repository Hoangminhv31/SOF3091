using System.Text.Json;
using DuanNet.Data;
using DuanNet.Models;
using DuanNet.Services;

namespace DuanNet.Tests.Unit;

internal sealed class FakeNotifier : IOrderStatusNotifier
{
    public int Calls { get; private set; }
    public Task NotifyAsync(SalesOrder order, CancellationToken cancellationToken = default) { Calls++; return Task.CompletedTask; }
    public Task NotifyShipperLocationAsync(int orderId, double lat, double lng, CancellationToken cancellationToken = default) => Task.CompletedTask;
}

/// <summary>Kiểm thử các công cụ Trợ lý AI được gọi: đọc SQL và thao tác có kiểm soát.</summary>
[TestFixture]
public class AssistantToolsTests
{
    private StoreDbContext _db = null!;
    private FakeNotifier _notifier = null!;
    private AssistantTools _tools = null!;

    [SetUp]
    public void SetUp()
    {
        _db = TestDb.Create();
        _notifier = new FakeNotifier();
        _tools = new AssistantTools(_db, new ReportQueryService(_db), _notifier);
        _db.Orders.AddRange(
            new SalesOrder { OrderCode = "DNPENDING01", CustomerName = "An", Phone = "0900000001", Status = "Pending", Total = 45000, CreatedAt = DateTime.UtcNow },
            new SalesOrder { OrderCode = "DNDONE01", CustomerName = "Bình", Phone = "0900000002", Status = "Completed", Total = 90000, CreatedAt = DateTime.UtcNow, CompletedAt = DateTime.UtcNow, StaffUserId = 3 });
        _db.SaveChanges();
    }

    [TearDown]
    public void TearDown() => _db.Dispose();

    private async Task<JsonElement> Run(string tool, object args, bool allow = false)
    {
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(args));
        var json = await _tools.ExecuteAsync(tool, doc.RootElement.Clone(), allow, staffId: 1, CancellationToken.None);
        return JsonDocument.Parse(json).RootElement.Clone();
    }

    [Test, Description("[Positive] Đếm đơn theo trạng thái từ SQL")]
    public async Task CountOrders_ReturnsCounts()
    {
        var r = await Run("count_orders_by_status", new { });
        Assert.That(r.GetProperty("counts").GetProperty("Pending").GetInt32(), Is.EqualTo(1));
    }

    [Test, Description("[Positive] Liệt kê đơn chờ xác nhận")]
    public async Task ListOrders_FiltersByStatus()
    {
        var r = await Run("list_orders", new { status = "Pending" });
        Assert.Multiple(() =>
        {
            Assert.That(r.GetProperty("count").GetInt32(), Is.EqualTo(1));
            Assert.That(r.GetProperty("orders")[0].GetProperty("code").GetString(), Is.EqualTo("DNPENDING01"));
        });
    }

    [Test, Description("[Positive] Báo cáo doanh thu trả về link xuất Excel và PDF")]
    public async Task Revenue_ReturnsExportLinks()
    {
        var r = await Run("get_revenue_report", new { group_by = "day" });
        var links = r.GetProperty("export_links");
        Assert.Multiple(() =>
        {
            Assert.That(links.GetProperty("excel").GetString(), Does.StartWith("/Reports/ExportExcel?"));
            Assert.That(links.GetProperty("pdf").GetString(), Does.StartWith("/Reports/ExportPdf?"));
        });
    }

    [Test, Description("[Positive] Bật quyền thao tác → xác nhận đơn Pending thành công và gửi thông báo realtime")]
    public async Task ConfirmOrder_WhenAllowed_Succeeds()
    {
        var r = await Run("confirm_order", new { code = "DNPENDING01" }, allow: true);
        Assert.Multiple(() =>
        {
            Assert.That(r.GetProperty("ok").GetBoolean(), Is.True);
            Assert.That(_db.Orders.Single(x => x.OrderCode == "DNPENDING01").Status, Is.EqualTo("Confirmed"));
            Assert.That(_notifier.Calls, Is.EqualTo(1));
        });
    }

    [Test, Description("[Positive] Hủy đơn có lý do → lưu lý do, người hủy và thời điểm hủy")]
    public async Task CancelOrder_WithReason_SavesAudit()
    {
        var r = await Run("cancel_order", new { code = "DNPENDING01", reason = "Khách đổi ý" }, allow: true);
        var o = _db.Orders.Single(x => x.OrderCode == "DNPENDING01");
        Assert.Multiple(() =>
        {
            Assert.That(r.GetProperty("ok").GetBoolean(), Is.True);
            Assert.That(o.Status, Is.EqualTo("Cancelled"));
            Assert.That(o.CancellationReason, Is.EqualTo("Khách đổi ý"));
            Assert.That(o.CancelledByStaffUserId, Is.EqualTo(1));
            Assert.That(o.CancelledAt, Is.Not.Null);
        });
    }

    [Test, Description("[Negative] Chưa bật quyền thao tác → trợ lý KHÔNG được đổi trạng thái đơn")]
    public async Task ConfirmOrder_WhenNotAllowed_IsBlocked()
    {
        var r = await Run("confirm_order", new { code = "DNPENDING01" }, allow: false);
        Assert.Multiple(() =>
        {
            Assert.That(r.GetProperty("error").GetString(), Does.Contain("bị tắt"));
            Assert.That(_db.Orders.Single(x => x.OrderCode == "DNPENDING01").Status, Is.EqualTo("Pending"));
        });
    }

    [Test, Description("[Negative] Hủy đơn thiếu lý do bị từ chối, đơn giữ nguyên")]
    public async Task CancelOrder_WithoutReason_Rejected()
    {
        var r = await Run("cancel_order", new { code = "DNPENDING01", reason = "" }, allow: true);
        Assert.Multiple(() =>
        {
            Assert.That(r.GetProperty("ok").GetBoolean(), Is.False);
            Assert.That(_db.Orders.Single(x => x.OrderCode == "DNPENDING01").Status, Is.EqualTo("Pending"));
        });
    }

    [Test, Description("[Negative] Đơn đã hoàn tất không thể bị trợ lý hủy")]
    public async Task CancelOrder_Completed_Rejected()
    {
        var r = await Run("cancel_order", new { code = "DNDONE01", reason = "thử" }, allow: true);
        Assert.Multiple(() =>
        {
            Assert.That(r.GetProperty("ok").GetBoolean(), Is.False);
            Assert.That(_db.Orders.Single(x => x.OrderCode == "DNDONE01").Status, Is.EqualTo("Completed"));
        });
    }

    [Test, Description("[Negative] Mã đơn không tồn tại → báo lỗi rõ ràng")]
    public async Task GetOrder_Unknown_ReturnsError()
    {
        var r = await Run("get_order", new { code = "KHONGCO" });
        Assert.That(r.GetProperty("error").GetString(), Does.Contain("Không tìm thấy"));
    }

    [Test, Description("[Negative] Công cụ lạ (ví dụ chạy SQL tự do) không tồn tại")]
    public async Task UnknownTool_ReturnsError()
    {
        var r = await Run("run_sql", new { query = "DROP TABLE Orders" }, allow: true);
        Assert.Multiple(() =>
        {
            Assert.That(r.GetProperty("error").GetString(), Does.Contain("không tồn tại"));
            Assert.That(_db.Orders.Count(), Is.EqualTo(2));
        });
    }

    [Test, Description("[Negative] Lọc đơn theo trạng thái không hợp lệ bị từ chối")]
    public async Task ListOrders_InvalidStatus_ReturnsError()
    {
        var r = await Run("list_orders", new { status = "Hacked" });
        Assert.That(r.TryGetProperty("error", out _), Is.True);
    }
}
