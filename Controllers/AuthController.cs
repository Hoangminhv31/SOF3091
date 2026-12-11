using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Net;
using System.Net.Mail;
using DuanNet.Data;
using DuanNet.Models;
using DuanNet.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace DuanNet.Controllers;

public class AuthController(SignInService signInService, StoreDbContext db, IPasswordHasher<StaffUser> passwordHasher, IConfiguration configuration, ILogger<AuthController> logger) : Controller
{
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Dashboard");
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [AllowAnonymous, HttpGet]
    public IActionResult ForgotPassword() => View(new ForgotPasswordViewModel());

    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("password-reset")]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model, CancellationToken ct)
    {
        model.Email = model.Email?.Trim().ToLowerInvariant() ?? "";
        if (!ModelState.IsValid) return View(model);
        var user = await db.StaffUsers.SingleOrDefaultAsync(x => x.Email == model.Email && x.IsActive, ct);
        if (user is not null)
        {
            var host = configuration["Smtp:Host"];
            var from = configuration["Smtp:From"];
            if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(from))
            {
                logger.LogError("Password reset was requested but SMTP is not configured.");
                TempData["Error"] = "Chức năng gửi mã đặt lại mật khẩu chưa dùng được vì cửa hàng chưa cấu hình SMTP. Hãy cấu hình mục Smtp trong appsettings hoặc biến môi trường rồi thử lại.";
                return RedirectToAction(nameof(ForgotPassword));
            }
            else
            {
                var now = DateTime.UtcNow;
                await db.PasswordResetTokens
                    .Where(x => x.StaffUserId == user.StaffUserId && x.UsedAt == null)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.UsedAt, now), ct);
                var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
                var token = new PasswordResetToken { StaffUserId = user.StaffUserId, TokenHash = HashToken(code), ExpiresAt = now.AddMinutes(10) };
                db.PasswordResetTokens.Add(token);
                await db.SaveChangesAsync(ct);
                try
                {
                    using var message = new MailMessage(from, user.Email!) { Subject = "Mã đặt lại mật khẩu · Mộc Market", Body = $"Mã xác nhận của bạn là {code}. Mã có hiệu lực trong 10 phút. Nếu bạn không yêu cầu, hãy bỏ qua email này." };
                    using var client = new SmtpClient(host, configuration.GetValue<int?>("Smtp:Port") ?? 587)
                    {
                        EnableSsl = configuration.GetValue("Smtp:EnableSsl", true),
                        DeliveryMethod = SmtpDeliveryMethod.Network
                    };
                    var smtpUser = configuration["Smtp:UserName"];
                    if (!string.IsNullOrWhiteSpace(smtpUser)) client.Credentials = new NetworkCredential(smtpUser, configuration["Smtp:Password"]);
                    await client.SendMailAsync(message, ct);
                }
                catch (Exception ex) when (ex is SmtpException or InvalidOperationException)
                {
                    logger.LogError(ex, "Could not send password reset email.");
                    db.PasswordResetTokens.Remove(token);
                    await db.SaveChangesAsync(ct);
                }
            }
        }
        TempData["Success"] = "Nếu email thuộc một tài khoản đang hoạt động, mã xác nhận đã được gửi.";
        return RedirectToAction(nameof(ResetPassword), new { email = model.Email });
    }

    [AllowAnonymous, HttpGet]
    public IActionResult ResetPassword(string? email) => View(new ResetPasswordViewModel { Email = email?.Trim().ToLowerInvariant() ?? "" });

    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("password-reset")]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model, CancellationToken ct)
    {
        model.Email = model.Email?.Trim().ToLowerInvariant() ?? "";
        if (!ModelState.IsValid) return View(model);
        var user = await db.StaffUsers.SingleOrDefaultAsync(x => x.Email == model.Email && x.IsActive, ct);
        var token = user is null ? null : await db.PasswordResetTokens
            .Where(x => x.StaffUserId == user.StaffUserId && x.UsedAt == null && x.ExpiresAt > DateTime.UtcNow && x.AttemptCount < 5)
            .OrderByDescending(x => x.ExpiresAt).FirstOrDefaultAsync(ct);
        if (user is null || token is null)
        {
            ModelState.AddModelError(string.Empty, "Mã không đúng, đã hết hạn hoặc bạn cần yêu cầu mã mới.");
            return View(model);
        }
        if (!CryptographicOperations.FixedTimeEquals(Convert.FromHexString(token.TokenHash), Convert.FromHexString(HashToken(model.Code))))
        {
            token.AttemptCount++;
            await db.SaveChangesAsync(ct);
            ModelState.AddModelError(nameof(model.Code), "Mã xác nhận không đúng.");
            return View(model);
        }
        token.UsedAt = DateTime.UtcNow;
        user.PasswordHash = passwordHasher.HashPassword(user, model.NewPassword);
        await db.SaveChangesAsync(ct);
        TempData["Success"] = "Đã đặt lại mật khẩu. Bạn có thể đăng nhập bằng mật khẩu mới.";
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(model);
        var userName = model.UserName.Trim();
        var account = await signInService.AuthenticateAsync(userName, model.Password, cancellationToken);
        if (account is null)
        {
            var status = await db.StaffUsers.AsNoTracking().Where(x => x.UserName == userName)
                .Select(x => new { x.ApprovalStatus, x.IsActive }).SingleOrDefaultAsync(cancellationToken);
            ModelState.AddModelError(string.Empty, status?.ApprovalStatus == "Pending"
                ? "Tài khoản đang chờ quản lý duyệt. Bạn có thể đăng nhập sau khi được duyệt."
                : status?.ApprovalStatus == "Rejected" ? "Yêu cầu đăng ký đã bị từ chối. Vui lòng liên hệ quản lý."
                : "Tên đăng nhập hoặc mật khẩu không đúng, hoặc tài khoản đã bị khóa.");
            return View(model);
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, account.StaffUserId.ToString()),
            new(ClaimTypes.Name, account.FullName),
            new(ClaimTypes.Role, account.Role),
            new("username", account.UserName)
        };
        if (account.MustChangePassword) claims.Add(new Claim("must_change_password", "true"));
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)),
            new AuthenticationProperties { IsPersistent = false });

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl)) return Redirect(model.ReturnUrl);
        return RedirectToAction("Index", "Dashboard");
    }

    [AllowAnonymous, HttpGet]
    public IActionResult Register() => User.Identity?.IsAuthenticated == true
        ? RedirectToAction("Index", "Dashboard") : View(new EmployeeRegistrationViewModel());

    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(EmployeeRegistrationViewModel model, CancellationToken cancellationToken)
    {
        model.UserName = model.UserName?.Trim() ?? "";
        model.FullName = model.FullName?.Trim() ?? "";
        model.Email = model.Email?.Trim().ToLowerInvariant() ?? "";
        model.Phone = model.Phone?.Trim() ?? "";
        if (await db.StaffUsers.AnyAsync(x => x.UserName == model.UserName, cancellationToken))
            ModelState.AddModelError(nameof(model.UserName), "Tên đăng nhập đã được sử dụng.");
        if (await db.StaffUsers.AnyAsync(x => x.Email == model.Email, cancellationToken))
            ModelState.AddModelError(nameof(model.Email), "Email đã được sử dụng.");
        if (!ModelState.IsValid) return View(model);

        var account = new StaffUser
        {
            UserName = model.UserName, FullName = model.FullName, Phone = model.Phone, Email = model.Email,
            Role = "Staff", ApprovalStatus = "Pending", IsActive = true, CreatedAt = DateTime.UtcNow
        };
        account.PasswordHash = passwordHasher.HashPassword(account, model.Password);
        db.StaffUsers.Add(account);
        await db.SaveChangesAsync(cancellationToken);
        TempData["Success"] = "Đã gửi đăng ký. Bạn có thể đăng nhập sau khi quản lý duyệt tài khoản.";
        return RedirectToAction(nameof(Login));
    }

    [Authorize, HttpGet]
    public async Task<IActionResult> Profile(CancellationToken cancellationToken)
    {
        var id = CurrentUserId();
        var user = await db.StaffUsers.FindAsync([id], cancellationToken);
        if (user is null) return NotFound();
        return View(new ProfileViewModel { FullName = user.FullName, Phone = user.Phone ?? "", Email = user.Email ?? "", Address = user.Address });
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(ProfileViewModel model, CancellationToken cancellationToken)
    {
        model.FullName = model.FullName?.Trim() ?? "";
        model.Phone = model.Phone?.Trim() ?? "";
        model.Email = string.IsNullOrWhiteSpace(model.Email) ? null : model.Email.Trim().ToLowerInvariant();
        model.Address = model.Address?.Trim();
        var id = CurrentUserId();
        if (model.Email is not null && await db.StaffUsers.AnyAsync(x => x.Email == model.Email && x.StaffUserId != id, cancellationToken))
            ModelState.AddModelError(nameof(model.Email), "Email đã được tài khoản khác sử dụng.");
        if (!ModelState.IsValid) return View(model);
        var user = await db.StaffUsers.FindAsync([id], cancellationToken);
        if (user is null) return NotFound();
        user.FullName = model.FullName; user.Phone = model.Phone; user.Email = model.Email; user.Address = model.Address;
        await db.SaveChangesAsync(cancellationToken);
        await HttpContext.SignOutAsync();
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(new ClaimsIdentity(
        [new Claim(ClaimTypes.NameIdentifier, user.StaffUserId.ToString()), new Claim(ClaimTypes.Name, user.FullName), new Claim(ClaimTypes.Role, user.Role), new Claim("username", user.UserName)], CookieAuthenticationDefaults.AuthenticationScheme)));
        TempData["Success"] = "Đã cập nhật thông tin cá nhân.";
        return RedirectToAction(nameof(Profile));
    }

    [Authorize, HttpGet]
    public IActionResult ChangePassword()
    {
        ViewBag.RequiresPasswordChange = User.HasClaim("must_change_password", "true");
        return View(new ChangePasswordViewModel());
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model, CancellationToken cancellationToken)
    {
        ViewBag.RequiresPasswordChange = User.HasClaim("must_change_password", "true");
        if (!ModelState.IsValid) return View(model);
        var user = await db.StaffUsers.FindAsync([CurrentUserId()], cancellationToken);
        if (user is null) return NotFound();
        if (passwordHasher.VerifyHashedPassword(user, user.PasswordHash, model.CurrentPassword) == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError(nameof(model.CurrentPassword), "Mật khẩu hiện tại không đúng.");
            return View(model);
        }
        user.PasswordHash = passwordHasher.HashPassword(user, model.NewPassword);
        user.MustChangePassword = false;
        await db.SaveChangesAsync(cancellationToken);
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.StaffUserId.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Role, user.Role),
            new("username", user.UserName)
        };
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));
        TempData["Success"] = "Đã đổi mật khẩu.";
        return RedirectToAction(nameof(Profile));
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["Success"] = "Bạn đã đăng xuất thành công.";
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous] public IActionResult Denied() => View();
    private int CurrentUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private static string HashToken(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
