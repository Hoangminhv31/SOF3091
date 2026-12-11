using DuanNet.Data;
using DuanNet.Models;
using DuanNet.Services;
using Microsoft.AspNetCore.Identity;

namespace DuanNet.Tests.Unit;

[TestFixture]
public class SignInServiceTests
{
    private const string Password = "MatKhau@123";
    private StoreDbContext _db = null!;
    private PasswordHasher<StaffUser> _hasher = null!;
    private SignInService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _db = TestDb.Create();
        _hasher = new PasswordHasher<StaffUser>();
        _service = new SignInService(_db, _hasher);
    }

    [TearDown]
    public void TearDown() => _db.Dispose();

    private StaffUser AddUser(string userName, bool active = true, string approval = "Approved")
    {
        var user = new StaffUser
        {
            UserName = userName,
            FullName = "Nhân viên " + userName,
            Role = "Staff",
            IsActive = active,
            ApprovalStatus = approval,
            CreatedAt = DateTime.UtcNow
        };
        user.PasswordHash = _hasher.HashPassword(user, Password);
        _db.StaffUsers.Add(user);
        _db.SaveChanges();
        return user;
    }

    [Test, Description("Đúng tên đăng nhập + mật khẩu → trả về tài khoản")]
    public async Task Authenticate_ValidCredentials_ReturnsUser()
    {
        AddUser("an");
        var result = await _service.AuthenticateAsync("an", Password);
        Assert.That(result?.UserName, Is.EqualTo("an"));
    }

    [Test, Description("Sai mật khẩu → null")]
    public async Task Authenticate_WrongPassword_ReturnsNull()
    {
        AddUser("an");
        Assert.That(await _service.AuthenticateAsync("an", "SaiMatKhau1"), Is.Null);
    }

    [Test, Description("Tên đăng nhập không tồn tại → null")]
    public async Task Authenticate_UnknownUser_ReturnsNull() =>
        Assert.That(await _service.AuthenticateAsync("khong-co", Password), Is.Null);

    [Test, Description("Tài khoản bị khoá (IsActive = false) → null dù đúng mật khẩu")]
    public async Task Authenticate_InactiveUser_ReturnsNull()
    {
        AddUser("an", active: false);
        Assert.That(await _service.AuthenticateAsync("an", Password), Is.Null);
    }

    [TestCase("Pending")]
    [TestCase("Rejected")]
    [Description("Tài khoản chưa được duyệt hoặc bị từ chối → không đăng nhập được")]
    public async Task Authenticate_NotApprovedUser_ReturnsNull(string approvalStatus)
    {
        AddUser("an", approval: approvalStatus);
        Assert.That(await _service.AuthenticateAsync("an", Password), Is.Null);
    }
}
