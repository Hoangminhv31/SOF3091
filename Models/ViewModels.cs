using System.ComponentModel.DataAnnotations;

namespace DuanNet.Models;

public class LoginViewModel
{
    [Required, StringLength(60)]
    [Display(Name = "Tên đăng nhập")]
    public string UserName { get; set; } = "";
    [Required, DataType(DataType.Password)]
    [Display(Name = "Mật khẩu")]
    public string Password { get; set; } = "";
    public string? ReturnUrl { get; set; }
}

public class ShopViewModel
{
    public IReadOnlyList<Product> Products { get; set; } = [];
    public IReadOnlyList<Category> Categories { get; set; } = [];
}

public class CartPageViewModel { public IReadOnlyList<Product> Products { get; set; } = []; }

public class CustomerLandingViewModel
{
    public int? TableNumber { get; set; }
}

public class OrderLookupViewModel
{
    [Required, StringLength(32), Display(Name = "Mã đơn hàng")]
    public string OrderCode { get; set; } = "";

    [Required, Phone, StringLength(30), Display(Name = "Số điện thoại")]
    public string Phone { get; set; } = "";

    public bool SearchCompleted { get; set; }
    public SalesOrder? Result { get; set; }
}

public class ShiftStartViewModel
{
    [Range(typeof(decimal), "0", "999999999")]
    public decimal OpeningCash { get; set; }
}

public class ShiftCloseViewModel
{
    [Range(1, int.MaxValue)]
    public int ShiftId { get; set; }

    [Range(typeof(decimal), "0", "999999999")]
    public decimal CountedCash { get; set; }

    [StringLength(300)]
    public string? ClosingNote { get; set; }
}

public class EmployeeRegistrationViewModel
{
    [Required, StringLength(120), Display(Name = "Họ tên")] public string FullName { get; set; } = "";
    [Required, StringLength(60, MinimumLength = 3), Display(Name = "Tên đăng nhập")] public string UserName { get; set; } = "";
    [Required, StringLength(100, MinimumLength = 8), DataType(DataType.Password)]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).+$", ErrorMessage = "Mật khẩu cần có chữ hoa, chữ thường và số.")]
    [Display(Name = "Mật khẩu")] public string Password { get; set; } = "";
    [Required, Compare(nameof(Password)), DataType(DataType.Password), Display(Name = "Nhập lại mật khẩu")] public string ConfirmPassword { get; set; } = "";
    [Required, Phone, StringLength(30), Display(Name = "Số điện thoại")] public string Phone { get; set; } = "";
    [EmailAddress, StringLength(254), Display(Name = "Email")] public string? Email { get; set; }
}

public class ProfileViewModel
{
    [Required, StringLength(120), Display(Name = "Họ tên")] public string FullName { get; set; } = "";
    [Required, Phone, StringLength(30), Display(Name = "Số điện thoại")] public string Phone { get; set; } = "";
    [EmailAddress, StringLength(254), Display(Name = "Email")] public string? Email { get; set; }
    [StringLength(250), Display(Name = "Địa chỉ")] public string? Address { get; set; }
}

public class ChangePasswordViewModel
{
    [Required, DataType(DataType.Password), Display(Name = "Mật khẩu hiện tại")] public string CurrentPassword { get; set; } = "";
    [Required, StringLength(100, MinimumLength = 8), DataType(DataType.Password)]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).+$", ErrorMessage = "Mật khẩu cần có chữ hoa, chữ thường và số.")]
    [Display(Name = "Mật khẩu mới")] public string NewPassword { get; set; } = "";
    [Required, Compare(nameof(NewPassword)), DataType(DataType.Password), Display(Name = "Nhập lại mật khẩu mới")] public string ConfirmPassword { get; set; } = "";
}

public class ForgotPasswordViewModel
{
    [Required, EmailAddress, StringLength(254), Display(Name = "Email tài khoản")]
    public string Email { get; set; } = "";
}

public class ResetPasswordViewModel
{
    [Required, EmailAddress, StringLength(254)] public string Email { get; set; } = "";
    [Required, StringLength(6, MinimumLength = 6), RegularExpression("^[0-9]{6}$", ErrorMessage = "Mã xác nhận gồm 6 chữ số."), Display(Name = "Mã xác nhận")]
    public string Code { get; set; } = "";
    [Required, StringLength(100, MinimumLength = 8), DataType(DataType.Password)]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).+$", ErrorMessage = "Mật khẩu cần có chữ hoa, chữ thường và số.")]
    [Display(Name = "Mật khẩu mới")] public string NewPassword { get; set; } = "";
    [Required, Compare(nameof(NewPassword)), DataType(DataType.Password), Display(Name = "Nhập lại mật khẩu mới")] public string ConfirmPassword { get; set; } = "";
}

public class OrderSubmissionViewModel
{
    [Required, StringLength(120), Display(Name = "Tên của bạn")] public string CustomerName { get; set; } = "";
    [Required, Phone, StringLength(30), Display(Name = "Số điện thoại")] public string Phone { get; set; } = "";
    [StringLength(500), Display(Name = "Ghi chú")] public string? Note { get; set; }
    [Required, StringLength(20)] public string FulfillmentType { get; set; } = "Pickup";
    [StringLength(100)] public string? City { get; set; }
    [StringLength(300)] public string? DeliveryAddress { get; set; }
    [Range(1, 200)] public int? TableNumber { get; set; }
    [Required, StringLength(20)] public string PaymentMethod { get; set; } = "Cash";
    [Required] public string CartJson { get; set; } = "[]";
}

public class CartLineInput { public int ProductId { get; set; } public int Quantity { get; set; } }

public class ProductFormViewModel
{
    public int ProductId { get; set; }
    [Required, StringLength(140), Display(Name = "Tên sản phẩm")] public string Name { get; set; } = "";
    [Required, Range(1, int.MaxValue), Display(Name = "Danh mục")] public int CategoryId { get; set; }
    [StringLength(500), Display(Name = "Mô tả")] public string? Description { get; set; }
    [Range(typeof(decimal), "0.01", "999999999"), Display(Name = "Giá bán")] public decimal Price { get; set; }
    [StringLength(500), Display(Name = "Đường dẫn ảnh")] public string? ImageUrl { get; set; }
    public IFormFile? ImageFile { get; set; }
    [Display(Name = "Đang bán")] public bool IsAvailable { get; set; } = true;
    public IReadOnlyList<Category> Categories { get; set; } = [];
}

public class CategoryFormViewModel
{
    public int CategoryId { get; set; }
    [Required, StringLength(80), Display(Name = "Tên danh mục")] public string Name { get; set; } = "";
    [StringLength(300), Display(Name = "Mô tả")] public string? Description { get; set; }
    [Display(Name = "Đang hiển thị")] public bool IsActive { get; set; } = true;
}

public class StaffFormViewModel
{
    public int StaffUserId { get; set; }
    [Required, StringLength(60, MinimumLength = 3), Display(Name = "Tên đăng nhập")] public string UserName { get; set; } = "";
    [Required, StringLength(120), Display(Name = "Họ tên")] public string FullName { get; set; } = "";
    [Required, Phone, StringLength(30), Display(Name = "Số điện thoại")] public string Phone { get; set; } = "";
    [EmailAddress, StringLength(254), Display(Name = "Email")] public string? Email { get; set; }
    [StringLength(250), Display(Name = "Địa chỉ")] public string? Address { get; set; }
    [StringLength(100, MinimumLength = 8), DataType(DataType.Password), Display(Name = "Mật khẩu (ít nhất 8 ký tự)")] public string? Password { get; set; }
    [Required, RegularExpression("Admin|Staff", ErrorMessage = "Vai trò không hợp lệ."), Display(Name = "Vai trò")] public string Role { get; set; } = "Staff";
}

public class TemporaryPasswordViewModel
{
    public string FullName { get; set; } = "";
    public string UserName { get; set; } = "";
    public string TemporaryPassword { get; set; } = "";
}

public class PosViewModel
{
    public IReadOnlyList<Product> Products { get; set; } = [];
}

public class SalesOrderEditViewModel
{
    public int OrderId { get; set; }
    public string OrderCode { get; set; } = "";
    [Required, StringLength(120), Display(Name = "Tên khách hàng")] public string CustomerName { get; set; } = "Khách tại quầy";
    [Required, Phone, StringLength(30), Display(Name = "Số điện thoại")] public string Phone { get; set; } = "0000000000";
    [StringLength(500), Display(Name = "Ghi chú")] public string? Note { get; set; }
    [Required] public string LinesJson { get; set; } = "[]";
    public IReadOnlyList<Product> Products { get; set; } = [];
}

public class DashboardViewModel
{
    public int ProductCount { get; set; }
    public int PendingOrderCount { get; set; }
    public int TodayOrderCount { get; set; }
    public decimal TodayRevenue { get; set; }
    public IReadOnlyList<SalesOrder> RecentOrders { get; set; } = [];
    public IReadOnlyList<StaffUser> PendingStaff { get; set; } = [];
    public int PendingStaffCount { get; set; }
}

public class ReportRowViewModel
{
    public string Label { get; set; } = "";
    public int OrderCount { get; set; }
    public int Quantity { get; set; }
    public decimal Revenue { get; set; }
}

public class ReportViewModel
{
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public string GroupBy { get; set; } = "day";
    public decimal TotalRevenue { get; set; }
    public int OrderCount { get; set; }
    public IReadOnlyList<ReportRowViewModel> Rows { get; set; } = [];
}
