using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using DuanNet.Data;
using DuanNet.Models;
using Microsoft.EntityFrameworkCore;
using DuanNet.Controllers;


namespace DuanNet.Services;

/// <summary>
/// Các "công cụ" Trợ lý AI được phép gọi: đọc dữ liệu SQL (doanh thu, đơn hàng, món bán chạy)
/// và thao tác có kiểm soát (xác nhận / hủy đơn) theo đúng luật của <see cref="OrderWorkflow"/>.
/// Không có công cụ chạy SQL tự do nên không thể bị lợi dụng để xóa/sửa dữ liệu ngoài ý muốn.
/// </summary>
public class AssistantTools(StoreDbContext db, ReportQueryService reports, IOrderStatusNotifier notifier)
{
    public static readonly string[] ActionToolNames = ["confirm_order", "cancel_order"];

    public static JsonArray Definitions() => JsonNode.Parse("""
    [
      {"name":"get_revenue_report","description":"Doanh thu và số hóa đơn đã hoàn tất trong khoảng ngày, nhóm theo day|month|product|staff. Dùng khi hỏi về doanh thu, báo cáo.",
       "input_schema":{"type":"object","properties":{"from":{"type":"string","description":"Ngày bắt đầu yyyy-MM-dd (mặc định 30 ngày trước)"},"to":{"type":"string","description":"Ngày kết thúc yyyy-MM-dd (mặc định hôm nay)"},"group_by":{"type":"string","enum":["day","month","product","staff"]}}}},
      {"name":"get_top_products","description":"Các đồ uống/món bán chạy nhất theo doanh thu trong khoảng ngày.",
       "input_schema":{"type":"object","properties":{"from":{"type":"string"},"to":{"type":"string"},"limit":{"type":"integer","description":"Số món, mặc định 5"}}}},
      {"name":"count_orders_by_status","description":"Đếm số đơn theo trạng thái Pending/Confirmed/Completed/Cancelled.","input_schema":{"type":"object","properties":{}}},
      {"name":"list_orders","description":"Liệt kê đơn gần đây, có thể lọc theo trạng thái.",
       "input_schema":{"type":"object","properties":{"status":{"type":"string","enum":["Pending","Confirmed","Completed","Cancelled"]},"limit":{"type":"integer"}}}},
      {"name":"get_order","description":"Xem chi tiết một đơn theo mã đơn.","input_schema":{"type":"object","properties":{"code":{"type":"string"}},"required":["code"]}},
      {"name":"confirm_order","description":"THAO TÁC: xác nhận đơn đang Pending. Chỉ gọi khi người dùng yêu cầu rõ ràng.","input_schema":{"type":"object","properties":{"code":{"type":"string"}},"required":["code"]}},
      {"name":"cancel_order","description":"THAO TÁC: hủy đơn (bắt buộc có lý do). Chỉ gọi khi người dùng yêu cầu rõ ràng.","input_schema":{"type":"object","properties":{"code":{"type":"string"},"reason":{"type":"string"}},"required":["code","reason"]}}
    ]
    """)!.AsArray();

    public async Task<string> ExecuteAsync(string name, JsonElement input, bool allowActions, int staffId, CancellationToken ct)
    {
        try
        {
            if (ActionToolNames.Contains(name) && !allowActions)
                return Json(new { error = "Thao tác này đang bị tắt. Hãy bật 'Cho phép trợ lý thực hiện thao tác' rồi yêu cầu lại." });

            return name switch
            {
                "get_revenue_report" => await RevenueAsync(input, ct),
                "get_top_products" => await TopProductsAsync(input, ct),
                "count_orders_by_status" => Json(new { counts = await reports.CountByStatusAsync(ct) }),
                "list_orders" => await ListOrdersAsync(input, ct),
                "get_order" => await GetOrderAsync(Str(input, "code"), ct),
                "confirm_order" => await ChangeStatusAsync(Str(input, "code"), "Confirmed", null, staffId, ct),
                "cancel_order" => await ChangeStatusAsync(Str(input, "code"), "Cancelled", Str(input, "reason"), staffId, ct),
                _ => Json(new { error = $"Công cụ '{name}' không tồn tại." })
            };
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Json(new { error = "Không thực hiện được: " + ex.Message });
        }
    }

    // ---------- Công cụ đọc ----------
    private async Task<string> RevenueAsync(JsonElement input, CancellationToken ct)
    {
        var model = await reports.BuildAsync(Date(input, "from"), Date(input, "to"), Str(input, "group_by"), ct);
        if (model.From > model.To) return Json(new { error = "Ngày bắt đầu phải trước hoặc bằng ngày kết thúc." });
        var q = $"from={model.From:yyyy-MM-dd}&to={model.To:yyyy-MM-dd}&groupBy={model.GroupBy}";
        return Json(new
        {
            from = model.From.ToString("yyyy-MM-dd"), to = model.To.ToString("yyyy-MM-dd"), group_by = model.GroupBy,
            total_revenue_vnd = model.TotalRevenue, completed_orders = model.OrderCount,
            rows = model.Rows.Take(31).Select(r => new { label = r.Label, orders = r.OrderCount, quantity = r.Quantity, revenue_vnd = r.Revenue }),
            export_links = new { excel = "/Reports/ExportExcel?" + q, pdf = "/Reports/ExportPdf?" + q, page = "/Reports?" + q }
        });
    }

    private async Task<string> TopProductsAsync(JsonElement input, CancellationToken ct)
    {
        var model = await reports.BuildAsync(Date(input, "from"), Date(input, "to"), "product", ct);
        var limit = Math.Clamp(Int(input, "limit") ?? 5, 1, 20);
        return Json(new
        {
            from = model.From.ToString("yyyy-MM-dd"), to = model.To.ToString("yyyy-MM-dd"),
            top = model.Rows.Take(limit).Select(r => new { product = r.Label, quantity = r.Quantity, revenue_vnd = r.Revenue })
        });
    }

    private async Task<string> ListOrdersAsync(JsonElement input, CancellationToken ct)
    {
        var status = Str(input, "status");
        var limit = Math.Clamp(Int(input, "limit") ?? 10, 1, 30);
        var q = db.Orders.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!StatusLabels.All.ContainsKey(status)) return Json(new { error = "Trạng thái không hợp lệ." });
            q = q.Where(x => x.Status == status);
        }
        var rows = await q.OrderByDescending(x => x.CreatedAt).Take(limit)
            .Select(x => new { x.OrderCode, x.CustomerName, x.Status, x.Total, x.CreatedAt, x.FulfillmentType, x.PaymentStatus }).ToListAsync(ct);
        return Json(new
        {
            count = rows.Count,
            orders = rows.Select(x => new
            {
                code = x.OrderCode, customer = x.CustomerName, status = x.Status, total_vnd = x.Total,
                created_local = StoreClock.ToVietnamTime(x.CreatedAt).ToString("dd/MM/yyyy HH:mm"),
                fulfillment = x.FulfillmentType, payment = x.PaymentStatus
            })
        });
    }

    private async Task<string> GetOrderAsync(string? code, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(code)) return Json(new { error = "Thiếu mã đơn." });
        var o = await db.Orders.AsNoTracking().Include(x => x.Items).FirstOrDefaultAsync(x => x.OrderCode == code.Trim(), ct);
        if (o is null) return Json(new { error = $"Không tìm thấy đơn '{code}'." });
        return Json(new
        {
            code = o.OrderCode, customer = o.CustomerName, status = o.Status, status_vi = StatusLabels.All[o.Status],
            total_vnd = o.Total, payment = $"{o.PaymentMethod}/{o.PaymentStatus}", fulfillment = o.FulfillmentType,
            created_local = StoreClock.ToVietnamTime(o.CreatedAt).ToString("dd/MM/yyyy HH:mm"),
            cancellation_reason = o.CancellationReason,
            items = o.Items.Select(i => new { name = i.ProductName, qty = i.Quantity, line_total_vnd = i.LineTotal })
        });
    }

    // ---------- Công cụ thao tác (qua OrderWorkflow) ----------
    private async Task<string> ChangeStatusAsync(string? code, string next, string? reason, int staffId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(code)) return Json(new { error = "Thiếu mã đơn." });
        var order = await db.Orders.FirstOrDefaultAsync(x => x.OrderCode == code.Trim(), ct);
        if (order is null) return Json(new { error = $"Không tìm thấy đơn '{code}'." });

        // Trợ lý chỉ dành cho Admin nên isAdmin = true; vẫn áp dụng đủ luật nghiệp vụ.
        var check = OrderWorkflow.ValidateStatusChange(order, next, isAdmin: true, reason);
        if (!check.Allowed) return Json(new { ok = false, error = check.Error, current_status = order.Status });

        order.Status = next;
        if (next == "Cancelled")
        {
            var notes = new List<string>();
            if (order.PaymentStatus == "Paid") notes.Add("Cần hoàn tiền thủ công cho khách");
            if (!string.IsNullOrWhiteSpace(order.TrackingNumber)) notes.Add("Cần hủy vận đơn GHN thủ công");
            order.CancellationReason = notes.Count > 0 ? $"{reason!.Trim()} ({string.Join("; ", notes)})" : reason!.Trim();
            order.CancelledByStaffUserId = staffId > 0 ? staffId : null;
            order.CancelledAt = DateTime.UtcNow;
        }
        await db.SaveChangesAsync(ct);
        try { await notifier.NotifyAsync(order, ct); } catch { /* thông báo realtime lỗi không làm hỏng thao tác */ }
        return Json(new { ok = true, code = order.OrderCode, new_status = next, new_status_vi = StatusLabels.All[next] });
    }

    // ---------- Tiện ích ----------
    private static string Json(object o) => JsonSerializer.Serialize(o, new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });

    private static string? Str(JsonElement e, string prop) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static int? Int(JsonElement e, string prop) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var i) ? i : null;

    private static DateTime? Date(JsonElement e, string prop) =>
        DateTime.TryParseExact(Str(e, prop), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;
}
