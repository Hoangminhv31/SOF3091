using DuanNet.Data;
using DuanNet.Models;
using DuanNet.Services;

namespace DuanNet.Tests.Unit;

/// <summary>Kiểm thử truy vấn dữ liệu báo cáo doanh thu (DB trong bộ nhớ).</summary>
[TestFixture]
public class ReportQueryServiceTests
{
    private StoreDbContext _db = null!;
    private ReportQueryService _service = null!;
    private static readonly DateTime Day = new(2026, 12, 1);

    [SetUp]
    public void SetUp()
    {
        _db = TestDb.Create();
        _service = new ReportQueryService(_db);
        var cat = new Category { Name = "Cà phê" };
        var latte = new Product { Name = "Latte", Price = 50000, Category = cat };
        var bacxiu = new Product { Name = "Bạc xỉu", Price = 40000, Category = cat };
        var staff = new StaffUser { UserName = "nv1", FullName = "Nhân viên 1" };
        _db.AddRange(cat, latte, bacxiu, staff);
        _db.SaveChanges();

        AddOrder("A1", "Completed", Day.AddHours(3), staff, (latte, 2));            // 100.000
        AddOrder("A2", "Completed", Day.AddDays(1).AddHours(3), null, (bacxiu, 1), (latte, 1)); // 90.000 (đơn QR)
        AddOrder("A3", "Cancelled", Day.AddHours(4), staff, (latte, 5));            // không tính
        AddOrder("A4", "Pending", Day.AddHours(5), staff, (latte, 1));              // không tính
        AddOrder("A5", "Completed", Day.AddMonths(-2), staff, (latte, 1));          // ngoài khoảng
    }

    [TearDown]
    public void TearDown() => _db.Dispose();

    private void AddOrder(string code, string status, DateTime utc, StaffUser? staff, params (Product P, int Q)[] lines)
    {
        var o = new SalesOrder { OrderCode = code, CustomerName = "K", Phone = "0900000000", Status = status, CreatedAt = utc, CompletedAt = status == "Completed" ? utc : null, StaffUser = staff };
        foreach (var (p, q) in lines)
            o.Items.Add(new SalesOrderItem { Product = p, ProductName = p.Name, UnitPrice = p.Price, Quantity = q, LineTotal = p.Price * q });
        o.Total = o.Items.Sum(i => i.LineTotal);
        _db.Orders.Add(o);
        _db.SaveChanges();
    }

    private Task<ReportViewModel> Build(string groupBy) => _service.BuildAsync(Day, Day.AddDays(7), groupBy);

    [Test, Description("Doanh thu chỉ tính đơn Hoàn tất, bỏ đơn đã hủy / chờ xác nhận / ngoài khoảng ngày")]
    public async Task Revenue_CountsOnlyCompletedInRange()
    {
        var m = await Build("day");
        Assert.Multiple(() =>
        {
            Assert.That(m.OrderCount, Is.EqualTo(2));
            Assert.That(m.TotalRevenue, Is.EqualTo(190000m));
        });
    }

    [Test, Description("Nhóm theo ngày: 2 dòng, đúng nhãn dd/MM/yyyy")]
    public async Task GroupByDay_ReturnsOneRowPerDay()
    {
        var m = await Build("day");
        Assert.That(m.Rows.Select(r => r.Label), Is.EqualTo(new[] { "01/12/2026", "02/12/2026" }));
    }

    [Test, Description("Nhóm theo tháng: gộp vào 1 dòng 12/2026")]
    public async Task GroupByMonth_MergesIntoOneRow()
    {
        var m = await Build("month");
        Assert.Multiple(() =>
        {
            Assert.That(m.Rows, Has.Count.EqualTo(1));
            Assert.That(m.Rows[0].Label, Is.EqualTo("12/2026"));
            Assert.That(m.Rows[0].Revenue, Is.EqualTo(190000m));
        });
    }

    [Test, Description("Nhóm theo đồ uống: Latte bán 3 ly, Bạc xỉu 1 ly, sắp theo doanh thu giảm dần")]
    public async Task GroupByProduct_SumsQuantity()
    {
        var m = await Build("product");
        Assert.Multiple(() =>
        {
            Assert.That(m.Rows[0].Label, Is.EqualTo("Latte"));
            Assert.That(m.Rows[0].Quantity, Is.EqualTo(3));
            Assert.That(m.Rows[1].Label, Is.EqualTo("Bạc xỉu"));
            Assert.That(m.Rows[1].Quantity, Is.EqualTo(1));
        });
    }

    [Test, Description("Nhóm theo nhân viên: đơn khách QR được gom thành 'Đơn khách đặt qua QR'")]
    public async Task GroupByStaff_LabelsQrOrders()
    {
        var m = await Build("staff");
        Assert.That(m.Rows.Select(r => r.Label), Is.EquivalentTo(new[] { "Nhân viên 1", "Đơn khách đặt qua QR" }));
    }

    [Test, Description("[Negative] Ngày bắt đầu sau ngày kết thúc → không có dữ liệu, không lỗi")]
    public async Task InvalidRange_ReturnsEmpty()
    {
        var m = await _service.BuildAsync(Day.AddDays(5), Day, "day");
        Assert.Multiple(() =>
        {
            Assert.That(m.Rows, Is.Empty);
            Assert.That(m.TotalRevenue, Is.EqualTo(0m));
        });
    }

    [Test, Description("[Negative] Kiểu nhóm lạ được đưa về 'day'")]
    public async Task UnknownGroupBy_FallsBackToDay()
    {
        var m = await Build("hack'; DROP TABLE Orders;--");
        Assert.That(m.GroupBy, Is.EqualTo("day"));
    }

    [Test, Description("Đếm đơn theo trạng thái")]
    public async Task CountByStatus_ReturnsAllStatuses()
    {
        var c = await _service.CountByStatusAsync();
        Assert.Multiple(() =>
        {
            Assert.That(c["Completed"], Is.EqualTo(3));
            Assert.That(c["Cancelled"], Is.EqualTo(1));
            Assert.That(c["Pending"], Is.EqualTo(1));
        });
    }
}
