namespace DuanNet.Services;

public sealed class DeliveryAreaService
{
    private static readonly HashSet<string> DeliverableCities = new(StringComparer.OrdinalIgnoreCase)
    {
        "Đồng Nai",
        "TP.HCM",
        "TP. Hồ Chí Minh",
        "Bình Dương"
    };

    // Danh sách rút gọn để demo; có thể bổ sung các tỉnh/thành khác tại đây.
    public static IReadOnlyList<string> DemoCityOptions { get; } = Array.AsReadOnly(
    [
        "TP.HCM",
        "Đồng Nai",
        "Bình Dương",
        "Hà Nội",
        "Đà Nẵng"
    ]);

    public const string SupportedAreasLabel = "Đồng Nai, TP.HCM và Bình Dương";

    public bool IsDeliverable(string city) =>
        !string.IsNullOrWhiteSpace(city) && DeliverableCities.Contains(city.Trim());

    public string GetUnavailableMessage(string city) =>
        $"Rất tiếc, quán chỉ giao trong khu vực {SupportedAreasLabel} để đảm bảo đồ ăn/nước không bị hỏng. Khu vực bạn chọn ({city}) hiện chưa hỗ trợ.";
}
