using System.ComponentModel.DataAnnotations;
using DuanNet.Models;

namespace DuanNet.Tests.Unit;

[TestFixture]
public class ViewModelValidationTests
{
    private static List<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }

    private static EmployeeRegistrationViewModel ValidRegistration() => new()
    {
        FullName = "Nguyễn Văn An",
        UserName = "nguyenan",
        Password = "Matkhau123",
        ConfirmPassword = "Matkhau123",
        Phone = "0901234567",
        Email = "an@example.com"
    };

    // ---- Đăng ký nhân viên ----
    [Test, Description("Đăng ký nhân viên với dữ liệu hợp lệ → không có lỗi")]
    public void Registration_Valid_HasNoErrors() =>
        Assert.That(Validate(ValidRegistration()), Is.Empty);

    [TestCase("abcdefgh", Description = "thiếu chữ hoa và số")]
    [TestCase("ABCDEFGH1", Description = "thiếu chữ thường")]
    [TestCase("Abcdefgh", Description = "thiếu chữ số")]
    [TestCase("Ab1", Description = "quá ngắn (< 8 ký tự)")]
    [Description("Mật khẩu yếu phải bị từ chối")]
    public void Registration_WeakPassword_IsRejected(string password)
    {
        var model = ValidRegistration();
        model.Password = password;
        model.ConfirmPassword = password;
        Assert.That(Validate(model), Is.Not.Empty);
    }

    [Test, Description("Nhập lại mật khẩu không khớp → lỗi")]
    public void Registration_ConfirmPasswordMismatch_IsRejected()
    {
        var model = ValidRegistration();
        model.ConfirmPassword = "KhacMatKhau1";
        Assert.That(Validate(model).SelectMany(r => r.MemberNames), Does.Contain(nameof(model.ConfirmPassword)));
    }

    [Test, Description("Tên đăng nhập dưới 3 ký tự → lỗi")]
    public void Registration_ShortUserName_IsRejected()
    {
        var model = ValidRegistration();
        model.UserName = "ab";
        Assert.That(Validate(model).SelectMany(r => r.MemberNames), Does.Contain(nameof(model.UserName)));
    }

    [Test, Description("Số điện thoại chứa chữ cái → lỗi")]
    public void Registration_InvalidPhone_IsRejected()
    {
        var model = ValidRegistration();
        model.Phone = "abc-xyz";
        Assert.That(Validate(model).SelectMany(r => r.MemberNames), Does.Contain(nameof(model.Phone)));
    }

    [Test, Description("Email sai định dạng → lỗi")]
    public void Registration_InvalidEmail_IsRejected()
    {
        var model = ValidRegistration();
        model.Email = "khong-phai-email";
        Assert.That(Validate(model).SelectMany(r => r.MemberNames), Does.Contain(nameof(model.Email)));
    }

    // ---- Đăng nhập / tra cứu ----
    [Test, Description("Đăng nhập để trống tên và mật khẩu → 2 lỗi bắt buộc")]
    public void Login_EmptyFields_AreRequired()
    {
        var members = Validate(new LoginViewModel()).SelectMany(r => r.MemberNames).ToList();
        Assert.That(members, Does.Contain("UserName").And.Contain("Password"));
    }

    [Test, Description("Tra cứu đơn thiếu mã đơn / số điện thoại → lỗi")]
    public void OrderLookup_EmptyFields_AreRequired()
    {
        var members = Validate(new OrderLookupViewModel()).SelectMany(r => r.MemberNames).ToList();
        Assert.That(members, Does.Contain("OrderCode").And.Contain("Phone"));
    }

    // ---- Đặt hàng ----
    private static OrderSubmissionViewModel ValidOrder() => new()
    {
        CustomerName = "Minh Anh",
        Phone = "0901234567",
        FulfillmentType = "Pickup",
        PaymentMethod = "Cash",
        CartJson = "[{\"ProductId\":1,\"Quantity\":2}]"
    };

    [Test, Description("Đơn hàng hợp lệ → không có lỗi")]
    public void Order_Valid_HasNoErrors() => Assert.That(Validate(ValidOrder()), Is.Empty);

    [TestCase(0)]
    [TestCase(201)]
    [Description("Số bàn ngoài khoảng 1–200 → lỗi")]
    public void Order_TableNumberOutOfRange_IsRejected(int table)
    {
        var model = ValidOrder();
        model.TableNumber = table;
        Assert.That(Validate(model).SelectMany(r => r.MemberNames), Does.Contain(nameof(model.TableNumber)));
    }

    [Test, Description("Số bàn hợp lệ (1 và 200) được chấp nhận")]
    public void Order_TableNumberBoundaries_AreAccepted()
    {
        foreach (var table in new[] { 1, 200 })
        {
            var model = ValidOrder();
            model.TableNumber = table;
            Assert.That(Validate(model), Is.Empty, $"Bàn {table} phải hợp lệ");
        }
    }

    [Test, Description("Ghi chú dài hơn 500 ký tự → lỗi")]
    public void Order_NoteTooLong_IsRejected()
    {
        var model = ValidOrder();
        model.Note = new string('a', 501);
        Assert.That(Validate(model).SelectMany(r => r.MemberNames), Does.Contain(nameof(model.Note)));
    }

    // ---- Sản phẩm ----
    [Test, Description("Giá bán phải lớn hơn 0")]
    public void Product_ZeroPrice_IsRejected()
    {
        var model = new ProductFormViewModel { Name = "Cà phê", CategoryId = 1, Price = 0 };
        Assert.That(Validate(model).SelectMany(r => r.MemberNames), Does.Contain(nameof(model.Price)));
    }

    [Test, Description("Sản phẩm hợp lệ → không có lỗi")]
    public void Product_Valid_HasNoErrors()
    {
        var model = new ProductFormViewModel { Name = "Cà phê sữa", CategoryId = 1, Price = 25000 };
        Assert.That(Validate(model), Is.Empty);
    }

    // ---- Quên / đặt lại mật khẩu ----
    [TestCase("12345", Description = "5 chữ số")]
    [TestCase("12345a", Description = "có chữ cái")]
    [TestCase("1234567", Description = "7 chữ số")]
    [Description("Mã xác nhận phải đúng 6 chữ số")]
    public void ResetPassword_InvalidCode_IsRejected(string code)
    {
        var model = new ResetPasswordViewModel
        {
            Email = "an@example.com", Code = code, NewPassword = "Matkhau123", ConfirmPassword = "Matkhau123"
        };
        Assert.That(Validate(model).SelectMany(r => r.MemberNames), Does.Contain(nameof(model.Code)));
    }

    [Test, Description("Mã 6 chữ số hợp lệ → không có lỗi")]
    public void ResetPassword_ValidCode_HasNoErrors()
    {
        var model = new ResetPasswordViewModel
        {
            Email = "an@example.com", Code = "123456", NewPassword = "Matkhau123", ConfirmPassword = "Matkhau123"
        };
        Assert.That(Validate(model), Is.Empty);
    }

    // ---- Ca bán hàng ----
    [Test, Description("Tiền mặt đầu ca âm → lỗi")]
    public void ShiftStart_NegativeOpeningCash_IsRejected() =>
        Assert.That(Validate(new ShiftStartViewModel { OpeningCash = -1 }), Is.Not.Empty);
}
