using DuanNet.Models;
using DuanNet.Controllers;

namespace DuanNet.Services;

/// <summary>Kết quả kiểm tra một lần chuyển trạng thái đơn hàng.</summary>
public readonly record struct WorkflowResult(bool Allowed, string? Error)
{
    public static WorkflowResult Ok { get; } = new(true, null);
    public static WorkflowResult Fail(string error) => new(false, error);
}

/// <summary>
/// Luật chuyển trạng thái đơn hàng (luồng ĐÚNG / luồng SAI) gom về một chỗ để cả Controller,
/// Trợ lý AI và Unit test cùng dùng. Không phụ thuộc DB hay HTTP nên test rất nhanh.
/// </summary>
public static class OrderWorkflow
{
    /// <summary>Pending → Confirmed|Cancelled; Confirmed → Completed|Cancelled (Admin hoặc đơn QR).</summary>
    public static bool IsAllowedStatusTransition(string current, string next, bool isAdmin, bool isQrOrder)
    {
        if (current == "Pending") return next is "Confirmed" or "Cancelled";
        if (current == "Confirmed" && (isAdmin || isQrOrder)) return next is "Completed" or "Cancelled";
        return false;
    }

    public static bool IsAllowedDeliveryTransition(DeliveryStatus? current, DeliveryStatus next) => current switch
    {
        null => next is DeliveryStatus.AwaitingPickup or DeliveryStatus.PickedUp,
        DeliveryStatus.AwaitingPickup => next is DeliveryStatus.PickedUp or DeliveryStatus.DeliveryFailed or DeliveryStatus.Returned or DeliveryStatus.Cancelled,
        DeliveryStatus.PickedUp => next is DeliveryStatus.InTransit or DeliveryStatus.DeliveryFailed or DeliveryStatus.Returned,
        DeliveryStatus.InTransit => next is DeliveryStatus.Delivered or DeliveryStatus.DeliveryFailed or DeliveryStatus.Returned,
        DeliveryStatus.DeliveryFailed => next is DeliveryStatus.InTransit or DeliveryStatus.Returned,
        _ => false
    };

    /// <summary>Kiểm tra đầy đủ các điều kiện nghiệp vụ trước khi đổi trạng thái đơn.</summary>
    public static WorkflowResult ValidateStatusChange(SalesOrder order, string next, bool isAdmin, string? cancellationReason)
    {
        if (!StatusLabels.All.ContainsKey(next)) return WorkflowResult.Fail("Trạng thái không hợp lệ.");
        if (next == "Cancelled" && string.IsNullOrWhiteSpace(cancellationReason))
            return WorkflowResult.Fail("Vui lòng nhập lý do hủy hóa đơn.");

        var isQrOrder = order.StaffUserId is null;
        if (!isAdmin && !isQrOrder)
            return WorkflowResult.Fail("Nhân viên chỉ được xử lý đơn khách đặt qua QR.");
        if (!IsAllowedStatusTransition(order.Status, next, isAdmin, isQrOrder))
            return WorkflowResult.Fail("Không thể chuyển hóa đơn sang trạng thái này.");
        if (next == "Completed" && order.PaymentMethod == "BankTransfer" && order.PaymentStatus != "Paid")
            return WorkflowResult.Fail("Hãy xác nhận đã nhận tiền chuyển khoản trước khi hoàn tất đơn.");
        if (next == "Cancelled" && !string.IsNullOrWhiteSpace(order.TrackingNumber)
            && order.DeliveryStatus is > DeliveryStatus.AwaitingPickup)
            return WorkflowResult.Fail("Đơn đang được giao, không thể hủy.");
        return WorkflowResult.Ok;
    }

    /// <summary>Phiếu chỉ sửa được khi chưa thanh toán, chưa có vận đơn và còn ở trạng thái cho phép.</summary>
    public static WorkflowResult ValidateEditable(SalesOrder order, bool isAdmin)
    {
        if (order.PaymentStatus == "Paid" || !string.IsNullOrWhiteSpace(order.TrackingNumber))
            return WorkflowResult.Fail("Không thể sửa phiếu đã thanh toán hoặc đã tạo vận đơn.");
        if (order.Status != "Pending" && !(isAdmin && order.Status == "Confirmed"))
            return WorkflowResult.Fail("Phiếu này đã khóa chỉnh sửa.");
        return WorkflowResult.Ok;
    }
}
