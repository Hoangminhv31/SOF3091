using System.Security.Claims;
using DuanNet.Data;
using DuanNet.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace DuanNet.Controllers;

[Authorize(Roles = "Admin,Staff")]
public class ShiftsController(StoreDbContext db, ILogger<ShiftsController> logger) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var userId = CurrentUserId();
        var current = await db.SalesShifts.AsNoTracking().SingleOrDefaultAsync(x => x.StaffUserId == userId && x.ClosedAt == null, ct);
        decimal expectedCash = 0;
        if (current is not null)
        {
            var cashSales = await db.Orders.AsNoTracking().Where(x => x.ShiftId == current.ShiftId && x.Status != "Cancelled" && x.PaymentStatus == "Paid" && x.PaymentMethod == "Cash").Select(x => (decimal?)x.Total).SumAsync(ct) ?? 0;
            expectedCash = current.OpeningCash + cashSales;
        }
        ViewBag.CurrentShift = current;
        ViewBag.ExpectedCash = expectedCash;
        ViewBag.History = await db.SalesShifts.AsNoTracking().Include(x => x.StaffUser)
            .Where(x => User.IsInRole("Admin") || x.StaffUserId == userId).OrderByDescending(x => x.StartedAt).Take(50).ToListAsync(ct);
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Start(ShiftStartViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) { TempData["Error"] = "Số tiền đầu ca không hợp lệ."; return RedirectToAction(nameof(Index)); }
        var userId = CurrentUserId();
        if (await db.SalesShifts.AnyAsync(x => x.StaffUserId == userId && x.ClosedAt == null, ct))
        { TempData["Error"] = "Bạn đang có một ca chưa đóng."; return RedirectToAction(nameof(Index)); }
        db.SalesShifts.Add(new SalesShift { StaffUserId = userId, StartedAt = DateTime.UtcNow, OpeningCash = model.OpeningCash });
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            logger.LogInformation(ex, "A concurrent request already opened a shift for staff user {StaffUserId}.", userId);
            TempData["Error"] = "Ca làm việc đã được mở ở một yêu cầu khác.";
            return RedirectToAction(nameof(Index));
        }
        TempData["Success"] = "Đã mở ca làm việc.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Close(ShiftCloseViewModel model, CancellationToken ct)
    {
        var userId = CurrentUserId();
        var shift = await db.SalesShifts.SingleOrDefaultAsync(x => x.ShiftId == model.ShiftId && x.StaffUserId == userId && x.ClosedAt == null, ct);
        if (shift is null) return NotFound();
        if (!ModelState.IsValid) { TempData["Error"] = "Tiền kiểm đếm không hợp lệ."; return RedirectToAction(nameof(Index)); }
        var cashSales = await db.Orders.AsNoTracking().Where(x => x.ShiftId == shift.ShiftId && x.Status != "Cancelled" && x.PaymentStatus == "Paid" && x.PaymentMethod == "Cash").Select(x => (decimal?)x.Total).SumAsync(ct) ?? 0;
        shift.ExpectedCashAtClose = shift.OpeningCash + cashSales;
        shift.ClosedAt = DateTime.UtcNow; shift.CountedCash = model.CountedCash; shift.ClosingNote = model.ClosingNote?.Trim();
        await db.SaveChangesAsync(ct);
        TempData["Success"] = "Đã đóng ca. Hãy đối chiếu tiền kiểm đếm với tiền dự kiến.";
        return RedirectToAction(nameof(Index));
    }

    private int CurrentUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
