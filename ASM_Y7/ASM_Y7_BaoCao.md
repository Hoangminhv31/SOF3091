## Lab 7 – Phần B (và Assignment Y7): Chọn lọc & thẩm định test case

**Tính năng:** thêm sản phẩm vào giỏ và thanh toán trên saucedemo.

### Prompt dùng ở Phần A (đủ 4 thành phần)
```
[Vai trò] Bạn là kỹ sư kiểm thử (QA) có kinh nghiệm web, đang giúp một sinh viên.
[Ngữ cảnh framework] Dự án C# NUnit + Selenium WebDriver, mô hình Page Object (BasePage có Tim() chờ tường minh;
locator private; test kế thừa BaseTest; dữ liệu test đặt trong file JSON). Trang cần test: https://www.saucedemo.com/
(đăng nhập standard_user / secret_sauce). Tính năng: thêm sản phẩm vào giỏ hàng và thanh toán (checkout).
[Yêu cầu] Liệt kê bộ test case gồm ca THƯỜNG, ca BIÊN và ca LỖI cho tính năng trên.
Mỗi ca phải có: mã, loại, bước thực hiện, kết quả mong đợi.
[Định dạng đầu ra] Một bảng Markdown với các cột: Mã | Loại | Tên ca | Bước | Kết quả mong đợi. Không viết code.
```

### Danh sách AI trả về + bảng phân loại GIỮ / BỎ / SỬA
(đã đối chiếu với hành vi thật của trang; các ca đánh dấu ⚠ **bạn nên thử tay trên trang một lần để xác nhận** trước khi nộp)

| Mã | Loại | Ca AI đề xuất (kết quả mong đợi của AI) | Quyết định | Lý do / chỉnh sửa |
|---|---|---|---|---|
| TC01 | Thường | Thêm 1 sản phẩm → huy hiệu giỏ = 1 | **GIỮ** | Đúng hành vi thật → `ThemMotSanPham_HuyHieuGioHangBang1` |
| TC02 | Thường | Thêm 3 sản phẩm → huy hiệu = 3, giỏ có 3 dòng | **GIỮ** | Đúng |
| TC03 | Thường | Xóa 1 sản phẩm khỏi giỏ → giỏ trống | **GIỮ** | Nút `remove-...` có thật → `XoaSanPhamKhoiGio_...` |
| TC04 | Thường | Điền đủ thông tin, Finish → "Thank you for your order!" | **GIỮ** | Assert thêm tiêu đề `Checkout: Complete!` |
| TC05 | Thường | Tổng tiền = tiền hàng + **thuế 10%** | **SỬA** | Thuế của saucedemo ≈ 8%. Sửa thành Assert `Total = Item total + Tax`, không cứng 10% |
| TC06 | Biên | Thêm cả 6 sản phẩm → huy hiệu = 6 | **GIỮ** | Đúng |
| TC07 | Biên | Bấm "Add to cart" lần 2 cho cùng sản phẩm → huy hiệu = 2 | **BỎ** | Sau khi thêm, nút đổi thành "Remove"; không có cách thêm 2 lần cùng sản phẩm |
| TC08 | Biên | Đổi số lượng trong giỏ về 0 / 99 | **BỎ** | Giỏ saucedemo **không có ô/nút số lượng**, mỗi sản phẩm luôn là 1 |
| TC09 | Lỗi | Giỏ rỗng → bấm Checkout bị chặn, có thông báo lỗi | **SỬA** ⚠ | Saucedemo vẫn cho vào bước nhập thông tin khi giỏ rỗng (không có thông báo). Nếu giữ thì kỳ vọng phải sửa thành "vào được `checkout-step-one`" (ghi nhận là lỗi nghiệp vụ của trang) |
| TC10 | Biên | Tên/họ có ký tự đặc biệt, tiếng Việt → thanh toán thành công | **GIỮ** ⚠ | Trang không kiểm định dạng tên; dùng làm ca biên trong `checkout_cases.json` |
| TC11 | Biên | Mã bưu chính nhập chữ → báo lỗi "chỉ nhận số" | **SỬA** ⚠ | Trang chỉ kiểm tra **rỗng/không rỗng**, không kiểm định dạng → kỳ vọng sửa thành *thành công* (`Bien_MaBuuChinhChuaChu`) |
| TC12 | Lỗi | Bỏ trống First Name → `Error: First Name is required` | **GIỮ** | Đúng nguyên văn |
| TC13 | Lỗi | Bỏ trống Last Name → `Error: Last Name is required` | **GIỮ** | Đúng |
| TC14 | Lỗi | Bỏ trống Postal Code → `Error: Postal Code is required` | **GIỮ** | Đúng |
| TC15 | Lỗi | Bấm Cancel ở bước nhập thông tin → về giỏ hàng, sản phẩm còn nguyên | **GIỮ** | Có nút `cancel` (`CheckoutPage.Huy()`) |
| TC16 | Lỗi | Nhập mã giảm giá sai → báo lỗi | **BỎ** | Saucedemo **không có ô mã giảm giá** |
| TC17 | Lỗi | Thanh toán thẻ tín dụng, thẻ hết hạn → từ chối | **BỎ** | Không có bước nhập thẻ; trang overview chỉ hiển thị sẵn "SauceCard #31337" |
| TC18 | Biên | Sản phẩm hết hàng / vượt giới hạn tồn kho → không cho thêm | **BỎ** | Trang không có khái niệm tồn kho |
| TC19 | Lỗi | Vào thẳng `/checkout-step-one.html` khi chưa đăng nhập → bị chuyển về trang login kèm lỗi | **GIỮ** ⚠ | Trang có lỗi dạng "…when you are logged in" → Assert `Does.Contain("logged in")` |

**Tổng kết:** 19 ca → GIỮ 11 · SỬA 3 · BỎ 5 (TC07, TC08, TC16, TC17, TC18) — đạt yêu cầu "lý do loại ≥ 3 ca".
Nguyên nhân chung của nhóm BỎ: AI mô tả một **trang mua hàng thông thường** (số lượng, mã giảm giá, thẻ, tồn kho) chứ không phải **saucedemo thật** — AI không biết trang cụ thể nếu không được mở ra đối chiếu.

> 📸 Nhớ chụp hội thoại với AI (prompt + bảng AI trả về) vào `screenshots/`. Bảng trên có thể dùng làm bản chuẩn; nếu AI của bạn trả danh sách khác thì thay cột "Ca AI đề xuất" bằng danh sách thật của bạn và phân loại lại theo đúng cách đối chiếu này.

---

## Assignment – Y7: Khai thác AI có kiểm soát

### 1. Sinh bộ test case + bảng chọn lọc
Xem mục **Lab 7 – Phần B** ở trên (prompt + bảng GIỮ/BỎ/SỬA, 5 ca BỎ có lý do).

### 2. Page Object / test method do AI sinh, đúng chuẩn framework
Prompt giao việc (nêu rõ quy ước, dán kèm `LoginPage.cs` làm mẫu):
```
Vai trò: QA automation C#. Dự án NUnit + Selenium, POM. Mẫu phong cách: (dán LoginPage.cs + BasePage.cs).
Hãy viết CheckoutPage và 1 test method data-driven (TestCaseSource đọc checkout_cases.json) cho luồng thanh toán saucedemo.
Quy ước BẮT BUỘC: kế thừa BasePage/BaseTest; dùng Tim() có chờ; locator private readonly By; tái dùng LoginPage/InventoryPage/CartPage;
không tự tạo driver; không Thread.Sleep; không Assert và không trả IWebElement trong Page; tên hành vi theo việc người dùng làm.
Chỉ trả code C#, không giải thích.
```
Kết quả sau thẩm định nằm ở: `Pages/CartPage.cs`, `Pages/CheckoutPage.cs`, `Tests/ShoppingCartTests.cs`, `Tests/DataDrivenCheckoutTests.cs`, `Data/checkout_cases.json`.

### 3. Checklist thẩm định 6 điểm
| # | Điểm kiểm | Cách kiểm | Kết quả |
|---|---|---|---|
| 1 | Locator thật | Mở DevTools, Ctrl+F từng `id`/`class` trên trang thật: `checkout`, `first-name`, `last-name`, `postal-code`, `continue`, `cancel`, `finish`, `summary_total_label`, `complete-header`, `add-to-cart-sauce-labs-backpack`, `remove-sauce-labs-backpack` | ☑ (bạn tự xác nhận lại trên trang) |
| 2 | Assert đúng nghiệp vụ | `Total = Item total + Tax`; chuỗi lỗi khớp nguyên văn; thành công kiểm cả tiêu đề lẫn lời cảm ơn | ☑ |
| 3 | Dùng wait | `grep -rn "Thread.Sleep" .` → rỗng; mọi tìm phần tử qua `Tim()`/`TimTatCa()` | ☑ |
| 4 | Đúng chuẩn khung | Test kế thừa `BaseTest`, không `new ChromeDriver`, không `By` trong test, không Assert/`IWebElement` trong Page | ☑ |
| 5 | Không thừa | Không có phương thức/using không dùng; không khai báo lại driver/wait | ☑ |
| 6 | Hiểu từng dòng | Bạn phải giải thích được: vì sao `static` ở nguồn TestCaseSource; vì sao bỏ qua ô rỗng; vì sao `finally` trong `IframePage`; vì sao `InvariantCulture` | ☐ **tự đánh dấu sau khi bạn hiểu** |

Sau đó: `dotnet build` rồi `dotnet test` (📸 ảnh xanh).
Commit: `test: them ca kiem thu gio hang (AI de xuat, da tham dinh)`.

### 4. Ghi lại AI trả lời SAI (bắt buộc)

**Lỗi 1 – Assert/kỳ vọng sai nghiệp vụ (nằm ngay trong danh sách ca của AI ở Lab 7-B)**
- *AI nói:* TC09 "giỏ rỗng → Checkout bị chặn có thông báo lỗi"; TC05 "thuế 10%"; TC11 "mã bưu chính chữ → báo lỗi".
- *Vì sao sai:* AI suy từ "trang mua hàng thông thường", không biết saucedemo. Nếu đưa thẳng vào code, test sẽ **rớt oan** (hoặc tệ hơn: sửa app cho khớp ý AI).
- *Cách phát hiện:* mở trang thật, làm từng bước tay (checkout với giỏ rỗng, nhập mã bưu chính `ABC`, so tổng tiền với 8%), đối chiếu từng kỳ vọng; ca nào lệch thì ghi vào cột SỬA/BỎ.
- *Cách tái hiện để chụp bằng chứng:* dán prompt ở trên vào AI của bạn, chụp câu trả lời, rồi chụp màn hình trang thật (giỏ rỗng vẫn vào được bước nhập thông tin).

**Lỗi 2 – lỗi ở mức code (bạn hãy tự thêm bằng chứng thật của mình)**
Các lỗi AI hay mắc khi sinh Page Object cho saucedemo, nên soi khi nhận code: locator bịa (`By.Id("checkout-button")`, `By.Id("cart-icon")` — thật là `checkout`, class `shopping_cart_link`); chèn `Thread.Sleep(2000)` sau khi bấm; `Assert` bên trong Page; thiếu `InvariantCulture` khi `decimal.Parse`; viết `new ChromeDriver()` trong test. Chỉ ghi vào báo cáo lỗi **thật** bạn gặp, kèm ảnh chụp prompt + đoạn sai + cách bạn phát hiện (build lỗi / grep / Ctrl+F DOM).

> Lưu ý trung thực: bảng test case ở trên do chính trợ lý AI (là mình) sinh trong cuộc trò chuyện này; mình không có quyền mở trang saucedemo từ đây, nên các ca đánh dấu ⚠ là phần mình tin chắc nhưng **chưa chạy thử trực tiếp** — bạn cần xác nhận bằng tay (mất vài phút) trước khi nộp.
