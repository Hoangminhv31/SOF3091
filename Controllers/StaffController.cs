using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using DuanNet.Data;
using DuanNet.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace DuanNet.Controllers;

[Authorize(Roles = "Admin")]
public class StaffController(StoreDbContext db, IPasswordHasher<StaffUser> passwordHasher) : Controller
{
    public async Task<IActionResult> Index(string? search, CancellationToken ct)
    {
        var q = db.StaffUsers.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search)) q = q.Where(x => x.FullName.Contains(search.Trim()) || x.UserName.Contains(search.Trim()) || (x.Email != null && x.Email.Contains(search.Trim())));
        ViewBag.Search = search;
        return View(await q.OrderBy(x => x.ApprovalStatus == "Pending" ? 0 : 1).ThenBy(x => x.FullName).ToListAsync(ct));
    }

    public IActionResult Create() => View(new StaffFormViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(StaffFormViewModel model, CancellationToken ct)
    {
        Normalize(model);
        if (string.IsNullOrWhiteSpace(model.Password) || model.Password.Length < 8 || !Regex.IsMatch(model.Password, @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).+$"))
            ModelState.AddModelError(nameof(model.Password), "Mật khẩu phải có ít nhất 8 ký tự, chữ hoa, chữ thường và số.");
        try { await ValidateUniqueAsync(model, 0, ct); }
        catch (SqlException ex) when (ex.Number == 207)
        {
            ModelState.AddModelError(string.Empty, "Cơ sở dữ liệu chưa có đủ cột tài khoản mới. Hãy chạy lại Database/01_CreateStore.sql trong SSMS rồi thử lại.");
            return View(model);
        }
        if (!ModelState.IsValid) return View(model);
        var user = new StaffUser { UserName = model.UserName, FullName = model.FullName, Phone = model.Phone, Email = model.Email, Address = model.Address, Role = model.Role, ApprovalStatus = "Approved", IsActive = true, CreatedAt = DateTime.UtcNow };
        user.PasswordHash = passwordHasher.HashPassword(user, model.Password!);
        db.StaffUsers.Add(user);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(string.Empty, "Không thêm được tài khoản. Hãy kiểm tra tên đăng nhập/email đã tồn tại và chạy bản SQL mới nhất nếu cơ sở dữ liệu chưa có cột Email.");
            return View(model);
        }
        TempData["Success"] = "Đã tạo tài khoản.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var u = await db.StaffUsers.FindAsync([id], ct);
        return u is null ? NotFound() : View(new StaffFormViewModel { StaffUserId = u.StaffUserId, UserName = u.UserName, FullName = u.FullName, Phone = u.Phone ?? "", Email = u.Email ?? "", Address = u.Address, Role = u.Role });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, StaffFormViewModel model, CancellationToken ct)
    {
        if (id != model.StaffUserId) return BadRequest();
        Normalize(model);
        if (!string.IsNullOrWhiteSpace(model.Password) && (model.Password.Length < 8 || !Regex.IsMatch(model.Password, @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).+$")))
            ModelState.AddModelError(nameof(model.Password), "Mật khẩu mới phải có ít nhất 8 ký tự, chữ hoa, chữ thường và số.");
        await ValidateUniqueAsync(model, id, ct);
        if (!ModelState.IsValid) return View(model);
        var u = await db.StaffUsers.FindAsync([id], ct);
        if (u is null) return NotFound();
        if (id == CurrentUserId() && model.Role != "Admin") { ModelState.AddModelError(nameof(model.Role), "Bạn không thể tự bỏ quyền quản lý của mình."); return View(model); }
        if (u.Role == "Admin" && u.IsActive && model.Role != "Admin"
            && await db.StaffUsers.CountAsync(x => x.Role == "Admin" && x.IsActive, ct) <= 1)
        {
            ModelState.AddModelError(nameof(model.Role), "Không thể hạ quyền quản lý cuối cùng đang hoạt động.");
            return View(model);
        }
        u.UserName = model.UserName; u.FullName = model.FullName; u.Phone = model.Phone; u.Email = model.Email; u.Address = model.Address; u.Role = model.Role;
        if (!string.IsNullOrWhiteSpace(model.Password)) u.PasswordHash = passwordHasher.HashPassword(u, model.Password);
        await db.SaveChangesAsync(ct);
        TempData["Success"] = "Đã cập nhật tài khoản.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id, CancellationToken ct)
    {
        var u = await db.StaffUsers.FindAsync([id], ct);
        if (u is null || u.Role != "Staff" || u.ApprovalStatus != "Pending") return NotFound();
        u.ApprovalStatus = "Approved"; u.IsActive = true; await db.SaveChangesAsync(ct);
        TempData["Success"] = $"Đã duyệt nhân viên {u.FullName}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, CancellationToken ct)
    {
        var u = await db.StaffUsers.FindAsync([id], ct);
        if (u is null || u.Role != "Staff" || u.ApprovalStatus != "Pending") return NotFound();
        u.ApprovalStatus = "Rejected"; u.IsActive = false; await db.SaveChangesAsync(ct);
        TempData["Success"] = "Đã từ chối yêu cầu đăng ký.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetTemporaryPassword(int id, CancellationToken ct)
    {
        var user = await db.StaffUsers.SingleOrDefaultAsync(x => x.StaffUserId == id, ct);
        if (user is null || user.Role != "Staff" || user.ApprovalStatus != "Approved" || !user.IsActive)
            return NotFound();

        var temporaryPassword = CreateTemporaryPassword();
        user.PasswordHash = passwordHasher.HashPassword(user, temporaryPassword);
        user.MustChangePassword = true;
        var now = DateTime.UtcNow;
        await db.PasswordResetTokens
            .Where(x => x.StaffUserId == user.StaffUserId && x.UsedAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.UsedAt, now), ct);
        await db.SaveChangesAsync(ct);

        Response.Headers.CacheControl = "no-store, no-cache";
        Response.Headers.Pragma = "no-cache";
        return View("TemporaryPassword", new TemporaryPasswordViewModel
        {
            FullName = user.FullName,
            UserName = user.UserName,
            TemporaryPassword = temporaryPassword
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id, CancellationToken ct)
    {
        if (id == CurrentUserId()) { TempData["Error"] = "Không thể khóa tài khoản đang đăng nhập."; return RedirectToAction(nameof(Index)); }
        var u = await db.StaffUsers.FindAsync([id], ct);
        if (u is null || u.ApprovalStatus != "Approved") return NotFound();
        if (u.Role == "Admin" && u.IsActive && await db.StaffUsers.CountAsync(x => x.Role == "Admin" && x.IsActive, ct) <= 1)
        {
            TempData["Error"] = "Không thể khóa quản lý cuối cùng đang hoạt động.";
            return RedirectToAction(nameof(Index));
        }
        u.IsActive = !u.IsActive; await db.SaveChangesAsync(ct);
        TempData["Success"] = u.IsActive ? "Đã mở khóa tài khoản." : "Đã khóa tài khoản.";
        return RedirectToAction(nameof(Index));
    }

    private async Task ValidateUniqueAsync(StaffFormViewModel model, int exceptId, CancellationToken ct)
    {
        if (model.Role is not ("Admin" or "Staff")) ModelState.AddModelError(nameof(model.Role), "Vai trò không hợp lệ.");
        if (await db.StaffUsers.AnyAsync(x => x.UserName == model.UserName && x.StaffUserId != exceptId, ct)) ModelState.AddModelError(nameof(model.UserName), "Tên đăng nhập đã được sử dụng.");
        if (!string.IsNullOrWhiteSpace(model.Email) && await db.StaffUsers.AnyAsync(x => x.Email == model.Email && x.StaffUserId != exceptId, ct)) ModelState.AddModelError(nameof(model.Email), "Email đã được sử dụng.");
    }
    private static void Normalize(StaffFormViewModel m) { m.UserName = m.UserName?.Trim() ?? ""; m.FullName = m.FullName?.Trim() ?? ""; m.Email = string.IsNullOrWhiteSpace(m.Email) ? null : m.Email.Trim().ToLowerInvariant(); m.Phone = m.Phone?.Trim() ?? ""; m.Address = m.Address?.Trim(); }
    private int CurrentUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private static string CreateTemporaryPassword()
    {
        const string upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
        const string lower = "abcdefghijkmnopqrstuvwxyz";
        const string digits = "23456789";
        var chars = new char[16];
        for (var i = 0; i < 5; i++) chars[i] = upper[RandomNumberGenerator.GetInt32(upper.Length)];
        for (var i = 5; i < 10; i++) chars[i] = lower[RandomNumberGenerator.GetInt32(lower.Length)];
        for (var i = 10; i < chars.Length; i++) chars[i] = digits[RandomNumberGenerator.GetInt32(digits.Length)];
        for (var i = chars.Length - 1; i > 0; i--)
        {
            var j = RandomNumberGenerator.GetInt32(i + 1);
            (chars[i], chars[j]) = (chars[j], chars[i]);
        }
        return new string(chars);
    }
}
