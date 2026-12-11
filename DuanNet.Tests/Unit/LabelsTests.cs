using DuanNet.Controllers;
using DuanNet.Models;

namespace DuanNet.Tests.Unit;

[TestFixture]
public class LabelsTests
{
    [Test, Description("Mọi giá trị DeliveryStatus đều có nhãn tiếng Việt")]
    public void EveryDeliveryStatus_HasLabel()
    {
        foreach (var status in Enum.GetValues<DeliveryStatus>())
            Assert.That(DeliveryStatusLabels.All.ContainsKey(status), Is.True, $"Thiếu nhãn cho {status}");
    }

    [Test, Description("Nhãn trạng thái giao hàng không được để trống")]
    public void DeliveryStatusLabels_AreNotBlank() =>
        Assert.That(DeliveryStatusLabels.All.Values, Has.All.Matches<string>(v => !string.IsNullOrWhiteSpace(v)));

    [Test, Description("Nhãn trạng thái đơn: Pending/Confirmed/Completed/Cancelled")]
    public void StatusLabels_CoverAllOrderStatuses()
    {
        Assert.Multiple(() =>
        {
            Assert.That(StatusLabels.All["Pending"], Is.EqualTo("Chờ xác nhận"));
            Assert.That(StatusLabels.All["Confirmed"], Is.EqualTo("Đã xác nhận"));
            Assert.That(StatusLabels.All["Completed"], Is.EqualTo("Hoàn tất"));
            Assert.That(StatusLabels.All["Cancelled"], Is.EqualTo("Đã hủy"));
        });
    }

    [Test, Description("Nhãn thanh toán và hình thức nhận món")]
    public void PaymentAndFulfillmentLabels_AreDefined()
    {
        Assert.Multiple(() =>
        {
            Assert.That(PaymentLabels.All["Cash"], Is.EqualTo("Tiền mặt"));
            Assert.That(PaymentLabels.All["BankTransfer"], Is.EqualTo("Chuyển khoản"));
            Assert.That(PaymentStatusLabels.All["Paid"], Is.EqualTo("Đã thanh toán"));
            Assert.That(PaymentStatusLabels.All["Unpaid"], Is.EqualTo("Chưa thanh toán"));
            Assert.That(FulfillmentLabels.All.Keys, Is.EquivalentTo(new[] { "Pickup", "DineIn", "Delivery" }));
        });
    }
}
