# Hướng dẫn cài đặt, triển khai và validate - Mộc Market

Tài liệu dành cho Final Assignment môn Dự án .NET 1, gồm hướng dẫn cài đặt/triển khai (Sản phẩm N4) và validate dữ liệu phía client (Yêu cầu Y2).

## 1. Tổng quan dự án

**Mộc Market** là website quản lý và bán đồ uống. Mục tiêu là hỗ trợ khách xem thực đơn, đặt món và tra cứu đơn hàng; đồng thời hỗ trợ nhân viên/quản lý vận hành sản phẩm, đơn hàng, kho và hoạt động bán hàng.

Các chức năng chính:

- Thực đơn công khai, giỏ hàng, đặt món tại quán/đến lấy/giao hàng và tra cứu đơn.
- Quản lý đồ uống, danh mục, nhân viên, ca làm và hóa đơn.
- Phân quyền nhân viên và quản lý; trạng thái đơn được cập nhật theo thời gian thực.
- Báo cáo doanh thu, tích hợp Cloudinary cho ảnh và SMTP cho email đặt lại mật khẩu.

Ứng dụng sử dụng ASP.NET Core 8 MVC, EF Core 8, SQL Server và Razor Views. Dự án theo hướng **database-first**: schema SQL là nguồn quản lý cơ sở dữ liệu; EF Core không tự tạo/cập nhật database khi chạy ứng dụng.

## 2. Yêu cầu hệ thống

### Máy phát triển

- Windows 10/11.
- .NET 8 SDK.
- SQL Server (SQL Server Express hoặc Developer phù hợp cho môi trường học tập).
- SQL Server Management Studio (SSMS).
- Visual Studio 2022 17.8 trở lên, workload **ASP.NET and web development**.

### Máy chủ triển khai

- Windows Server được hỗ trợ bởi .NET 8.
- IIS (Internet Information Services).
- .NET 8 ASP.NET Core Hosting Bundle.
- SQL Server truy cập được từ máy chủ ứng dụng.

## 3. Cài đặt cơ sở dữ liệu

1. Cài đặt và khởi động SQL Server; ghi lại tên server/instance, ví dụ `localhost\SQLEXPRESS`.
2. Mở SSMS và kết nối tới đúng instance bằng tài khoản Windows hoặc SQL Server có quyền tạo database.
3. Mở file `Database/01_CreateStore.sql` trong SSMS.
4. Chọn **Execute** để chạy toàn bộ script. Script tạo `DuanNetDb`, các bảng/quan hệ và dữ liệu mẫu. Không chạy trên database sản xuất có dữ liệu cần giữ nếu chưa sao lưu và kiểm tra nội dung script.
5. Trong Object Explorer, làm mới mục **Databases** và xác nhận `DuanNetDb` đã được tạo.

Nếu thay đổi schema, cập nhật/chạy script SQL trước khi chạy website, sau đó cập nhật entity/mapping tương ứng. Không dùng `Database.Migrate()` để thay thế quy trình này.

## 4. Cấu hình dự án

### Chuỗi kết nối

Mở `appsettings.json`, thay `ConnectionStrings:DefaultConnection` cho khớp tên SQL Server và phương thức xác thực đang dùng. Ví dụ SQL Server Express với Windows Authentication:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost\\SQLEXPRESS;Database=DuanNetDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
  }
}
```

Nếu dùng SQL Server mặc định, có thể thay `localhost\\SQLEXPRESS` bằng `localhost` hoặc tên instance thực tế. Với SQL Authentication, dùng tài khoản ứng dụng có quyền cần thiết; không đưa mật khẩu thật vào Git. Có thể đặt toàn bộ connection string bằng biến môi trường `ConnectionStrings__DefaultConnection`.

### Cloudinary và SMTP khi chạy cục bộ

Mở PowerShell tại thư mục chứa `DuanNet.csproj`. Lưu thông tin Cloudinary lấy từ Cloudinary Console bằng User Secrets để dùng lại an toàn trên máy phát triển:

```powershell
dotnet user-secrets set "Cloudinary:CloudName" "TEN_CLOUD" --project .\DuanNet.csproj
dotnet user-secrets set "Cloudinary:ApiKey" "API_KEY" --project .\DuanNet.csproj
dotnet user-secrets set "Cloudinary:ApiSecret" "API_SECRET" --project .\DuanNet.csproj

Nếu thông tin Cloudinary sai hoặc dịch vụ Cloudinary không truy cập được, ứng dụng tự động dùng thư mục upload cục bộ làm phương án dự phòng.

# SMTP cần thiết khi dùng chức năng gửi email đặt lại mật khẩu.
$env:Smtp__Host = "smtp.example.com"
$env:Smtp__Port = "587"
$env:Smtp__UserName = "tai-khoan-smtp"
$env:Smtp__Password = "mat-khau-hoac-app-password"
$env:Smtp__From = "no-reply@example.com"
$env:Smtp__EnableSsl = "true"

# Chỉ cần nếu cho phép thanh toán chuyển khoản VietQR.
$env:BankTransfer__BankBin = "MA_NGAN_HANG"
$env:BankTransfer__AccountNumber = "SO_TAI_KHOAN"
$env:BankTransfer__AccountName = "TEN_CHU_TAI_KHOAN"

# Chỉ cần nếu database chưa có tài khoản quản lý.
$env:BootstrapAdmin__Password = "MatKhauManhCuaBan"

dotnet run --launch-profile http
```

User Secrets chỉ được nạp trong môi trường `Development`, vì vậy không dùng `--no-launch-profile` khi chạy theo cách trên. Có thể dùng biến môi trường `Cloudinary__CloudName`, `Cloudinary__ApiKey`, `Cloudinary__ApiSecret` thay thế; dấu gạch dưới kép (`__`) ánh xạ sang dấu `:` trong cấu hình ASP.NET Core. Cấu hình Cloudinary là bắt buộc khi khởi động ứng dụng. SMTP chỉ bắt buộc nếu cần gửi email. Biến `$env:` chỉ có hiệu lực trong cửa sổ PowerShell hiện tại; cần đặt lại trong phiên mới.

Không commit API secret, mật khẩu SMTP, mật khẩu database hoặc mật khẩu quản lý vào source control. Trên máy chủ, lưu secrets bằng cơ chế quản lý secrets phù hợp và giới hạn người có quyền đọc chúng.

## 5. Chạy ứng dụng cục bộ

Từ thư mục dự án, sau khi cấu hình SQL Server và các biến môi trường cần thiết:

```powershell
dotnet restore
dotnet run
```

Mở URL `https://localhost:<port>` hoặc `http://localhost:<port>` được lệnh `dotnet run` in ra. Khi dùng HTTPS lần đầu, nếu trình duyệt cảnh báo chứng chỉ phát triển, có thể tin cậy chứng chỉ bằng `dotnet dev-certs https --trust`.

Để tạo bản publish Release:

```powershell
dotnet publish -c Release -o .\publish
```

## 6. Triển khai lên VPS Windows Server bằng IIS

### 6.1 Cài IIS và Hosting Bundle

1. Trong **Server Manager → Add Roles and Features**, cài role **Web Server (IIS)** và các thành phần IIS Management cần thiết.
2. Cài **.NET 8 ASP.NET Core Hosting Bundle** tương ứng với ứng dụng. Hosting Bundle cài ASP.NET Core Module để IIS chuyển tiếp request tới ứng dụng ASP.NET Core.
3. Nếu IIS được cài sau Hosting Bundle, chạy lại bộ cài Hosting Bundle ở chế độ Repair.
4. Khởi động lại IIS/máy chủ theo hướng dẫn của bộ cài để module được nạp.

### 6.2 Publish ứng dụng

Trên máy phát triển, tại thư mục dự án chạy:

```powershell
dotnet publish -c Release -o .\publish
```

Chép **nội dung** thư mục `publish` lên VPS, ví dụ `C:\Sites\MocMarket`. Không publish hoặc chép thư mục `bin`/`obj` thay cho output publish.

### 6.3 Tạo Application Pool

1. Mở **IIS Manager → Application Pools → Add Application Pool**.
2. Đặt tên, ví dụ `MocMarketPool`.
3. Chọn **.NET CLR Version: No Managed Code** vì ASP.NET Core được chạy bởi Hosting Bundle, không chạy trong .NET Framework CLR của IIS.
4. Dùng **ApplicationPoolIdentity** hoặc một service account chuyên dụng có quyền đọc/chạy file trong thư mục publish.

### 6.4 Tạo Website

1. Mở **Sites → Add Website**.
2. Đặt tên website, chọn Application Pool vừa tạo, và trỏ **Physical path** tới thư mục publish, ví dụ `C:\Sites\MocMarket`.
3. Cấu hình binding phù hợp: hostname/domain và port 80 cho HTTP hoặc port 443 cho HTTPS. Với domain công khai, gắn chứng chỉ TLS hợp lệ và ưu tiên HTTPS.
4. Đảm bảo identity của Application Pool có quyền truy cập SQL Server. Nếu dùng Windows Authentication tới SQL Server cục bộ, cấp quyền database cho identity tương ứng, ví dụ `IIS APPPOOL\MocMarketPool`; chỉ cấp quyền ứng dụng cần dùng. Nếu dùng SQL Authentication, bảo vệ connection string và mật khẩu như secret.
5. Thiết lập các biến môi trường `Cloudinary__CloudName`, `Cloudinary__ApiKey`, `Cloudinary__ApiSecret` và các biến `Smtp__...` cần thiết trên máy chủ hoặc theo cấu hình an toàn của môi trường hosting. Nếu database chưa có tài khoản quản lý, đặt thêm `BootstrapAdmin__Password`. Sau khi đổi biến, recycle Application Pool/khởi động lại website để ứng dụng nạp cấu hình mới.

Các biến `$env:...` được đặt trong cửa sổ PowerShell không tự áp dụng cho IIS. Không lưu secrets trực tiếp trong source code hoặc kho Git.

### 6.5 Mở firewall

- Cho phép inbound TCP 80 nếu website dùng HTTP.
- Cho phép inbound TCP 443 nếu website dùng HTTPS.
- Mở cùng các port trên Windows Defender Firewall và firewall/security group của nhà cung cấp VPS nếu có.
- Không mở port SQL Server ra Internet nếu không cần; giới hạn truy cập database theo mạng và firewall.

## 7. Kiểm tra sau khi chạy/deploy

1. Mở trình duyệt tới URL `https://localhost:<port>` (cục bộ) hoặc `https://ten-mien-cua-ban` (VPS).
2. Kiểm tra trang chủ/thực đơn hiển thị và dữ liệu mẫu được tải từ database.
3. Đăng nhập bằng tài khoản quản lý đã khởi tạo và thử các chức năng quản trị phù hợp.
4. Nếu có lỗi, kiểm tra chuỗi kết nối, quyền của Application Pool tới SQL Server, các biến Cloudinary bắt buộc, log của ứng dụng và Windows Event Viewer.

## 8. Validate dữ liệu phía client (Yêu cầu Y2)

### 8.1 Khai báo Data Annotation trên ViewModel

Data Annotation mô tả các điều kiện dữ liệu. ASP.NET Core dùng chúng để tạo metadata/thuộc tính `data-val-*` cho HTML và cũng kiểm tra lại dữ liệu trên server. Ví dụ bên dưới minh họa ViewModel thêm đồ uống. Trong mã dự án, ViewModel tương ứng có tên `ProductFormViewModel` trong `Models/ViewModels.cs`:

```csharp
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

public class DrinkCreateViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập tên đồ uống.")]
    [StringLength(140, ErrorMessage = "Tên không được vượt quá 140 ký tự.")]
    [Display(Name = "Tên đồ uống")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng chọn loại đồ uống.")]
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn loại đồ uống.")]
    [Display(Name = "Loại đồ uống")]
    public int CategoryId { get; set; }

    [Range(typeof(decimal), "0.01", "999999999",
        ErrorMessage = "Giá phải từ 0,01 đến 999.999.999.")]
    [Display(Name = "Giá bán")]
    public decimal Price { get; set; }

    [Range(0, 1000000, ErrorMessage = "Tồn kho phải từ 0 đến 1.000.000.")]
    [Display(Name = "Tồn kho")]
    public int Stock { get; set; }

    [StringLength(500, ErrorMessage = "Mô tả không được vượt quá 500 ký tự.")]
    [Display(Name = "Mô tả")]
    public string? Description { get; set; }

    [Display(Name = "Ảnh đồ uống")]
    public IFormFile? ImageFile { get; set; }
}
```

`[Required]` bắt buộc nhập giá trị; `[StringLength]` giới hạn độ dài chuỗi; `[Range]` giới hạn giá trị số; `[Display]` cung cấp nhãn thân thiện. Đối với `CategoryId` kiểu `int`, `[Range(1, ...)]` loại giá trị mặc định `0` khi chưa chọn danh mục.

Trong dự án, hãy tiếp tục dùng `ProductFormViewModel` thay vì tạo thêm lớp trùng lặp. ViewModel này đã có các rule tương ứng cho tên, danh mục, giá và mô tả. (Lưu ý: phiên bản hiện tại của dự án không quản lý tồn kho; trường `Stock` ở ví dụ minh họa phía trên chỉ để giải thích cách dùng `[Range]`.)

### 8.2 Form Razor và vị trí hiển thị lỗi

Ví dụ view thêm sản phẩm. `Categories` cần được Controller nạp lại khi hiển thị form, kể cả khi dữ liệu không hợp lệ:

```cshtml
@model DuanNet.Models.ProductFormViewModel

<form asp-controller="Products" asp-action="Create"
      method="post" enctype="multipart/form-data">
    <div asp-validation-summary="ModelOnly" class="text-danger"></div>

    <div class="mb-3">
        <label asp-for="Name" class="form-label"></label>
        <input asp-for="Name" class="form-control" />
        <span asp-validation-for="Name" class="text-danger"></span>
    </div>

    <div class="mb-3">
        <label asp-for="CategoryId" class="form-label"></label>
        <select asp-for="CategoryId" class="form-select">
            <option value="">-- Chọn loại đồ uống --</option>
            @foreach (var category in Model.Categories)
            {
                <option value="@category.CategoryId">@category.Name</option>
            }
        </select>
        <span asp-validation-for="CategoryId" class="text-danger"></span>
    </div>

    <div class="mb-3">
        <label asp-for="Price" class="form-label"></label>
        <input asp-for="Price" type="number" min="0.01" step="0.01"
               class="form-control" />
        <span asp-validation-for="Price" class="text-danger"></span>
    </div>

    <div class="mb-3">
        <label asp-for="Stock" class="form-label"></label>
        <input asp-for="Stock" type="number" min="0" step="1"
               class="form-control" />
        <span asp-validation-for="Stock" class="text-danger"></span>
    </div>

    <div class="mb-3">
        <label asp-for="Description" class="form-label"></label>
        <textarea asp-for="Description" class="form-control"></textarea>
        <span asp-validation-for="Description" class="text-danger"></span>
    </div>

    <div class="mb-3">
        <label asp-for="ImageFile" class="form-label"></label>
        <input asp-for="ImageFile" type="file" class="form-control"
               accept=".jpg,.jpeg,.png,.webp" />
        <span asp-validation-for="ImageFile" class="text-danger"></span>
    </div>

    <button type="submit" class="btn btn-primary">Lưu đồ uống</button>
</form>

@section Scripts {
    <partial name="_ValidationScriptsPartial" />
}
```

Form `POST` dùng Form Tag Helper nên ASP.NET Core tự thêm anti-forgery token. Ở Controller, vẫn phải kiểm tra `ModelState.IsValid`; nếu không hợp lệ, trả lại view và nạp lại danh sách danh mục. Mã dự án đã thực hiện bước này trong action `ProductsController.Create`.

Các class `form-control`, `form-select`, `btn` và `text-danger` trong ví dụ là class trình bày Bootstrap. Chúng không quyết định việc validate; dự án Mộc Market đang dùng stylesheet tùy chỉnh trong `wwwroot/css/site.css`, nên có thể thay class theo giao diện hiện tại.

### 8.3 Cách jQuery Validation hoạt động

Các Tag Helper như `asp-for` đọc annotation trên ViewModel và sinh thuộc tính HTML như `data-val="true"`, `data-val-required`, `data-val-range` và `data-val-length`. Khi trình duyệt tải trang:

1. jQuery được nạp trước `jquery.validate`.
2. `jquery.validate.unobtrusive` đọc các thuộc tính `data-val-*` và cấu hình rule cho form.
3. Khi người dùng rời khỏi trường, thay đổi giá trị hoặc submit, plugin kiểm tra rule trên trình duyệt. Nếu sai, thông báo được hiển thị trong `span asp-validation-for` tương ứng và form không được gửi lên server.

Đây là kiểm tra phía client để phản hồi nhanh; không nên hiểu là mọi rule đều chạy ngay sau từng phím gõ. JavaScript có thể bị tắt hoặc request có thể được gửi thủ công, vì vậy kiểm tra `ModelState.IsValid` phía server vẫn bắt buộc.

`Views/Shared/_ValidationScriptsPartial.cshtml` phải nạp đúng thứ tự:

```cshtml
<script src="~/lib/jquery/dist/jquery.min.js"></script>
<script src="~/lib/jquery-validation/dist/jquery.validate.min.js"></script>
<script src="~/lib/jquery-validation-unobtrusive/dist/jquery.validate.unobtrusive.min.js"></script>
```

Nếu không có jQuery nền được nạp trước hai plugin validation, client-side validation sẽ không khởi tạo đúng. Các thư viện này hiện đã có trong `wwwroot/lib`.
