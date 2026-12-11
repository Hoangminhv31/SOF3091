using DuanNet.Data;
using DuanNet.Models;
using Microsoft.EntityFrameworkCore;

namespace DuanNet.Services;

/// <summary>Truy vấn dữ liệu báo cáo doanh thu từ SQL. Dùng chung cho trang Báo cáo, xuất file và Trợ lý AI.</summary>
public class ReportQueryService(StoreDbContext db)
{
    public static string NormalizeGroupBy(string? groupBy) =>
        groupBy is "month" or "product" or "staff" ? groupBy : "day";

    public async Task<ReportViewModel> BuildAsync(DateTime? from, DateTime? to, string? groupBy, CancellationToken ct = default)
    {
        var localToday = StoreClock.ToVietnamTime(DateTime.UtcNow).Date;
        var start = (from ?? localToday.AddDays(-29)).Date;
        var end = (to ?? localToday).Date;
        var model = new ReportViewModel { From = start, To = end, GroupBy = NormalizeGroupBy(groupBy) };
        if (start > end) return model;

        var utcStart = StoreClock.VietnamDateToUtc(start);
        var utcEnd = StoreClock.VietnamDateToUtc(end.AddDays(1));
        var completed = db.Orders.AsNoTracking().Where(x => x.Status == "Completed" && (x.CompletedAt ?? x.CreatedAt) >= utcStart && (x.CompletedAt ?? x.CreatedAt) < utcEnd);
        model.OrderCount = await completed.CountAsync(ct);
        model.TotalRevenue = await completed.Select(x => (decimal?)x.Total).SumAsync(ct) ?? 0;

        if (model.GroupBy is "day" or "month")
        {
            var raw = await completed.Select(x => new { EffectiveAt = x.CompletedAt ?? x.CreatedAt, x.Total }).ToListAsync(ct);
            var local = raw.Select(x => new { LocalAt = StoreClock.ToVietnamTime(x.EffectiveAt), x.Total });
            if (model.GroupBy == "month")
            {
                model.Rows = local.GroupBy(x => new { x.LocalAt.Year, x.LocalAt.Month })
                    .Select(g => new { g.Key.Year, g.Key.Month, Count = g.Count(), Revenue = g.Sum(x => x.Total) })
                    .OrderBy(x => x.Year).ThenBy(x => x.Month)
                    .Select(x => new ReportRowViewModel { Label = $"{x.Month:00}/{x.Year}", OrderCount = x.Count, Revenue = x.Revenue }).ToList();
            }
            else
            {
                model.Rows = local.GroupBy(x => x.LocalAt.Date)
                    .Select(g => new { Date = g.Key, Count = g.Count(), Revenue = g.Sum(x => x.Total) })
                    .OrderBy(x => x.Date)
                    .Select(x => new ReportRowViewModel { Label = x.Date.ToString("dd/MM/yyyy"), OrderCount = x.Count, Revenue = x.Revenue }).ToList();
            }
        }
        else if (model.GroupBy == "product")
        {
            model.Rows = await db.OrderItems.AsNoTracking()
                .Where(x => x.Order.Status == "Completed" && (x.Order.CompletedAt ?? x.Order.CreatedAt) >= utcStart && (x.Order.CompletedAt ?? x.Order.CreatedAt) < utcEnd)
                .GroupBy(x => x.ProductName)
                .Select(g => new ReportRowViewModel { Label = g.Key, OrderCount = g.Select(x => x.OrderId).Distinct().Count(), Quantity = g.Sum(x => x.Quantity), Revenue = g.Sum(x => x.LineTotal) })
                .OrderByDescending(x => x.Revenue).ToListAsync(ct);
        }
        else
        {
            model.Rows = await completed.GroupBy(x => x.StaffUser == null ? "Đơn khách đặt qua QR" : x.StaffUser.FullName)
                .Select(g => new ReportRowViewModel { Label = g.Key, OrderCount = g.Count(), Revenue = g.Sum(x => x.Total) })
                .OrderByDescending(x => x.Revenue).ToListAsync(ct);
        }
        return model;
    }

    /// <summary>Đếm số đơn theo trạng thái (mọi trạng thái, không lọc ngày).</summary>
    public async Task<Dictionary<string, int>> CountByStatusAsync(CancellationToken ct = default)
    {
        var rows = await db.Orders.AsNoTracking().GroupBy(x => x.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() }).ToListAsync(ct);
        return rows.ToDictionary(x => x.Status, x => x.Count);
    }
}
