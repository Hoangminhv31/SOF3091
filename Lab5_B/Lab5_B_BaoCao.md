## Lab 5 – Phần B: Driver Factory

File: `Core/DriverFactory.cs` (+ `Config/` để đọc `Browser`, `Headless`, cỡ cửa sổ).

| Yêu cầu đề | Đã đáp ứng |
|---|---|
| ≥ 2 trình duyệt | Chrome, Firefox, Edge |
| Trả `IWebDriver` (đa hình) | `Create(TestConfig) → IWebDriver` |
| Tên sai → báo lỗi rõ | `ArgumentException: Trình duyệt không hỗ trợ: 'chorme'. Hợp lệ: chrome | firefox | edge` |
| Headless áp cho MỌI trình duyệt | Cả 3 đều `new XxxDriver(XxxOpts(cfg))` |

Cú pháp khác nhau cần nhớ: Chrome/Edge `--headless=new` + `--window-size=W,H`; Firefox `--headless` (không `=new`) + `--width`/`--height`. Không dùng `Maximize()` vì headless có cửa sổ ảo.

**Nộp 2 ảnh từ CÙNG một code**, chỉ đổi 1 chữ trong `Config/appsettings.json`:
1. `"Browser": "chrome"` → `dotnet test --filter "Category=Login"` → 📸
2. `"Browser": "firefox"` → chạy lại → 📸 (lần đầu hơi lâu vì Selenium Manager tải driver)

Muốn thấy rõ cửa sổ mở: tạm đặt `"Headless": false`. Có thể đổi không sửa file bằng biến môi trường: `TEST_Browser=firefox dotnet test` (PowerShell: `$env:TEST_Browser="firefox"; dotnet test`).

Thử lỗi tên sai: đặt `"Browser": "chorme"` → test rớt ngay với thông báo ở bảng trên.
