namespace DuanNet.Models;

public static class PaymentLabels
{
    public static readonly IReadOnlyDictionary<string, string> All = new Dictionary<string, string>
    {
        ["Cash"] = "Tiền mặt",
        ["BankTransfer"] = "Chuyển khoản"
    };
}

public static class PaymentStatusLabels
{
    public static readonly IReadOnlyDictionary<string, string> All = new Dictionary<string, string>
    {
        ["Unpaid"] = "Chưa thanh toán",
        ["Paid"] = "Đã thanh toán"
    };
}

public static class FulfillmentLabels
{
    public static readonly IReadOnlyDictionary<string, string> All = new Dictionary<string, string>
    {
        ["Pickup"] = "Đến lấy mang đi",
        ["DineIn"] = "Uống tại quán",
        ["Delivery"] = "Giao hàng tận nơi"
    };
}
