## Lab 3 – Phần B: Dropdown & Assert đúng nghiệp vụ

- Bản nộp Bài 3 (còn `By` trong test): `Lab3_B/SortPriceScriptTests.cs`
- Bản đã refactor POM (Bài 4): `Tests/SortPriceTests.cs`

Đã làm đúng yêu cầu: đăng nhập → `SelectElement` chọn `lohi` (dropdown `product_sort_container`) → `FindElements` lấy 6 giá → bỏ `$`, đổi sang `decimal` → Assert **tăng dần thật sự**.

Vì sao Assert này không "xanh giả":
| Kiểm tra | Mục đích |
|---|---|
| `Is.Ordered` / so với chính nó sau khi sắp xếp | Giá thật sự tăng dần, không chỉ đếm `= 6` |
| `Is.Not.Ordered` cho danh sách **trước** khi sort | Nếu mặc định đã tăng dần thì test không chứng minh được gì |
| `CultureInfo.InvariantCulture` | Máy vi-VN đọc `"29.99"` thành `2999` mà không báo lỗi |
| Chờ dropdown bằng `WebDriverWait` | Không `Thread.Sleep`, không trộn Implicit Wait |

📸 Chụp: `dotnet test --filter "Category=Sort"` ra xanh.
