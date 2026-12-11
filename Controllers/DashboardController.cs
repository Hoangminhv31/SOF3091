using DuanNet.Data;
using DuanNet.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DuanNet.Controllers;

[Authorize]
public class DashboardController(StoreDbContext db) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var today = StoreClock.TodayStartUtc;
        var isAdmin = User.IsInRole("Admin");
        var ownId = int.TryParse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var parsedId) ? parsedId : 0;
        var orders = db.Orders.AsNoTracking().AsQueryable();
        if (!isAdmin) orders = orders.Where(x => x.StaffUserId == ownId || x.StaffUserId == null);
        var model = new DashboardViewModel
        {
            ProductCount = await db.Products.CountAsync(x => x.IsAvailable, cancellationToken),
            PendingOrderCount = await orders.CountAsync(x => x.Status == "Pending", cancellationToken),
            TodayOrderCount = await orders.CountAsync(x => x.CreatedAt >= today, cancellationToken),
            TodayRevenue = await orders.Where(x => (x.CompletedAt ?? x.CreatedAt) >= today && x.Status == "Completed")
                .Select(x => (decimal?)x.Total).SumAsync(cancellationToken) ?? 0,
            RecentOrders = await orders.OrderByDescending(x => x.CreatedAt)
                .Take(8).ToListAsync(cancellationToken),
            PendingStaffCount = User.IsInRole("Admin")
                ? await db.StaffUsers.CountAsync(x => x.Role == "Staff" && x.ApprovalStatus == "Pending" && x.IsActive, cancellationToken)
                : 0,
            PendingStaff = User.IsInRole("Admin")
                ? await db.StaffUsers.AsNoTracking()
                    .Where(x => x.Role == "Staff" && x.ApprovalStatus == "Pending" && x.IsActive)
                    .OrderBy(x => x.CreatedAt).Take(10).ToListAsync(cancellationToken)
                : []
        };
        return View(model);
    }
}
