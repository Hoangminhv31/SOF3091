namespace DuanNet.Models;

public enum DeliveryStatus
{
    AwaitingPickup,
    PickedUp,
    InTransit,
    Delivered,
    DeliveryFailed,
    Returned,
    Cancelled
}

public static class DeliveryStatusLabels
{
    public static readonly IReadOnlyDictionary<DeliveryStatus, string> All = new Dictionary<DeliveryStatus, string>
    {
        [DeliveryStatus.AwaitingPickup] = "Chờ lấy hàng",
        [DeliveryStatus.PickedUp] = "Đã lấy hàng",
        [DeliveryStatus.InTransit] = "Đang vận chuyển",
        [DeliveryStatus.Delivered] = "Đã giao",
        [DeliveryStatus.DeliveryFailed] = "Giao hàng thất bại",
        [DeliveryStatus.Returned] = "Đã hoàn hàng",
        [DeliveryStatus.Cancelled] = "Đã hủy vận đơn"
    };
}
