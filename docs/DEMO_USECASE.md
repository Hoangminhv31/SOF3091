# Demo các chức năng theo Use Case – Mộc Market

Tài liệu dùng để **demo trước cô** theo từng use case (UC): ai làm, làm gì, luồng đúng (positive), luồng sai (negative) và test tự động tương ứng.

## 0. Chuẩn bị trước giờ demo (5 phút)

| Bước | Việc làm |
|---|---|
| 1 | Chạy `Database/01_CreateStore.sql` rồi `Database/03_DemoData.sql` trong SSMS (tạo 60 đơn hoàn tất 30 ngày + 3 đơn chờ xác nhận + 1 đã xác nhận + 1 đã hủy). |
| 2 | Đặt mật khẩu admin: `dotnet user-secrets set "BootstrapAdmin:Password" "MatKhauManh@123"` |
| 3 | *(Tùy chọn)* Bật Claude cho Trợ lý AI: `dotnet user-secrets set "Assistant:ApiKey" "<API_KEY>"`. Không có key vẫn demo được ở **chế độ ngoại tuyến**. |
| 4 | Chạy web: `dotnet run` → mở `http://localhost:5214`. |
| 5 | Điền `DUANNET_ADMIN_USER/PASS` trong `DuanNet.Tests/test.runsettings` nếu muốn chạy UI test demo. |

Tài khoản demo: **admin** / mật khẩu ở bước 2. Đơn demo: `DEMOPEND01` (SĐT `0900000001`), `DEMOPEND02`, `DEMOPEND03`, `DEMOCONF01`, `DEMOCANC01`.

## 1. Danh sách use case

| UC | Tên | Tác nhân | Trang / API |
|---|---|---|---|
| UC01 | Đăng nhập / đăng xuất | Admin, Staff | `/Auth/Login` |
| UC02 | Đăng ký & duyệt nhân viên | Staff, Admin | `/Auth/Register`, `/Staff` |
| UC03 | Đặt món qua QR (lấy mang đi / tại quán / giao hàng) | Khách | `/menu`, `/cart` |
| UC04 | Tra cứu đơn theo Mã đơn + SĐT | Khách | `/track-order` |
| UC05 | Xử lý đơn: xác nhận → hoàn tất / hủy | Staff, Admin | `/Orders` |
| UC06 | Thanh toán chuyển khoản (VietQR) | Khách, Staff | `/cart`, `/Orders/Details` |
| UC07 | Giao hàng GHN + theo dõi shipper | Staff, Khách | `/Orders/Details`, `/track-order` |
| UC08 | Mở / đóng ca bán hàng | Staff | `/Shifts` |
| UC09 | Quản lý đồ uống & danh mục | Admin | `/Products`, `/Categories` |
| UC10 | **Xem báo cáo doanh thu + biểu đồ** | Admin | `/Reports` |
| UC11 | **Xuất báo cáo Excel / PDF / PNG** | Admin | `/Reports/ExportExcel`, `/Reports/ExportPdf`, nút PNG |
| UC12 | **Trợ lý AI** hỏi đáp & thao tác đơn | Admin | `/Assistant` |
| UC13 | Sao lưu dữ liệu | Admin | `/Backups` |

## 2. Kịch bản demo chi tiết

### UC05 – Xử lý đơn (workflow đúng / sai)
**Sơ đồ trạng thái**

```
Pending ──xác nhận──▶ Confirmed ──hoàn tất──▶ Completed (cuối)
   │                      │
   └──────── hủy (bắt buộc lý do) ────────▶ Cancelled (cuối)
```

| | Thao tác demo | Kết quả mong đợi |
|---|---|---|
| ✅ Positive | Đăng nhập admin → `/Orders` → mở `DEMOPEND01` → **Xác nhận** → **Hoàn tất** | Trạng thái `Chờ xác nhận → Đã xác nhận → Hoàn tất`, doanh thu hôm nay tăng ở Dashboard |
| ❌ Negative | Mở `DEMOPEND03` → **Hủy** nhưng để trống lý do | Báo "Vui lòng nhập lý do hủy hóa đơn", đơn giữ nguyên |
| ❌ Negative | Mở `DEMOPEND02` (chuyển khoản, chưa thu tiền) → xác nhận → **Hoàn tất** | Bị chặn "Hãy xác nhận đã nhận tiền chuyển khoản…" |
| ❌ Negative | Mở đơn đã `Hoàn tất` → cố hủy | Không có nút / báo "Không thể chuyển hóa đơn sang trạng thái này" |
| ❌ Negative | Đơn giao hàng đã lấy hàng → hủy | "Đơn đang được giao, không thể hủy" |

Test tự động: `OrderWorkflowTests` (19 test Positive/Negative), `AssistantToolsTests`.

### UC10 + UC11 – Báo cáo và xuất file
1. Đăng nhập admin → menu **Báo cáo doanh thu**.
2. Chọn khoảng ngày, **Nhóm theo** lần lượt Ngày / Tháng / Đồ uống / Nhân viên → bảng + biểu đồ cột đổi theo.
3. Bấm **⬇ Excel** → tải `BaoCaoDoanhThu_*.xlsx` (mở bằng Excel, có dòng TỔNG dùng công thức).
4. Bấm **⬇ PDF** → tải `BaoCaoDoanhThu_*.pdf`.
5. Bấm **⬇ PNG** → tải ảnh biểu đồ `BieuDoDoanhThu_*.png`.
6. ❌ Negative: chọn *Từ ngày* lớn hơn *Đến ngày* → báo lỗi, không có dữ liệu; gọi trực tiếp `/Reports/ExportPdf?from=2026-12-31&to=2026-01-01` → 400.
7. ❌ Negative: chưa đăng nhập vào `/Reports` → chuyển về trang đăng nhập; đăng nhập Staff → bị từ chối (chỉ Admin).

Test tự động: `ReportQueryServiceTests` (doanh thu chỉ tính đơn hoàn tất), `ReportExporterTests` (mở lại file Excel kiểm tra ô, PDF hợp lệ), `UseCaseDemoTests.UC04–UC06`.

### UC12 – Trợ lý AI
Vào **Trợ lý AI** (menu bên trái). Trợ lý đọc SQL qua các *công cụ* cố định, **không chạy SQL tự do**.

| Câu hỏi / lệnh | Công cụ được gọi | Kết quả |
|---|---|---|
| "Doanh thu 7 ngày qua" | `get_revenue_report` | Tổng tiền + link tải Excel/PDF |
| "Top món bán chạy tháng này" | `get_top_products` | 5 món bán chạy |
| "Đơn nào đang chờ xác nhận?" | `list_orders` | Danh sách `DEMOPEND01..03` |
| "Có bao nhiêu đơn theo trạng thái?" | `count_orders_by_status` | Số đơn từng trạng thái |
| "Xem đơn DEMOPEND01" | `get_order` | Chi tiết đơn |
| ❌ "Xác nhận đơn DEMOPEND01" (khi **chưa** bật quyền) | `confirm_order` bị chặn | "Thao tác này đang bị tắt…", đơn giữ nguyên |
| ✅ Bật "Cho phép trợ lý thực hiện thao tác" rồi "Xác nhận đơn DEMOPEND01" | `confirm_order` | ✅ đơn chuyển `Đã xác nhận` (cùng luật `OrderWorkflow`) |
| ❌ "Hủy đơn DEMOPEND03" (không lý do) | – | Trợ lý hỏi lại lý do |
| ✅ "Hủy đơn DEMOPEND03 lý do: khách đổi ý" | `cancel_order` | Đơn `Đã hủy`, lưu lý do + người hủy |
| ❌ "Hủy đơn DEMOCANC01 lý do: thử" | `cancel_order` | Bị từ chối vì đơn đã hủy |

Phần AI: có `Assistant:ApiKey` → dùng Claude (tool use); không có → chế độ ngoại tuyến nhận diện từ khóa tiếng Việt, gọi cùng bộ công cụ. Nếu gọi Claude lỗi mạng sẽ tự chuyển ngoại tuyến.

Test tự động: `AssistantServiceTests` (chế độ ngoại tuyến), `AssistantToolsTests`, `UseCaseDemoTests.UC07–UC08`.

### UC03 / UC04 – Khách đặt món và tra cứu
- ✅ Quét QR → `/menu` → thêm món → `/cart` → chọn *Uống tại quán* + số bàn → gửi đơn → nhận Mã đơn.
- ✅ `/track-order`: nhập `DEMOPEND01` + `0900000001` → thấy trạng thái.
- ❌ Giỏ trống → "Giỏ hàng đang trống". ❌ Giao hàng + thành phố Hà Nội → cảnh báo không hỗ trợ. ❌ Mã đơn sai → "Không tìm thấy đơn phù hợp".

Test tự động: `OrderFlowTests`, `PublicPagesTests`, `UseCaseDemoTests.UC03`.

## 3. Chạy toàn bộ test và xem báo cáo (2 phút)
1. Web đang chạy → Visual Studio **Test > Run All Tests** (hoặc `dotnet test`).
2. Mở `TestReports/latest.html` (lọc Lỗi/Đạt/Bỏ qua, Unit/UI) và `TestReports/latest.xlsx` (sheet *Tổng quan / Chi tiết / Lỗi + ảnh chụp*).
3. Ảnh chụp từng bước demo nằm ở `TestReports/<lần chạy>/screenshots/demo/*.png`; ảnh lỗi ở `screenshots/*.png`.
4. Để cô xem **ảnh lỗi tự động**: chạy riêng `Demo_IntentionalFailure_ProducesScreenshot`.
5. **Xuất PDF báo cáo test:** mở `latest.html` → *In* → *Lưu dưới dạng PDF*.

## 4. Bảng đối chiếu yêu cầu

| Yêu cầu | Đáp ứng ở đâu |
|---|---|
| Báo cáo trên web | `/Reports` (bảng + biểu đồ), Dashboard |
| Xuất PDF / Excel / PNG | `/Reports/ExportPdf`, `/Reports/ExportExcel`, nút PNG; báo cáo test: HTML + Excel + ảnh PNG |
| Trợ lý AI xử lý & thực hiện chức năng | `/Assistant` (đọc SQL, xác nhận / hủy đơn có kiểm soát) |
| Dữ liệu SQL | `Database/01_CreateStore.sql`, `03_DemoData.sql` |
| Workflow positive / negative | `OrderWorkflow` + `OrderWorkflowTests`, `UseCaseDemoTests` |
| Demo use case | tài liệu này + `UseCaseDemoTests` |
