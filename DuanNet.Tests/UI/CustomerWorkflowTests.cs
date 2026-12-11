using OpenQA.Selenium;

namespace DuanNet.Tests.UI;

/// <summary>
/// WORKFLOW của khách: chọn món → vào giỏ hàng → nhập thông tin → gửi đơn → xác minh đơn hàng.
/// Mỗi bước ghi "kết quả mong đợi", "kết quả thực tế" và ảnh màn hình vào báo cáo HTML + PDF.
/// Lưu ý: test này TẠO MỘT ĐƠN THẬT (trạng thái Chờ xác nhận) tên "Khách Test Tự Động" trong database.
/// Cần: web đang chạy và database có ít nhất 1 món còn bán (Database/01_CreateStore.sql có thực đơn mẫu).
/// </summary>
[TestFixture]
public class CustomerWorkflowTests : UiTestBase
{
    private const string CustomerName = "Khách Test Tự Động";
    private const string CustomerPhone = "0900000099";

    [Test, Description("UC09 [Workflow] Khách chọn món → vào giỏ hàng → nhập thông tin → gửi đơn → xác minh đơn hàng")]
    public void UC09_Customer_OrderWorkflow_EndToEnd()
    {
        var productName = "";
        var orderCode = "";

        // ---------- 1. CHỌN MÓN ----------
        Step("1. Chọn món trong thực đơn",
             "Mở /menu, bấm \"+ Thêm\" ở món đầu tiên: hiện thông báo \"Đã thêm … vào giỏ hàng\" và huy hiệu giỏ hàng = 1.",
             () =>
             {
                 Open("/menu");
                 DismissPaymentDialogIfOpen();
                 var add = Find("[data-add-product]:not([disabled])");
                 productName = add.GetAttribute("data-name") ?? "";
                 ClickAfterScroll(add);

                 WaitUntil(() => Find("#cart-toast").Displayed && (Find("#cart-toast").Text ?? "").Contains("Đã thêm"),
                           "Không hiện thông báo \"Đã thêm … vào giỏ hàng\"");
                 var badges = Driver.FindElements(By.CssSelector("[data-cart-count]"))
                                    .Select(e => (e.GetAttribute("textContent") ?? "").Trim()).ToList();
                 Assert.That(badges, Does.Contain("1"), "Huy hiệu giỏ hàng không bằng 1");
                 return $"Đã thêm \"{productName}\" vào giỏ; huy hiệu giỏ hàng = 1.";
             });

        // ---------- 2. VÀO GIỎ HÀNG ----------
        Step("2. Vào giỏ hàng",
             "Mở /Cart: có đúng 1 món vừa chọn, số món = 1, tạm tính lớn hơn 0 ₫ và nút \"Gửi đơn hàng\" bấm được.",
             () =>
             {
                 Open("/Cart");
                 WaitUntil(() => Driver.FindElements(By.CssSelector("#cart-items li")).Count == 1,
                           "Giỏ hàng không có đúng 1 món");
                 var count = Find("#cart-page-count").Text.Trim();
                 var total = Find("#cart-total").Text.Trim();
                 var list = Find("#cart-items").GetAttribute("textContent") ?? "";
                 var enabled = Find("#checkout-button").Enabled;
                 Assert.Multiple(() =>
                 {
                     Assert.That(count, Is.EqualTo("1"), "Số món trong giỏ không bằng 1");
                     Assert.That(list, Does.Contain(productName).IgnoreCase, "Giỏ hàng không chứa món vừa chọn");
                     Assert.That(total, Does.Not.StartWith("0"), "Tạm tính bằng 0 ₫");
                     Assert.That(enabled, Is.True, "Nút Gửi đơn hàng đang bị khóa");
                 });
                 return $"Giỏ có 1 món \"{productName}\", tạm tính {total}, nút Gửi đơn hàng đang bật.";
             });

        // ---------- 3. NHẬP THÔNG TIN ----------
        Step("3. Nhập thông tin nhận món",
             $"Điền tên \"{CustomerName}\", SĐT {CustomerPhone}, chọn \"Đến lấy mang đi\" + \"Tiền mặt\": các ô giữ đúng giá trị đã nhập.",
             () =>
             {
                 Type("#CustomerName", CustomerName);
                 Type("#Phone", CustomerPhone);
                 SetSelectValue("FulfillmentType", "Pickup");
                 SetSelectValue("PaymentMethod", "Cash");
                 Type("#Note", "Đơn tạo tự động bởi UI test");

                 var name = Find("#CustomerName").GetAttribute("value");
                 var phone = Find("#Phone").GetAttribute("value");
                 var fulfillment = Find("#FulfillmentType").GetAttribute("value");
                 var payment = Find("#PaymentMethod").GetAttribute("value");
                 Assert.Multiple(() =>
                 {
                     Assert.That(name, Is.EqualTo(CustomerName), "Ô tên không đúng");
                     Assert.That(phone, Is.EqualTo(CustomerPhone), "Ô số điện thoại không đúng");
                     Assert.That(fulfillment, Is.EqualTo("Pickup"), "Cách nhận món không đúng");
                     Assert.That(payment, Is.EqualTo("Cash"), "Phương thức thanh toán không đúng");
                 });
                 return $"Tên = \"{name}\", SĐT = {phone}, nhận món = Đến lấy mang đi, thanh toán = Tiền mặt.";
             });

        // ---------- 4. GỬI ĐƠN → TRANG XÁC NHẬN ----------
        Step("4. Gửi đơn hàng",
             "Bấm \"Gửi đơn hàng\": chuyển sang trang \"Đặt hàng thành công\" có mã đơn bắt đầu bằng DN, đúng tên, SĐT, món đã chọn; giỏ hàng được làm trống.",
             () =>
             {
                 Click("#checkout-button");
                 WaitUntil(() => Driver.Url.Contains("OrderComplete", StringComparison.OrdinalIgnoreCase)
                              || Driver.FindElements(By.CssSelector(".notice-error")).Any(e => e.Displayed),
                           "Trang không phản hồi sau khi gửi đơn");
                 if (!Driver.Url.Contains("OrderComplete", StringComparison.OrdinalIgnoreCase))
                     Assert.Fail("Đơn bị từ chối: " + Driver.FindElements(By.CssSelector(".notice-error")).First(e => e.Displayed).Text);

                 orderCode = Find(".order-code-box strong").Text.Trim();
                 var page = Find(".confirmation-card").GetAttribute("textContent") ?? "";
                 WaitUntil(() => (long)((IJavaScriptExecutor)Driver).ExecuteScript(
                                     "return window.MocCart ? window.MocCart.read().length : -1;") == 0,
                           "Giỏ hàng chưa được làm trống sau khi đặt");
                 Assert.Multiple(() =>
                 {
                     Assert.That(page, Does.Contain("ĐẶT HÀNG THÀNH CÔNG"), "Thiếu tiêu đề \"Đặt hàng thành công\"");
                     Assert.That(orderCode, Does.StartWith("DN"), "Mã đơn không bắt đầu bằng DN");
                     Assert.That(page, Does.Contain(CustomerName), "Trang xác nhận không hiện đúng tên khách");
                     Assert.That(page, Does.Contain(CustomerPhone), "Trang xác nhận không hiện đúng số điện thoại");
                     Assert.That(page, Does.Contain(productName).IgnoreCase, "Trang xác nhận không hiện món đã chọn");
                 });
                 return $"Đặt hàng thành công, mã đơn {orderCode}; có tên, SĐT, món \"{productName}\"; giỏ hàng đã trống.";
             });

        // ---------- 5. XÁC MINH ĐƠN HÀNG ----------
        Step("5. Xác minh đơn hàng bằng tra cứu",
             "Vào /track-order, nhập mã đơn + SĐT: tìm thấy đúng đơn vừa đặt, đúng tên khách và trạng thái \"Chờ xác nhận\".",
             () =>
             {
                 Open("/track-order");
                 Type("#OrderCode", orderCode);
                 Type("#Phone", CustomerPhone);
                 Click("button.button-primary[type=submit]");
                 WaitUntil(() => Driver.FindElements(By.CssSelector(".lookup-result")).Count > 0,
                           "Tra cứu không thấy đơn vừa đặt (mã đơn hoặc SĐT không khớp)");
                 var result = Find(".lookup-result").GetAttribute("textContent") ?? "";
                 var status = Find("[data-order-status-display]").GetAttribute("textContent")?.Trim() ?? "";
                 Assert.Multiple(() =>
                 {
                     Assert.That(result, Does.Contain(orderCode), "Kết quả tra cứu không có mã đơn vừa đặt");
                     Assert.That(result, Does.Contain(CustomerName), "Kết quả tra cứu không đúng tên khách");
                     Assert.That(status, Is.EqualTo("Chờ xác nhận"), "Trạng thái đơn không phải \"Chờ xác nhận\"");
                 });
                 return $"Tìm thấy đơn {orderCode} của \"{CustomerName}\", trạng thái \"{status}\".";
             });
    }
}
