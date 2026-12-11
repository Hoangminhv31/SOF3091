# DuanNet.Tests – Unit test + UI test + báo cáo HTML/Excel

Project kiểm thử cho DuanNet (NUnit 4, Selenium, ClosedXML).

| Nhóm | Thư mục | Cần gì để chạy | Làm gì |
|------|---------|----------------|--------|
| **Unit** | `Unit/` | Không cần gì (dùng DB trong bộ nhớ) | Kiểm tra logic: vùng giao hàng, kiểm tra ảnh upload, đăng nhập, ánh xạ trạng thái GHN, validation form, giờ VN, … |
| **UI** | `UI/` | Web đang chạy + trình duyệt Edge/Chrome | Mở trình duyệt thật, thao tác trang khách, giỏ hàng, tra cứu đơn, đăng nhập. **Test lỗi sẽ tự chụp ảnh màn hình.** |

## Chạy trong Visual Studio
1. Mở `DuanNet.sln`, **Build Solution** (lần đầu sẽ tải NuGet).
2. Mở **Test > Test Explorer** → **Run All Tests**.
3. UI test cần web đang chạy: chạy project `DuanNet` bằng **Ctrl+F5** (hoặc `dotnet run` ở terminal khác) trước.
   Nếu web chưa chạy, UI test được đánh dấu **Bỏ qua** (không bị tính là lỗi) và báo cáo ghi rõ lý do.

Hoặc dùng dòng lệnh: `dotnet test`

## Báo cáo
Sau mỗi lần chạy, báo cáo nằm ở thư mục **`TestReports/`** (cạnh file `.sln`):

```
TestReports/
├─ latest.html          ← bản mới nhất (mở bằng trình duyệt)
├─ latest.xlsx          ← bản mới nhất (mở bằng Excel)
├─ latest.pdf           ← bản mới nhất (PDF)
├─ latest.log           ← log quá trình chạy mới nhất
└─ 20261207-101530/     ← mỗi lần chạy một thư mục
   ├─ <yyyyMMddHHmm>.html  ← có lọc Lỗi/Đạt/Bỏ qua, ảnh lỗi nhúng sẵn (bấm vào ảnh để phóng to)
   ├─ <yyyyMMddHHmm>.xlsx  ← 3 sheet: Tổng quan | Chi tiết | Lỗi + ảnh chụp
   ├─ <yyyyMMddHHmm>.pdf   ← báo cáo PDF: tổng quan, từng bước workflow (mong đợi/thực tế/ảnh), toàn bộ test
   ├─ <yyyyMMddHHmm>.log   ← LOG quá trình chạy (bắt đầu/kết thúc từng test, từng bước, tổng kết)
   └─ screenshots/      ← ảnh PNG chụp tự động khi UI test lỗi
```

## Cấu hình – `test.runsettings`
| Biến | Mặc định | Ý nghĩa |
|------|----------|---------|
| `DUANNET_BASE_URL` | `http://localhost:5214` | Địa chỉ web đang chạy |
| `DUANNET_BROWSER` | `edge` | `edge` hoặc `chrome` |
| `DUANNET_HEADLESS` | `true` | `false` để nhìn thấy trình duyệt chạy |
| `DUANNET_ADMIN_USER` / `DUANNET_ADMIN_PASS` | (trống) | Điền tài khoản admin để chạy test đăng nhập thành công |

> Lần đầu chạy UI test, Selenium tự tải driver của trình duyệt nên máy cần có Internet.

## Thử tính năng chụp ảnh khi lỗi
Trong Test Explorer, chọn test **`Demo_IntentionalFailure_ProducesScreenshot`** (đánh dấu `Explicit`, không chạy cùng "Run All") rồi chạy riêng.
Test này cố tình lỗi → ảnh chụp xuất hiện trong `TestReports/.../screenshots` và được nhúng vào cả báo cáo HTML lẫn Excel.

## Ghi chú
- Test **Unit** lỗi không có giao diện nên không có ảnh; báo cáo ghi thông báo lỗi + stack trace.
- UI test `Login_WrongCredentials`, `TrackOrder_UnknownCode` cần SQL Server của web đang chạy bình thường.

## Test bổ sung (workflow, báo cáo, xuất file, Trợ lý AI, demo use case)

| File | Nội dung |
|---|---|
| `Unit/OrderWorkflowTests.cs` | Luồng đơn hàng ĐÚNG / SAI (hủy không lý do, nhảy cóc trạng thái, chuyển khoản chưa thu tiền, đơn đang giao…) |
| `Unit/ReportQueryServiceTests.cs` | Doanh thu chỉ tính đơn hoàn tất; nhóm theo ngày/tháng/đồ uống/nhân viên; khoảng ngày sai |
| `Unit/ReportExporterTests.cs` | Mở lại file Excel kiểm tra ô; PDF hợp lệ; báo cáo rỗng |
| `Unit/AssistantToolsTests.cs`, `Unit/AssistantServiceTests.cs` | Công cụ Trợ lý AI + chế độ ngoại tuyến (bật/tắt quyền thao tác) |
| `UI/UseCaseDemoTests.cs` | Kịch bản demo UC01–UC08 trên trình duyệt thật, chụp ảnh từng bước vào `screenshots/demo` |

Cần chạy `Database/03_DemoData.sql` và điền `DUANNET_ADMIN_USER/PASS` để các UI test demo chạy đủ.
