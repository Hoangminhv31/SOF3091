# Bài 7 – Sử dụng AI sinh test method mới

## 1. Tính năng được chọn

Đăng nhập SauceDemo – kiểm tra trường hợp người dùng để trống đồng thời Username và Password.

## 2. Prompt đã sử dụng

> Hãy bổ sung DUY NHẤT MỘT test method mới vào class `LoginTests` hiện có để kiểm tra chức năng đăng nhập SauceDemo khi cả Username và Password đều để trống. Trước khi viết code, đọc và tuân thủ cấu trúc dự án hiện tại. Test class phải kế thừa `BaseTest`; không tự khai báo SetUp/TearDown và không tạo WebDriver. Tái sử dụng Page Object `LoginPage` hiện có, không thao tác locator trực tiếp trong test. Mọi locator phải được khai báo private trong Page Object. Việc tìm phần tử phải thông qua `Tim()` của `BasePage`, hàm này có Explicit Wait. Không dùng `Thread.Sleep`, không tạo driver mới, không tạo Page Object trùng chức năng và không sửa các test method hiện có. Sau khi đăng nhập với hai chuỗi rỗng, xác nhận thông báo lỗi có nội dung `Username is required`. Cuối cùng, tự kiểm tra đủ 6 tiêu chí: (1) kế thừa BaseTest, (2) thao tác chờ qua Tim() có Explicit Wait, (3) locator private, (4) tái sử dụng Page Object, (5) không tạo WebDriver, (6) không dùng Thread.Sleep. Chỉ tạo đúng một test method mới.

## 3. Kết quả AI sinh

**File sửa:** `Tests/LoginTests.cs`

**Method mới:** `DangNhap_DeTrongCaTaiKhoanVaMatKhau_HienLoi`

```csharp
[Test]
[Category("Login")]
public void DangNhap_DeTrongCaTaiKhoanVaMatKhau_HienLoi()
{
    var loginPage = new LoginPage(driver);

    loginPage.DangNhap("", "");

    Assert.That(loginPage.LayThongBaoLoi(), Does.Contain("Username is required"));
}
```

Method sử dụng `driver` được cấp bởi `BaseTest`, gọi `LoginPage.DangNhap()` và `LoginPage.LayThongBaoLoi()`. Locator không được khai báo trong test; `LoginPage` kế thừa `BasePage` và các thao tác tìm phần tử dùng `Tim()`.

## 4. Checklist thẩm định 6 điểm

- [x] **1. Kế thừa BaseTest:** `LoginTests : BaseTest` đã có sẵn và được giữ nguyên.
- [x] **2. Dùng Tim() có chờ:** method gọi các hàm Page Object; `LoginPage` dùng `Tim()`, `BasePage.Tim()` dùng `WebDriverWait.Until()`.
- [x] **3. Locator private:** không thêm locator; các locator hiện có trong `LoginPage` đều là `private readonly By`.
- [x] **4. Tái sử dụng Page Object:** dùng lại `LoginPage`, không tạo lớp Page Object mới.
- [x] **5. Không tạo driver:** dùng `driver` kế thừa từ `BaseTest`; không gọi `new ChromeDriver()` hoặc `DriverFactory.Create()` trong test.
- [x] **6. Không Thread.Sleep:** method mới và luồng Page Object được gọi không sử dụng `Thread.Sleep`.

## 5. Kết quả build và test

Chưa thể xác nhận build/test trong môi trường thực thi hiện tại: lệnh `dotnet build` và `dotnet test` đều không chạy được vì môi trường không cài .NET SDK (`dotnet: command not found`). Đây là giới hạn môi trường, không phải kết quả PASS/FAIL của dự án.

Chạy tại thư mục chứa `FirstTests.csproj` trên máy đã cài .NET 10 SDK:

```bash
dotnet build
dotnet test
```

**Trạng thái:** Checklist code đã rà soát; build và test runtime còn chờ chạy trên máy có .NET SDK và trình duyệt phù hợp.
## KẾT QUẢ BUILD VÀ TEST

**1. Kết quả Build**

- Lệnh: `dotnet build`
- Kết quả: Build succeeded.
- Project: FirstTests (.NET 10.0).

**2. Kết quả kiểm thử**

- Lệnh: `dotnet test`
- Tổng số test: 19.
- Passed: 19.
- Failed: 0.
- Skipped: 0.
- Thời gian thực thi: 44 giây.

**3. Kết luận**

Quá trình build và kiểm thử hoàn tất thành công. Toàn bộ 19 test case đều PASS, bao gồm test method mới được AI đề xuất: `DangNhap_DeTrongCaTaiKhoanVaMatKhau_HienLoi`.

**4. Minh chứng**

Đính kèm ảnh chụp màn hình kết quả chạy `dotnet test`, thể hiện 19/19 test thành công và Build succeeded.
