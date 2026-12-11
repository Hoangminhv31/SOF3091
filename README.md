# Mộc Market – Hệ thống quản lý bán đồ uống & đặt món QR

Ứng dụng web quản lý bán hàng và đặt món trực tuyến dành cho quán đồ uống / đồ ăn nhanh, xây dựng bằng **ASP.NET Core 8 MVC**, **EF Core 8** và **SQL Server** theo hướng **Database-First** (cấu trúc bảng được quản lý trực tiếp bằng script SQL trong `Database/01_CreateStore.sql`).

---

## Công nghệ & Tính năng chính

- **Backend:** ASP.NET Core 8 MVC, Entity Framework Core 8 (Database-First), SignalR, Rate Limiting, Cookie Authentication (`PasswordHasher`).
- **Frontend:** Razor Views, CSS Glacé Dark & Gold, JavaScript thuần, Leaflet + OpenStreetMap (bản đồ theo dõi giao hàng).
- **Tích hợp:**
  - **QRCoder:** Sinh mã QR thực đơn chung và mã QR theo từng bàn.
  - **Cloudinary:** Upload và tối ưu ảnh sản phẩm (JPG/PNG/WebP ≤ 5 MB).
  - **Telegram Bot:** Gửi thông báo đơn hàng mới, đơn sẵn sàng giao (kèm link Google Maps chỉ đường) và xác nhận thanh toán.
  - **VietQR động:** Tự sinh mã QR chuyển khoản kèm số tiền và nội dung theo mã đơn hàng.
  - **SignalR:** Cập nhật trạng thái đơn hàng, thanh toán và vị trí shipper theo thời gian thực.

---

## Yêu cầu môi trường

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- SQL Server (Express/Developer/LocalDB) và SQL Server Management Studio (SSMS)
- *(Tùy chọn)* `cloudflared` nếu muốn mở truy cập từ điện thoại ngoài mạng nội bộ qua Cloudflare Tunnel

---

## Hướng dẫn cài đặt & chạy lần đầu

### 1. Tạo cơ sở dữ liệu
1. Kiểm tra chuỗi kết nối `ConnectionStrings:DefaultConnection` trong [appsettings.json](appsettings.json) cho khớp với SQL Server instance trên máy bạn.
2. Mở file [Database/01_CreateStore.sql](Database/01_CreateStore.sql) bằng **SSMS** và nhấn **Execute** để chạy toàn bộ script (tạo database `DuanNetDb`, các bảng, ràng buộc và thực đơn mẫu).
   - Script viết theo kiểu idempotent, có thể chạy lại an toàn để cập nhật schema mà không làm mất dữ liệu đang có.

### 2. Khởi tạo tài khoản Quản lý (Admin) gốc
Mở PowerShell trong thư mục gốc dự án. Nếu database chưa có tài khoản nào, thiết lập mật khẩu Admin đầu tiên qua **User Secrets** hoặc biến môi trường (tối thiểu 8 ký tự, nên có chữ hoa, chữ thường và số):

```powershell
dotnet user-secrets set "BootstrapAdmin:UserName" "admin"
dotnet user-secrets set "BootstrapAdmin:Password" "MatKhauManh@123"
dotnet user-secrets set "BootstrapAdmin:FullName" "Quản lý cửa hàng"
# Tùy chọn (để dùng chức năng Quên mật khẩu):
dotnet user-secrets set "BootstrapAdmin:Email" "admin@example.com"
dotnet user-secrets set "BootstrapAdmin:Phone" "0901234567"
```

### 3. Chạy ứng dụng
```powershell
dotnet run
```
Mở trình duyệt theo địa chỉ hiển thị trên terminal (mặc định `http://localhost:5214`).
- Trang chủ (`/`) và thực đơn (`/menu`, `/customer`) dành cho khách đặt món qua QR, không cần đăng nhập.
- Nhân viên / Quản lý đăng nhập tại `/Auth/Login`.

> **Lưu ý:** Khi chạy bằng `dotnet run` (môi trường `Development`), ứng dụng tự động đọc cấu hình từ `dotnet user-secrets`. Nếu chạy kèm `--no-launch-profile`, hãy truyền thêm `--environment Development` hoặc đặt biến môi trường tương ứng.

---

## Cấu hình các dịch vụ tích hợp

Không lưu token, API key hoặc mật khẩu thật vào `appsettings.json` khi đưa lên Git. Dùng `dotnet user-secrets` khi chạy trên máy cá nhân (hoặc biến môi trường dạng `Section__Key` khi deploy):

### 1. Cloudinary (Upload ảnh sản phẩm)
```powershell
dotnet user-secrets set "Cloudinary:CloudName" "<CLOUD_NAME>"
dotnet user-secrets set "Cloudinary:ApiKey" "<API_KEY>"
dotnet user-secrets set "Cloudinary:ApiSecret" "<API_SECRET>"
```

Nếu thông tin Cloudinary không hợp lệ hoặc Cloudinary tạm thời không truy cập được, ứng dụng tự động lưu ảnh trong thư mục tải ảnh cục bộ thay vì báo lỗi upload.

### 2. Telegram Bot (Thông báo đơn hàng)
1. Nhắn `/newbot` cho `@BotFather` trên Telegram để lấy `BotToken`.
2. Nhắn tin cho bot vừa tạo, mở `https://api.telegram.org/bot<TOKEN>/getUpdates` để lấy `ChatId`.
3. Lưu cấu hình:
```powershell
dotnet user-secrets set "Telegram:BotToken" "<BOT_TOKEN>"
dotnet user-secrets set "Telegram:ChatId" "<CHAT_ID>"
```

### 3. Thanh toán chuyển khoản VietQR
```powershell
dotnet user-secrets set "Payment:BankCode" "VIB"
dotnet user-secrets set "Payment:AccountNumber" "<SO_TAI_KHOAN>"
dotnet user-secrets set "Payment:AccountName" "<TEN_CHU_TAI_KHOAN_KHONG_DAU>"
```

### 4. Email SMTP (Quên mật khẩu) & Số lượng bàn QR
```powershell
dotnet user-secrets set "Smtp:Host" "smtp.gmail.com"
dotnet user-secrets set "Smtp:Port" "587"
dotnet user-secrets set "Smtp:UserName" "<EMAIL>"
dotnet user-secrets set "Smtp:Password" "<APP_PASSWORD>"
dotnet user-secrets set "Smtp:From" "<EMAIL>"
dotnet user-secrets set "Smtp:EnableSsl" "true"

# Số lượng bàn hiển thị ở mục Mã QR theo bàn (mặc định 10, tối đa 100)
dotnet user-secrets set "Tables:Count" "10"
```

### 5. Cho khách ngoài mạng nội bộ quét QR (Cloudflare Tunnel)
1. Mở terminal thứ 2 và chạy:
   ```powershell
   cloudflared tunnel --url http://localhost:5214
   ```
2. Copy URL `https://...trycloudflare.com` vừa cấp, đặt vào `PublicBaseUrl` trong `appsettings.json` (hoặc `user-secrets`) rồi khởi động lại `dotnet run`.
3. Giữ cả `dotnet run` và `cloudflared` cùng chạy để mã QR hoạt động.

---

## Vai trò và luồng sử dụng chính

- **Khách hàng (không cần tài khoản):**
  - Quét QR vào `/menu` hoặc `/customer?tableNumber=...` để chọn món và gửi đơn tại `/cart`.
  - Hỗ trợ 3 hình thức nhận món: *Đến lấy mang đi*, *Uống tại quán* (nhập số bàn) và *Giao hàng tận nơi* (giới hạn giao trong **TP.HCM, Đồng Nai, Bình Dương** để đảm bảo chất lượng đồ uống).
  - Theo dõi trạng thái đơn, thanh toán và vị trí shipper theo thời gian thực tại `/track-order` bằng **Mã đơn + SĐT**.

- **Nhân viên (`Staff`):**
  - Đăng ký tại `/Auth/Register` và chờ Quản lý duyệt mới được đăng nhập.
  - Mở/đóng ca làm việc (`/Shifts`), lập và hoàn tất phiếu bán tại quầy (`/Orders/Create`), xử lý các đơn khách đặt qua QR (xác nhận, báo shipper qua Telegram, cập nhật tiến độ giao, bật chia sẻ GPS).

- **Quản lý (`Admin`):**
  - Quản lý danh mục (`/Categories`), đồ uống (`/Products` — upload ảnh Cloudinary, bật/tắt trạng thái `Đang bán` / `Tạm hết`), nhân viên (`/Staff` — duyệt, khóa/mở khóa), bàn QR (`/Tables`), toàn bộ hóa đơn (`/Orders`), báo cáo doanh thu theo ngày hoàn tất (`/Reports`) và hướng dẫn sao lưu database (`/Backups`).

---

## Mở rộng schema Database-First

Khi cần thay đổi cấu trúc bảng:
1. Cập nhật script trong [Database/01_CreateStore.sql](Database/01_CreateStore.sql) và chạy trên SQL Server trước.
2. Cập nhật entity và mapping tương ứng trong [Models/StoreEntities.cs](Models/StoreEntities.cs) và [Data/StoreDbContext.cs](Data/StoreDbContext.cs).

---

## Kiểm thử tự động
Xem [DuanNet.Tests/README.md](DuanNet.Tests/README.md): unit test + UI test (Selenium), tự chụp ảnh khi lỗi và xuất báo cáo HTML / Excel vào thư mục `TestReports/`.

## Tính năng mới: báo cáo xuất file, Trợ lý AI, demo use case

- **Báo cáo doanh thu** (`/Reports`): biểu đồ cột + bảng; xuất **Excel** (`ClosedXML`), **PDF** (`QuestPDF`, giấy phép Community) và **PNG** (ảnh biểu đồ).
- **Trợ lý AI** (`/Assistant`, chỉ Admin): hỏi đáp về doanh thu/đơn hàng, xác nhận / hủy đơn có kiểm soát. Cấu hình Claude (không bắt buộc):
  ```powershell
  dotnet user-secrets set "Assistant:ApiKey" "<API_KEY>"
  dotnet user-secrets set "Assistant:Model" "claude-sonnet-5-5"
  ```
  Không có API key thì trợ lý chạy chế độ ngoại tuyến (nhận diện từ khóa) vẫn dùng được.
- **Workflow đơn hàng** gom ở `Services/OrderWorkflow.cs` (dùng chung cho Controller, Trợ lý AI và test).
- **Dữ liệu demo**: chạy `Database/03_DemoData.sql` sau `01_CreateStore.sql`.
- **Demo use case**: xem [docs/DEMO_USECASE.md](docs/DEMO_USECASE.md).
