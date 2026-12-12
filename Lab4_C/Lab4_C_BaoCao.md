## Lab 4 – Phần C: Refactor test Bài 2–3 sang POM

| Test cũ (script) | Test mới | Page dùng |
|---|---|---|
| Đăng nhập đúng / bị khóa (Bài 2) | `Tests/LoginTests.cs` | `LoginPage`, `InventoryPage` |
| Thêm sản phẩm vào giỏ, mở giỏ (Bài 2 nâng cao) | `Tests/ShoppingCartTests.cs` | `InventoryPage`, `CartPage` |
| `/dynamic_loading/2` (Bài 3-A) | `Tests/DynamicLoadingTests.cs` | `DynamicLoadingPage` |
| Sắp xếp giá (Bài 3-B) | `Tests/SortPriceTests.cs` | `InventoryPage` |
| Alert/Confirm/Prompt + iframe (Bài 3-C) | `Tests/AlertAndIframeTests.cs` | `JavaScriptAlertsPage`, `IframePage` |

**Ba phép tự chấm** (chạy ở thư mục dự án; kết quả phải là *không có dòng nào*):

```bash
grep -rniE "\bBy\b|OrderBy|ThenBy" Tests/        # 1. không còn "By" trong test
grep -rn "Assert" Pages/                          # 2. không Assert trong Page
grep -rnE "public .*IWebElement" Pages/           # 3. không Page nào trả IWebElement
```
(Windows PowerShell: dùng `Select-String -Path Tests\*.cs -Pattern "By"` — đã chủ ý dùng `.Order()` thay `OrderBy` để Ctrl+F "By" trống.)

Quy tắc đã áp dụng: locator là `private readonly By` (locator có tham số như `NutThem(slug)` là hàm `private static`); chuyển trang → `return new TrangMoi(driver)`, ở lại trang → `return this`; mọi tìm phần tử qua `Tim()` có chờ.

**Chạy trước & sau refactor** (đề yêu cầu kết quả giống hệt):
```bash
git tag truoc-refactor            # tại commit cuối của Bài 3
dotnet test                       # 📸 ảnh TRƯỚC
git checkout main                 # sau khi refactor
dotnet test                       # 📸 ảnh SAU  (số test xanh/đỏ phải khớp)
```
Commit gợi ý: `refactor: chuyen LoginTests sang Page Object Model`.
