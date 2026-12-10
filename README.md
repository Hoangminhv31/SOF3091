[![Tests](https://github.com/Hoangminhv31/SOF3091/actions/workflows/tests.yml/badge.svg)](https://github.com/Hoangminhv31/SOF3091/actions/workflows/tests.yml)

# SOF3091 — Framework kiểm thử tự động cho SauceDemo

Framework kiểm thử tự động end-to-end cho trang [saucedemo.com](https://www.saucedemo.com/), viết bằng C#, NUnit và Selenium WebDriver theo mô hình Page Object Model, gồm 19 ca kiểm thử và CI tự động bằng GitHub Actions.

## Công nghệ

- **C# / .NET 10** · **NUnit**
- **Selenium WebDriver** (Chrome mặc định; hỗ trợ Firefox, Edge qua cấu hình)
- **Page Object Model** — BasePage, LoginPage, InventoryPage, CartPage, CheckoutPage
- **Cấu hình tách file** — `Config/appsettings.json`
- **Data-driven** — dữ liệu test ở `Data/*.json`
- **Chạy song song** theo class (tối đa 4 luồng)
- **GitHub Actions** — tự chạy test mỗi lần push / pull request

## Cấu trúc thư mục

```
SOF3091/
├── Config/       # appsettings.json, TestConfig, ConfigReader
├── Core/         # BaseTest (mở/đóng trình duyệt), DriverFactory
├── Data/         # users.json, checkout_cases.json, lớp dữ liệu, DataLoader
├── Pages/        # BasePage + các Page Object
├── Tests/        # LoginTests, InventoryTests, CartTests, CheckoutTests
├── Utilities/    # Log (ghi ra màn hình và file), ScreenshotHelper
├── screenshots/  # ảnh minh họa
└── .github/workflows/tests.yml   # CI
```

## Các ca kiểm thử (19 ca)

| Nhóm | Số ca | Nội dung |
|---|---|---|
| Đăng nhập | 7 | 6 ca từ `users.json` (hợp lệ, user bị khóa, bỏ trống, sai tài khoản...) + đăng xuất |
| Trang sản phẩm | 4 | Số lượng sản phẩm, sắp xếp giá tăng / giảm, sắp xếp tên Z→A |
| Giỏ hàng | 3 | Số trên biểu tượng giỏ, nội dung giỏ, xóa sản phẩm |
| Thanh toán | 5 | 4 ca từ `checkout_cases.json` (hợp lệ, thiếu từng trường) + kiểm tra tổng tiền |

## Cách chạy

Yêu cầu: đã cài **.NET SDK 10** và **Google Chrome**.

```bash
git clone https://github.com/Hoangminhv31/SOF3091.git
cd SOF3091
dotnet restore
dotnet test
```

Chạy kèm báo cáo `.trx` (giống trên CI):

```bash
dotnet test --logger "trx" --results-directory ./ketqua
```

Chạy riêng một nhóm test:

```bash
dotnet test --filter "FullyQualifiedName~CartTests"
```

### Cấu hình

Sửa `Config/appsettings.json` hoặc ghi đè bằng biến môi trường có tiền tố `TEST_`:

```json
{
  "BaseUrl": "https://www.saucedemo.com/",
  "Browser": "chrome",
  "TimeoutSeconds": 30,
  "Headless": true
}
```

- `Browser`: `chrome` | `firefox` | `edge`
- `Headless`: `true` để chạy ẩn; đặt `false` nếu muốn xem trình duyệt khi chạy ở máy.
- Ví dụ ghi đè: `TEST_Browser=firefox dotnet test`

## Logging và báo cáo

- Log tiến trình hiện ngay khi chạy và được ghi vào `logs/test.log` trong thư mục chạy (`bin/Debug/.../logs`).
- Báo cáo kết quả dạng `.trx` (xem lệnh phía trên).
- Khi một ca test rớt, framework tự chụp ảnh màn hình vào thư mục `screenshots` trong thư mục chạy.
- Trên CI, báo cáo, log và ảnh lỗi được lưu ở mục **Artifacts** của mỗi lần chạy.

## Ảnh minh họa

**Báo cáo kết quả test**

![Báo cáo test](screenshots/bao-cao-test.png)

**CI xanh**

![CI xanh](screenshots/workflow-xanh.png)

**CI đỏ khi cố tình làm sai 1 ca test (chứng minh CI hoạt động)**

![CI đỏ](screenshots/workflow-do.png)

## Ghi chú

Dự án phục vụ mục đích học tập (môn SOF3091). Trang [saucedemo.com](https://www.saucedemo.com/) là môi trường demo công khai cho phép kiểm thử; tài khoản dùng trong test là tài khoản demo do trang này công bố.
