using OpenQA.Selenium;

namespace DuanNet.Tests.UI;

/// <summary>
/// WORKFLOW NGHỊCH (Negative) của khách: đi đúng luồng chọn món → giỏ hàng → nhập thông tin
/// nhưng cố tình làm SAI, hệ thống phải từ chối. Mỗi bước ghi mong đợi / thực tế / ảnh vào báo cáo.
/// Cả 3 test đều KHÔNG tạo đơn thật trong database.
/// </summary>
[TestFixture]
public class CustomerWorkflowNegativeTests : UiTestBase
{
    private string _productName = "";

    // ======================= UC10: bỏ trống tên + SĐT =======================
    [Test, Description("UC10 [Workflow][Negative] Chọn món → giỏ hàng → BỎ TRỐNG tên và SĐT → bấm Gửi: không đặt được")]
    public void UC10_Workflow_Negative_MissingCustomerInfo()
    {
        ChonMonDauTien();
        VaoGioHang();

        Step("3. Bỏ trống tên và số điện thoại rồi bấm Gửi đơn hàng",
             "Trình duyệt chặn gửi (ô bắt buộc báo thiếu), vẫn ở trang /Cart, không chuyển sang trang \"Đặt hàng thành công\".",
             () =>
             {
                 Find("#CustomerName").Clear();
                 Find("#Phone").Clear();
                 Click("#checkout-button");
                 Thread.Sleep(1000); // chờ xem trang có (sai) chuyển hướng không

                 var url = Driver.Url;
                 var formValid = (bool)Js("return document.getElementById('cart-order-form').checkValidity();");
                 var message = (string)Js("return document.getElementById('CustomerName').validationMessage;");
                 Assert.Multiple(() =>
                 {
                     Assert.That(url, Does.Not.Contain("OrderComplete").IgnoreCase, "Form vẫn được gửi đi dù bỏ trống thông tin");
                     Assert.That(formValid, Is.False, "Form báo hợp lệ dù thiếu tên và số điện thoại");
                     Assert.That(message, Is.Not.Empty, "Ô tên không có thông báo bắt buộc");
                 });
                 return $"Trình duyệt chặn gửi đơn, ô Tên báo \"{message}\"; vẫn ở {new Uri(url).AbsolutePath}.";
             });

        GioHangConNguyen("4. Xác minh chưa có đơn nào được đặt");
    }

    // ======================= UC11: SĐT sai định dạng =======================
    [Test, Description("UC11 [Workflow][Negative] Chọn món → giỏ hàng → nhập SĐT SAI ĐỊNH DẠNG → gửi: hệ thống từ chối")]
    public void UC11_Workflow_Negative_InvalidPhone()
    {
        ChonMonDauTien();
        VaoGioHang();

        Step("3. Nhập tên hợp lệ nhưng số điện thoại sai định dạng",
             "Các ô giữ đúng giá trị đã nhập (tên hợp lệ, SĐT \"abcxyz\").",
             () =>
             {
                 Type("#CustomerName", "Khách Test Nghịch");
                 Type("#Phone", "abcxyz");
                 SetSelectValue("FulfillmentType", "Pickup");
                 SetSelectValue("PaymentMethod", "Cash");
                 var phone = Find("#Phone").GetAttribute("value");
                 Assert.That(phone, Is.EqualTo("abcxyz"), "Ô SĐT không giữ giá trị đã nhập");
                 return $"Tên = \"Khách Test Nghịch\", SĐT = \"{phone}\" (không phải số điện thoại).";
             });

        Step("4. Bấm Gửi đơn hàng",
             "Server từ chối: quay lại /Cart và hiện thông báo \"Vui lòng nhập đúng tên, số điện thoại…\"; không sang trang \"Đặt hàng thành công\".",
             () =>
             {
                 Click("#checkout-button");
                 WaitUntil(() => Driver.FindElements(By.CssSelector(".notice-error"))
                                       .Any(e => e.Displayed && e.Text.Contains("Vui lòng nhập đúng")),
                           "Không thấy thông báo từ chối số điện thoại sai (đơn có thể đã bị tạo!)");
                 Assert.That(Driver.Url, Does.Not.Contain("OrderComplete").IgnoreCase, "Đơn bị chấp nhận dù SĐT sai");
                 var text = Driver.FindElements(By.CssSelector(".notice-error")).First(e => e.Displayed).Text.Trim();
                 return $"Bị từ chối, ở lại {new Uri(Driver.Url).AbsolutePath}, thông báo: \"{text}\"";
             });

        GioHangConNguyen("5. Xác minh giỏ hàng còn nguyên để khách sửa lại");
    }

    // ======================= UC12: giao hàng ngoài vùng =======================
    [Test, Description("UC12 [Workflow][Negative] Chọn món → giỏ hàng → chọn GIAO HÀNG đến Hà Nội (ngoài vùng) → không đặt được")]
    public void UC12_Workflow_Negative_DeliveryOutsideArea()
    {
        ChonMonDauTien();
        VaoGioHang();

        Step("3. Chọn giao hàng tận nơi đến Hà Nội",
             "Hiện ô địa chỉ và cảnh báo \"quán chỉ giao trong khu vực …\".",
             () =>
             {
                 SetSelectValue("FulfillmentType", "Delivery");
                 WaitUntil(() => Find("#delivery-address-group").Displayed, "Ô địa chỉ giao hàng không hiện");
                 SetSelectValue("City", "Hà Nội");
                 WaitUntil(() => Find("#city-unavailable-warning").Displayed, "Không hiện cảnh báo vùng không giao");
                 var warning = Find("#city-unavailable-warning").Text.Trim();
                 return $"Hiện cảnh báo: \"{warning}\"";
             });

        Step("4. Điền đủ thông tin rồi bấm Gửi đơn hàng",
             "Bị chặn: vẫn ở /Cart, ô Tỉnh/Thành báo \"Khu vực này hiện chưa hỗ trợ giao hàng\", không tạo đơn.",
             () =>
             {
                 Type("#CustomerName", "Khách Test Nghịch");
                 Type("#Phone", "0900000098");
                 Type("#DeliveryAddress", "12 Nguyễn Huệ, Quận 1");
                 Click("#checkout-button");
                 Thread.Sleep(1000);

                 var url = Driver.Url;
                 var message = (string)Js("return document.getElementById('City').validationMessage;");
                 Assert.Multiple(() =>
                 {
                     Assert.That(url, Does.Not.Contain("OrderComplete").IgnoreCase, "Đơn giao ngoài vùng vẫn được gửi đi");
                     Assert.That(message, Is.Not.Empty, "Ô tỉnh/thành không báo lỗi khu vực chưa hỗ trợ");
                 });
                 return $"Bị chặn, vẫn ở {new Uri(url).AbsolutePath}; ô Tỉnh/Thành báo \"{message}\".";
             });

        Step("5. Đổi sang TP.HCM (trong vùng giao)",
             "Cảnh báo biến mất, khách có thể tiếp tục đặt hàng.",
             () =>
             {
                 SetSelectValue("City", "TP.HCM");
                 WaitUntil(() => !Find("#city-unavailable-warning").Displayed, "Cảnh báo không biến mất khi chọn TP.HCM");
                 return "Chọn TP.HCM: cảnh báo đã ẩn.";
             });
    }

    // ======================= dùng chung =======================
    private object Js(string script, params object[] args) => ((IJavaScriptExecutor)Driver).ExecuteScript(script, args);

    private void ChonMonDauTien() =>
        Step("1. Chọn món trong thực đơn",
             "Mở /menu, bấm \"+ Thêm\" ở món đầu tiên: hiện thông báo \"Đã thêm … vào giỏ hàng\" và huy hiệu giỏ hàng = 1.",
             () =>
             {
                 Open("/menu");
                 DismissPaymentDialogIfOpen();
                 var add = Find("[data-add-product]:not([disabled])");
                 _productName = add.GetAttribute("data-name") ?? "";
                 ClickAfterScroll(add);
                 WaitUntil(() => Find("#cart-toast").Displayed && (Find("#cart-toast").Text ?? "").Contains("Đã thêm"),
                           "Không hiện thông báo \"Đã thêm … vào giỏ hàng\"");
                 var badges = Driver.FindElements(By.CssSelector("[data-cart-count]"))
                                    .Select(e => (e.GetAttribute("textContent") ?? "").Trim()).ToList();
                 Assert.That(badges, Does.Contain("1"), "Huy hiệu giỏ hàng không bằng 1");
                 return $"Đã thêm \"{_productName}\" vào giỏ; huy hiệu giỏ hàng = 1.";
             });

    private void VaoGioHang() =>
        Step("2. Vào giỏ hàng",
             "Mở /Cart: có đúng 1 món vừa chọn, tạm tính lớn hơn 0 ₫ và nút \"Gửi đơn hàng\" bấm được.",
             () =>
             {
                 Open("/Cart");
                 WaitUntil(() => Driver.FindElements(By.CssSelector("#cart-items li")).Count == 1,
                           "Giỏ hàng không có đúng 1 món");
                 var total = Find("#cart-total").Text.Trim();
                 var enabled = Find("#checkout-button").Enabled;
                 Assert.Multiple(() =>
                 {
                     Assert.That(total, Does.Not.StartWith("0"), "Tạm tính bằng 0 ₫");
                     Assert.That(enabled, Is.True, "Nút Gửi đơn hàng đang bị khóa");
                 });
                 return $"Giỏ có 1 món \"{_productName}\", tạm tính {total}, nút Gửi đơn hàng đang bật.";
             });

    private void GioHangConNguyen(string stepName) =>
        Step(stepName,
             "Giỏ hàng vẫn còn đúng 1 món (không bị xóa như khi đặt thành công) và chưa sang trang xác nhận.",
             () =>
             {
                 var left = (long)Js("return window.MocCart ? window.MocCart.read().length : -1;");
                 Assert.Multiple(() =>
                 {
                     Assert.That(left, Is.EqualTo(1), "Giỏ hàng không còn 1 món (đơn có thể đã được đặt)");
                     Assert.That(Driver.Url, Does.Not.Contain("OrderComplete").IgnoreCase);
                 });
                 return $"Giỏ hàng còn {left} món, đang ở {new Uri(Driver.Url).AbsolutePath}; không có đơn nào được tạo.";
             });
}
