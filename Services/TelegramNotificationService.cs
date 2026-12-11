using System.Net;
using System.Text;
using System.Text.Json;
using DuanNet.Models;

namespace DuanNet.Services;

public interface ITelegramNotificationService
{
    Task<bool> SendOrderNotificationAsync(SalesOrder order, CancellationToken cancellationToken = default);
    Task<bool> SendReadyForDeliveryNotificationAsync(SalesOrder order, CancellationToken cancellationToken = default);
    Task<bool> SendPaymentConfirmedNotificationAsync(SalesOrder order, CancellationToken cancellationToken = default);
}

public sealed class TelegramNotificationService(
    IConfiguration configuration,
    IHttpClientFactory httpClientFactory,
    ILogger<TelegramNotificationService> logger) : ITelegramNotificationService
{
    public Task<bool> SendOrderNotificationAsync(SalesOrder order, CancellationToken cancellationToken = default)
    {
        var sb = new StringBuilder();
        sb.AppendLine("🔔 <b>ĐƠN HÀNG MỚI · MỘC MARKET</b>");
        sb.AppendLine($"Mã đơn: <code>{WebUtility.HtmlEncode(order.OrderCode)}</code>");
        sb.AppendLine($"Khách hàng: <b>{WebUtility.HtmlEncode(order.CustomerName)}</b> ({WebUtility.HtmlEncode(order.Phone)})");
        if (!string.IsNullOrWhiteSpace(order.DeliveryAddress))
            sb.AppendLine($"📍 Giao đến: {WebUtility.HtmlEncode(order.DeliveryAddress)}");
        if (order.TableNumber.HasValue)
            sb.AppendLine($"🪑 Số bàn: {order.TableNumber.Value}");

        AppendItemsAndTotal(sb, order);
        sb.AppendLine($"Thanh toán: {(order.PaymentMethod == "BankTransfer" ? "VietQR Chuyển khoản" : "Tiền mặt")}");

        return SendTelegramMessageAsync(sb.ToString(), $"đơn mới {order.OrderCode}", cancellationToken);
    }

    public Task<bool> SendReadyForDeliveryNotificationAsync(SalesOrder order, CancellationToken cancellationToken = default)
    {
        var sb = new StringBuilder();
        sb.AppendLine("🛵 <b>ĐƠN SẴN SÀNG GIAO · MỘC MARKET</b>");
        sb.AppendLine($"Mã đơn: <code>{WebUtility.HtmlEncode(order.OrderCode)}</code>");
        if (!string.IsNullOrWhiteSpace(order.TrackingNumber))
            sb.AppendLine($"Mã vận đơn: <code>{WebUtility.HtmlEncode(order.TrackingNumber)}</code>");
        sb.AppendLine($"Khách hàng: <b>{WebUtility.HtmlEncode(order.CustomerName)}</b> (<a href=\"tel:{WebUtility.HtmlEncode(order.Phone)}\">{WebUtility.HtmlEncode(order.Phone)}</a>)");

        if (!string.IsNullOrWhiteSpace(order.DeliveryAddress))
        {
            sb.AppendLine($"📍 Địa chỉ: {WebUtility.HtmlEncode(order.DeliveryAddress)}");
            var mapsUrl = $"https://www.google.com/maps/dir/?api=1&destination={Uri.EscapeDataString(order.DeliveryAddress)}&travelmode=driving";
            sb.AppendLine($"🗺️ <a href=\"{mapsUrl}\">Chỉ đường từ vị trí shipper → khách</a>");
        }

        if (!string.IsNullOrWhiteSpace(order.Note))
            sb.AppendLine($"📝 Ghi chú: {WebUtility.HtmlEncode(order.Note)}");

        AppendItemsAndTotal(sb, order);
        var codText = order.PaymentStatus == "Paid"
            ? "0 ₫ (Đã thanh toán)"
            : $"{order.Total:N0} ₫ (Thu hộ COD)";
        sb.AppendLine($"💵 <b>Cần thu: {codText}</b>");

        return SendTelegramMessageAsync(sb.ToString(), $"sẵn sàng giao {order.OrderCode}", cancellationToken);
    }

    public Task<bool> SendPaymentConfirmedNotificationAsync(SalesOrder order, CancellationToken cancellationToken = default)
    {
        var sb = new StringBuilder();
        sb.AppendLine("💰 <b>ĐÃ THANH TOÁN · MỘC MARKET</b>");
        sb.AppendLine($"Mã đơn: <code>{WebUtility.HtmlEncode(order.OrderCode)}</code>");
        sb.AppendLine($"Khách hàng: <b>{WebUtility.HtmlEncode(order.CustomerName)}</b> ({WebUtility.HtmlEncode(order.Phone)})");
        sb.AppendLine($"Số tiền: <b>{order.Total:N0} ₫</b>");
        sb.AppendLine($"Hình thức: {WebUtility.HtmlEncode(PaymentLabels.All.GetValueOrDefault(order.PaymentMethod, order.PaymentMethod))}");
        if (order.DeliveryStatus.HasValue)
            sb.AppendLine($"Giao hàng: {WebUtility.HtmlEncode(DeliveryStatusLabels.All.GetValueOrDefault(order.DeliveryStatus.Value, order.DeliveryStatus.Value.ToString()))}");

        return SendTelegramMessageAsync(sb.ToString(), $"đã thanh toán {order.OrderCode}", cancellationToken);
    }

    private static void AppendItemsAndTotal(StringBuilder sb, SalesOrder order)
    {
        sb.AppendLine("--------------------------");
        foreach (var item in order.Items)
        {
            sb.AppendLine($"☕ {item.Quantity}x {WebUtility.HtmlEncode(item.ProductName)} ({item.LineTotal:N0} ₫)");
        }
        sb.AppendLine("--------------------------");
        sb.AppendLine($"💰 <b>Tổng thanh toán: {order.Total:N0} ₫</b>");
    }

    private async Task<bool> SendTelegramMessageAsync(string htmlText, string logContext, CancellationToken cancellationToken)
    {
        var botToken = configuration["Telegram:BotToken"]?.Trim();
        var chatId = configuration["Telegram:ChatId"]?.Trim();

        if (string.IsNullOrWhiteSpace(botToken) || string.IsNullOrWhiteSpace(chatId))
        {
            logger.LogWarning("Telegram notification skipped ({Context}): BotToken or ChatId not configured.", logContext);
            return false;
        }

        try
        {
            var client = httpClientFactory.CreateClient("Telegram");
            client.Timeout = TimeSpan.FromSeconds(5);
            var url = $"https://api.telegram.org/bot{botToken}/sendMessage";
            var payload = new
            {
                chat_id = chatId,
                text = htmlText,
                parse_mode = "HTML",
                disable_web_page_preview = true
            };

            var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            var response = await client.PostAsync(url, content, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                logger.LogWarning("Telegram sendMessage returned status {StatusCode} for {Context}: {Body}", response.StatusCode, logContext, body);
                return false;
            }

            logger.LogInformation("Đã gửi thông báo Telegram ({Context}) thành công.", logContext);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Lỗi khi gửi thông báo Telegram ({Context}).", logContext);
            return false;
        }
    }
}
