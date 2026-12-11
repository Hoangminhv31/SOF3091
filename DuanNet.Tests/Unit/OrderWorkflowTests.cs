using DuanNet.Models;
using DuanNet.Services;

namespace DuanNet.Tests.Unit;

/// <summary>Kiểm thử WORKFLOW đơn hàng: luồng ĐÚNG (positive) và luồng SAI (negative).</summary>
[TestFixture]
public class OrderWorkflowTests
{
    private static SalesOrder Order(string status, int? staffId = null, string payMethod = "Cash", string payStatus = "Unpaid") =>
        new() { Status = status, StaffUserId = staffId, PaymentMethod = payMethod, PaymentStatus = payStatus };

    // ================= POSITIVE =================
    [Test, Description("[Positive] Chờ xác nhận → Đã xác nhận (đơn QR, nhân viên xử lý)")]
    public void Positive_Pending_To_Confirmed()
        => Assert.That(OrderWorkflow.ValidateStatusChange(Order("Pending"), "Confirmed", isAdmin: false, null).Allowed, Is.True);

    [Test, Description("[Positive] Đã xác nhận → Hoàn tất (Admin, tiền mặt)")]
    public void Positive_Confirmed_To_Completed_Cash()
        => Assert.That(OrderWorkflow.ValidateStatusChange(Order("Confirmed", staffId: 1), "Completed", isAdmin: true, null).Allowed, Is.True);

    [Test, Description("[Positive] Chuyển khoản đã nhận tiền → được hoàn tất")]
    public void Positive_BankTransfer_Paid_CanComplete()
        => Assert.That(OrderWorkflow.ValidateStatusChange(Order("Confirmed", null, "BankTransfer", "Paid"), "Completed", false, null).Allowed, Is.True);

    [Test, Description("[Positive] Hủy đơn chờ xác nhận khi có lý do")]
    public void Positive_Pending_To_Cancelled_WithReason()
        => Assert.That(OrderWorkflow.ValidateStatusChange(Order("Pending"), "Cancelled", false, "Khách đổi ý").Allowed, Is.True);

    [Test, Description("[Positive] Luồng giao hàng đầy đủ: chờ lấy → đã lấy → đang giao → đã giao")]
    public void Positive_Delivery_FullHappyPath()
    {
        Assert.Multiple(() =>
        {
            Assert.That(OrderWorkflow.IsAllowedDeliveryTransition(null, DeliveryStatus.AwaitingPickup), Is.True);
            Assert.That(OrderWorkflow.IsAllowedDeliveryTransition(DeliveryStatus.AwaitingPickup, DeliveryStatus.PickedUp), Is.True);
            Assert.That(OrderWorkflow.IsAllowedDeliveryTransition(DeliveryStatus.PickedUp, DeliveryStatus.InTransit), Is.True);
            Assert.That(OrderWorkflow.IsAllowedDeliveryTransition(DeliveryStatus.InTransit, DeliveryStatus.Delivered), Is.True);
        });
    }

    [Test, Description("[Positive] Phiếu chờ xác nhận chưa thanh toán thì sửa được")]
    public void Positive_PendingOrder_IsEditable()
        => Assert.That(OrderWorkflow.ValidateEditable(Order("Pending"), isAdmin: false).Allowed, Is.True);

    [Test, Description("[Positive] Giao thất bại có thể thử giao lại (DeliveryFailed → InTransit)")]
    public void Positive_Delivery_FailedCanRetry()
        => Assert.That(OrderWorkflow.IsAllowedDeliveryTransition(DeliveryStatus.DeliveryFailed, DeliveryStatus.InTransit), Is.True);

    // ================= NEGATIVE =================
    [Test, Description("[Negative] Không được nhảy cóc Chờ xác nhận → Hoàn tất")]
    public void Negative_Pending_To_Completed_Rejected()
        => Assert.That(OrderWorkflow.ValidateStatusChange(Order("Pending"), "Completed", true, null).Allowed, Is.False);

    [Test, Description("[Negative] Hủy đơn mà không nhập lý do bị từ chối")]
    public void Negative_Cancel_WithoutReason_Rejected()
    {
        var r = OrderWorkflow.ValidateStatusChange(Order("Pending"), "Cancelled", true, "   ");
        Assert.Multiple(() =>
        {
            Assert.That(r.Allowed, Is.False);
            Assert.That(r.Error, Does.Contain("lý do"));
        });
    }

    [Test, Description("[Negative] Đơn đã hoàn tất là trạng thái cuối, không hủy được")]
    public void Negative_Completed_IsFinal()
        => Assert.That(OrderWorkflow.ValidateStatusChange(Order("Completed"), "Cancelled", true, "x").Allowed, Is.False);

    [Test, Description("[Negative] Đơn đã hủy không thể xác nhận lại")]
    public void Negative_Cancelled_CannotBeConfirmed()
        => Assert.That(OrderWorkflow.ValidateStatusChange(Order("Cancelled"), "Confirmed", true, null).Allowed, Is.False);

    [Test, Description("[Negative] Chuyển khoản chưa nhận tiền thì không được hoàn tất")]
    public void Negative_BankTransfer_Unpaid_CannotComplete()
    {
        var r = OrderWorkflow.ValidateStatusChange(Order("Confirmed", null, "BankTransfer", "Unpaid"), "Completed", true, null);
        Assert.Multiple(() =>
        {
            Assert.That(r.Allowed, Is.False);
            Assert.That(r.Error, Does.Contain("chuyển khoản"));
        });
    }

    [Test, Description("[Negative] Nhân viên không được xử lý phiếu bán tại quầy của người khác")]
    public void Negative_Staff_CannotTouchCounterOrder()
        => Assert.That(OrderWorkflow.ValidateStatusChange(Order("Pending", staffId: 7), "Confirmed", isAdmin: false, null).Allowed, Is.False);

    [Test, Description("[Negative] Đơn đang giao (đã lấy hàng) không được hủy")]
    public void Negative_Cancel_WhileShipping_Rejected()
    {
        var o = Order("Confirmed");
        o.TrackingNumber = "GHN123";
        o.DeliveryStatus = DeliveryStatus.InTransit;
        Assert.That(OrderWorkflow.ValidateStatusChange(o, "Cancelled", true, "x").Allowed, Is.False);
    }

    [Test, Description("[Negative] Trạng thái không tồn tại bị từ chối")]
    public void Negative_UnknownStatus_Rejected()
        => Assert.That(OrderWorkflow.ValidateStatusChange(Order("Pending"), "Shipped", true, null).Allowed, Is.False);

    [Test, Description("[Negative] Phiếu đã thanh toán không được sửa")]
    public void Negative_PaidOrder_NotEditable()
        => Assert.That(OrderWorkflow.ValidateEditable(Order("Pending", payStatus: "Paid"), true).Allowed, Is.False);

    [Test, Description("[Negative] Phiếu đã có vận đơn không được sửa")]
    public void Negative_OrderWithTracking_NotEditable()
    {
        var o = Order("Pending");
        o.TrackingNumber = "GHN1";
        Assert.That(OrderWorkflow.ValidateEditable(o, true).Allowed, Is.False);
    }

    [Test, Description("[Negative] Đơn đã xác nhận: nhân viên không sửa được, Admin thì được")]
    public void Negative_ConfirmedOrder_EditableOnlyByAdmin()
        => Assert.Multiple(() =>
        {
            Assert.That(OrderWorkflow.ValidateEditable(Order("Confirmed"), false).Allowed, Is.False);
            Assert.That(OrderWorkflow.ValidateEditable(Order("Confirmed"), true).Allowed, Is.True);
        });

    [Test, Description("[Negative] Giao hàng: đã giao xong thì không quay lại; chưa lấy hàng không thể 'đang giao'")]
    public void Negative_Delivery_InvalidJumps()
        => Assert.Multiple(() =>
        {
            Assert.That(OrderWorkflow.IsAllowedDeliveryTransition(DeliveryStatus.Delivered, DeliveryStatus.InTransit), Is.False);
            Assert.That(OrderWorkflow.IsAllowedDeliveryTransition(DeliveryStatus.AwaitingPickup, DeliveryStatus.InTransit), Is.False);
            Assert.That(OrderWorkflow.IsAllowedDeliveryTransition(DeliveryStatus.Returned, DeliveryStatus.PickedUp), Is.False);
        });
}
