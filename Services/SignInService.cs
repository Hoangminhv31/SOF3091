using DuanNet.Data;
using DuanNet.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DuanNet.Services;

public class SignInService(StoreDbContext db, IPasswordHasher<StaffUser> passwordHasher)
{
    public async Task<StaffUser?> AuthenticateAsync(string userName, string password, CancellationToken cancellationToken = default)
    {
        var account = await db.StaffUsers.SingleOrDefaultAsync(x => x.UserName == userName, cancellationToken);
        if (account is null || !account.IsActive || account.ApprovalStatus != "Approved") return null;
        var result = passwordHasher.VerifyHashedPassword(account, account.PasswordHash, password);
        if (result == PasswordVerificationResult.Failed) return null;
        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            account.PasswordHash = passwordHasher.HashPassword(account, password);
            await db.SaveChangesAsync(cancellationToken);
        }
        return account;
    }
}

public static class BootstrapAdmin
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration)
    {
        var password = configuration["BootstrapAdmin:Password"];
        if (string.IsNullOrWhiteSpace(password)) return;
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StoreDbContext>();
        if (await db.StaffUsers.AnyAsync()) return;
        var email = configuration["BootstrapAdmin:Email"]?.Trim().ToLowerInvariant();
        var phone = configuration["BootstrapAdmin:Phone"]?.Trim();
        var account = new StaffUser
        {
            UserName = configuration["BootstrapAdmin:UserName"]?.Trim() is { Length: > 0 } userName ? userName : "admin",
            FullName = configuration["BootstrapAdmin:FullName"]?.Trim() is { Length: > 0 } fullName ? fullName : "Quản lý cửa hàng",
            Email = string.IsNullOrWhiteSpace(email) ? null : email,
            Phone = string.IsNullOrWhiteSpace(phone) ? null : phone,
            Role = "Admin", ApprovalStatus = "Approved", IsActive = true, CreatedAt = DateTime.UtcNow
        };
        account.PasswordHash = scope.ServiceProvider.GetRequiredService<IPasswordHasher<StaffUser>>().HashPassword(account, password);
        db.StaffUsers.Add(account);
        await db.SaveChangesAsync();
    }
}
