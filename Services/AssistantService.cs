using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using DuanNet.Models;
using DuanNet.Options;
using Microsoft.Extensions.Options;

namespace DuanNet.Services;

public record ChatTurn(string Role, string Content);
public record AssistantReply(string Text, string Mode, IReadOnlyList<string> ToolCalls);

/// <summary>
/// Trợ lý AI cho quản lý: hiểu câu hỏi tiếng Việt, gọi công cụ truy vấn SQL / thao tác đơn hàng rồi trả lời.
/// - Có ApiKey: dùng Claude (tool use) qua Anthropic Messages API.
/// - Không có ApiKey: chế độ ngoại tuyến nhận diện từ khóa, vẫn gọi đúng các công cụ trên (để demo không phụ thuộc mạng).
/// </summary>
public class AssistantService(HttpClient http, IOptions<AssistantOptions> options, AssistantTools tools, ILogger<AssistantService> logger)
{
    private readonly AssistantOptions _opt = options.Value;

    private const string SystemPrompt = """
        Bạn là trợ lý AI của cửa hàng đồ uống Mộc Market, trả lời bằng tiếng Việt, ngắn gọn, chính xác.
        Chỉ dùng dữ liệu lấy từ công cụ; không bịa số liệu. Tiền tệ là VND, định dạng 1.234.567 ₫.
        Doanh thu chỉ tính hóa đơn đã hoàn tất (Completed), không tính đơn đã hủy.
        Với thao tác xác nhận/hủy đơn: chỉ thực hiện khi người dùng yêu cầu rõ ràng và cung cấp mã đơn; hủy đơn bắt buộc có lý do (hỏi lại nếu thiếu).
        Nếu công cụ trả về lỗi, giải thích lỗi đó cho người dùng bằng lời dễ hiểu. Khi có export_links, hãy đưa đường dẫn để họ tải Excel/PDF.
        Hôm nay (giờ Việt Nam) là {TODAY}.
        """;

    public bool HasApiKey => !string.IsNullOrWhiteSpace(_opt.ApiKey);

    public async Task<AssistantReply> ChatAsync(IReadOnlyList<ChatTurn> history, bool allowActions, int staffId, CancellationToken ct)
    {
        var last = history.LastOrDefault(x => x.Role == "user")?.Content ?? "";
        if (!HasApiKey) return await OfflineAsync(last, allowActions, staffId, ct);
        try { return await CallClaudeAsync(history, allowActions, staffId, ct); }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or InvalidOperationException)
        {
            if (ct.IsCancellationRequested) throw;
            logger.LogWarning(ex, "Gọi Claude API lỗi, chuyển sang chế độ ngoại tuyến.");
            var r = await OfflineAsync(last, allowActions, staffId, ct);
            return r with { Text = "⚠ Không kết nối được Claude API, đang dùng chế độ ngoại tuyến.\n\n" + r.Text };
        }
    }

    // ================= Claude (tool use) =================
    private async Task<AssistantReply> CallClaudeAsync(IReadOnlyList<ChatTurn> history, bool allowActions, int staffId, CancellationToken ct)
    {
        var today = StoreClock.ToVietnamTime(DateTime.UtcNow).ToString("dd/MM/yyyy");
        var messages = new JsonArray();
        foreach (var t in history) messages.Add(new JsonObject { ["role"] = t.Role, ["content"] = t.Content });
        var toolCalls = new List<string>();
        var toolDefs = AssistantTools.Definitions();

        for (var round = 0; round <= _opt.MaxToolRounds; round++)
        {
            var body = new JsonObject
            {
                ["model"] = _opt.Model,
                ["max_tokens"] = _opt.MaxTokens,
                ["system"] = SystemPrompt.Replace("{TODAY}", today),
                ["tools"] = JsonNode.Parse(toolDefs.ToJsonString()),
                ["messages"] = JsonNode.Parse(messages.ToJsonString())
            };
            using var req = new HttpRequestMessage(HttpMethod.Post, _opt.BaseUrl.TrimEnd('/') + "/v1/messages")
            {
                Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json")
            };
            req.Headers.Add("x-api-key", _opt.ApiKey);
            req.Headers.Add("anthropic-version", "2023-06-01");
            using var res = await http.SendAsync(req, ct);
            var raw = await res.Content.ReadAsStringAsync(ct);
            if (!res.IsSuccessStatusCode)
                throw new HttpRequestException($"Claude API trả về {(int)res.StatusCode}: {Truncate(raw, 300)}");

            var json = JsonNode.Parse(raw)!;
            var content = json["content"]?.AsArray() ?? new JsonArray();
            var stop = json["stop_reason"]?.GetValue<string>();
            var toolUses = content.Where(c => c?["type"]?.GetValue<string>() == "tool_use").ToList();

            if (stop != "tool_use" || toolUses.Count == 0)
            {
                var text = string.Join("\n", content
                    .Where(c => c?["type"]?.GetValue<string>() == "text")
                    .Select(c => c!["text"]!.GetValue<string>())).Trim();
                return new AssistantReply(text.Length > 0 ? text : "(Trợ lý không có nội dung trả lời.)", "claude", toolCalls);
            }

            messages.Add(new JsonObject { ["role"] = "assistant", ["content"] = JsonNode.Parse(content.ToJsonString()) });
            var results = new JsonArray();
            foreach (var use in toolUses)
            {
                var name = use!["name"]!.GetValue<string>();
                var input = use["input"] ?? new JsonObject();
                using var inputDoc = JsonDocument.Parse(input.ToJsonString());
                toolCalls.Add($"{name}({Truncate(input.ToJsonString(), 120)})");
                var output = await tools.ExecuteAsync(name, inputDoc.RootElement, allowActions, staffId, ct);
                results.Add(new JsonObject
                {
                    ["type"] = "tool_result",
                    ["tool_use_id"] = use["id"]!.GetValue<string>(),
                    ["content"] = output
                });
            }
            messages.Add(new JsonObject { ["role"] = "user", ["content"] = results });
        }
        return new AssistantReply("Trợ lý gọi công cụ quá nhiều lần, vui lòng hỏi cụ thể hơn.", "claude", toolCalls);
    }

    // ================= Chế độ ngoại tuyến =================
    public async Task<AssistantReply> OfflineAsync(string message, bool allowActions, int staffId, CancellationToken ct)
    {
        var calls = new List<string>();
        var text = Normalize(message);
        var code = Regex.Match(message, @"\b(?:DN[0-9A-Fa-f]{6,}|DEMO[0-9A-Za-z]+)\b", RegexOptions.IgnoreCase).Value.ToUpperInvariant();
        var today = StoreClock.ToVietnamTime(DateTime.UtcNow).Date;

        async Task<JsonElement> Run(string name, object args)
        {
            var argJson = JsonSerializer.Serialize(args);
            calls.Add($"{name}({argJson})");
            using var doc = JsonDocument.Parse(argJson);
            var output = await tools.ExecuteAsync(name, doc.RootElement.Clone(), allowActions, staffId, ct);
            using var outDoc = JsonDocument.Parse(output);
            return outDoc.RootElement.Clone();
        }
        AssistantReply Reply(string t) => new(t, "offline", calls);

        // --- Thao tác ---
        if (code.Length > 0 && Regex.IsMatch(text, @"\b(xac nhan|confirm)\b"))
        {
            var r = await Run("confirm_order", new { code });
            return Reply(ActionText(r, "Đã xác nhận đơn " + code + "."));
        }
        if (code.Length > 0 && Regex.IsMatch(text, @"\b(huy|cancel)\b"))
        {
            var reason = Regex.Match(message, @"\b(?:lý do|ly do|vì|vi)\b\s*[:\-]?\s*(.+)$", RegexOptions.IgnoreCase | RegexOptions.Singleline).Groups[1].Value.Trim();
            if (reason.Length == 0) return Reply("Bạn muốn hủy đơn " + code + " với lý do gì? Hãy nhắn lại dạng: “Hủy đơn " + code + " lý do: khách đổi ý”.");
            var r = await Run("cancel_order", new { code, reason });
            return Reply(ActionText(r, "Đã hủy đơn " + code + "."));
        }
        if (code.Length > 0)
        {
            var r = await Run("get_order", new { code });
            if (r.TryGetProperty("error", out var err)) return Reply("❌ " + err.GetString());
            var items = string.Join(", ", r.GetProperty("items").EnumerateArray().Select(i => $"{i.GetProperty("name").GetString()} x{i.GetProperty("qty").GetInt32()}"));
            return Reply($"Đơn {code}: {r.GetProperty("status_vi").GetString()} · {r.GetProperty("total_vnd").GetDecimal():N0} ₫ · khách {r.GetProperty("customer").GetString()}.\nMón: {items}.");
        }

        // --- Truy vấn ---
        if (Regex.IsMatch(text, @"ban chay|top|nhieu nhat"))
        {
            var (from, to, label) = Period(text, today);
            var r = await Run("get_top_products", new { from = from.ToString("yyyy-MM-dd"), to = to.ToString("yyyy-MM-dd"), limit = 5 });
            var top = r.GetProperty("top").EnumerateArray().ToList();
            if (top.Count == 0) return Reply($"Chưa có đơn hoàn tất nào {label}.");
            var sb = new StringBuilder($"Top món bán chạy {label}:\n");
            var i = 1;
            foreach (var p in top) sb.AppendLine($"{i++}. {p.GetProperty("product").GetString()} – {p.GetProperty("quantity").GetInt32()} ly/phần – {p.GetProperty("revenue_vnd").GetDecimal():N0} ₫");
            return Reply(sb.ToString().TrimEnd());
        }
        if (Regex.IsMatch(text, @"cho xac nhan|pending|don moi|chua xu ly"))
        {
            var r = await Run("list_orders", new { status = "Pending", limit = 10 });
            var orders = r.GetProperty("orders").EnumerateArray().ToList();
            if (orders.Count == 0) return Reply("Không có đơn nào đang chờ xác nhận. ✅");
            var sb = new StringBuilder($"Có {orders.Count} đơn chờ xác nhận:\n");
            foreach (var o in orders) sb.AppendLine($"• {o.GetProperty("code").GetString()} – {o.GetProperty("customer").GetString()} – {o.GetProperty("total_vnd").GetDecimal():N0} ₫ ({o.GetProperty("created_local").GetString()})");
            return Reply(sb.ToString().TrimEnd());
        }
        if (Regex.IsMatch(text, @"trang thai|bao nhieu don|so don|dem don"))
        {
            var r = await Run("count_orders_by_status", new { });
            var c = r.GetProperty("counts");
            string N(string k) => c.TryGetProperty(k, out var v) ? v.GetInt32().ToString() : "0";
            return Reply($"Số đơn theo trạng thái: Chờ xác nhận {N("Pending")}, Đã xác nhận {N("Confirmed")}, Hoàn tất {N("Completed")}, Đã hủy {N("Cancelled")}.");
        }
        if (Regex.IsMatch(text, @"doanh thu|bao cao|xuat|excel|pdf"))
        {
            var (from, to, label) = Period(text, today);
            var group = Regex.IsMatch(text, @"thang") && !Regex.IsMatch(text, @"thang nay|thang truoc") ? "month"
                : Regex.IsMatch(text, @"san pham|do uong|mon") ? "product"
                : Regex.IsMatch(text, @"nhan vien") ? "staff" : "day";
            var r = await Run("get_revenue_report", new { from = from.ToString("yyyy-MM-dd"), to = to.ToString("yyyy-MM-dd"), group_by = group });
            if (r.TryGetProperty("error", out var err)) return Reply("❌ " + err.GetString());
            var links = r.GetProperty("export_links");
            return Reply($"Doanh thu {label}: {r.GetProperty("total_revenue_vnd").GetDecimal():N0} ₫ từ {r.GetProperty("completed_orders").GetInt32()} hóa đơn hoàn tất.\n" +
                         $"Tải báo cáo: Excel {links.GetProperty("excel").GetString()} · PDF {links.GetProperty("pdf").GetString()} · Xem chi tiết {links.GetProperty("page").GetString()}");
        }

        return Reply("Mình hỗ trợ: doanh thu (hôm nay / 7 ngày / tháng này), món bán chạy, đơn chờ xác nhận, đếm đơn theo trạng thái, tra cứu đơn theo mã, " +
                     "xác nhận / hủy đơn (cần bật quyền thao tác), xuất báo cáo Excel/PDF. Thử: “Doanh thu 7 ngày qua” hoặc “Đơn nào đang chờ xác nhận?”.");
    }

    private static string ActionText(JsonElement r, string successText)
    {
        if (r.TryGetProperty("ok", out var ok) && ok.GetBoolean()) return "✅ " + successText;
        return "❌ " + (r.TryGetProperty("error", out var e) ? e.GetString() : "Không thực hiện được.");
    }

    /// <summary>Đổi cụm thời gian tiếng Việt thành khoảng ngày.</summary>
    internal static (DateTime From, DateTime To, string Label) Period(string normalized, DateTime today)
    {
        if (normalized.Contains("hom nay")) return (today, today, "hôm nay");
        if (normalized.Contains("hom qua")) return (today.AddDays(-1), today.AddDays(-1), "hôm qua");
        if (normalized.Contains("thang nay")) return (new DateTime(today.Year, today.Month, 1), today, "tháng này");
        if (normalized.Contains("thang truoc"))
        {
            var first = new DateTime(today.Year, today.Month, 1).AddMonths(-1);
            return (first, first.AddMonths(1).AddDays(-1), "tháng trước");
        }
        var m = Regex.Match(normalized, @"(\d{1,3})\s*ngay");
        if (m.Success && int.TryParse(m.Groups[1].Value, out var n) && n is > 0 and <= 365)
            return (today.AddDays(-(n - 1)), today, $"{n} ngày qua");
        return (today.AddDays(-29), today, "30 ngày qua");
    }

    /// <summary>Bỏ dấu + chữ thường để so khớp từ khóa tiếng Việt.</summary>
    internal static string Normalize(string s)
    {
        var d = s.Replace('đ', 'd').Replace('Đ', 'D').Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var ch in d)
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark) sb.Append(ch);
        return sb.ToString().ToLowerInvariant();
    }

    private static string Truncate(string s, int n) => s.Length <= n ? s : s[..n] + "…";
}
