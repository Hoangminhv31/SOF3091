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
