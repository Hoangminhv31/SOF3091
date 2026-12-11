using DuanNet.Data;
using DuanNet.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DuanNet.Controllers;

[Authorize(Roles = "Admin")]
public class CategoriesController(StoreDbContext db) : Controller
{
    public async Task<IActionResult> Index(string? search, CancellationToken ct)
    {
        var query = db.Categories.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(x => x.Name.Contains(search.Trim()));
        ViewBag.Search = search;
        return View(await query.OrderBy(x => x.Name).ToListAsync(ct));
    }

    public IActionResult Create() => View(new CategoryFormViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CategoryFormViewModel model, CancellationToken ct)
    {
        model.Name = model.Name?.Trim() ?? "";
        if (await db.Categories.AnyAsync(x => x.Name == model.Name, ct)) ModelState.AddModelError(nameof(model.Name), "Tên danh mục đã tồn tại.");
        if (!ModelState.IsValid) return View(model);
        db.Categories.Add(new Category { Name = model.Name, Description = model.Description?.Trim(), IsActive = model.IsActive });
        await db.SaveChangesAsync(ct);
        TempData["Success"] = "Đã thêm danh mục.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var c = await db.Categories.FindAsync([id], ct);
        return c is null ? NotFound() : View(new CategoryFormViewModel { CategoryId = c.CategoryId, Name = c.Name, Description = c.Description, IsActive = c.IsActive });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CategoryFormViewModel model, CancellationToken ct)
    {
        if (id != model.CategoryId) return BadRequest();
        model.Name = model.Name?.Trim() ?? "";
        if (await db.Categories.AnyAsync(x => x.Name == model.Name && x.CategoryId != id, ct)) ModelState.AddModelError(nameof(model.Name), "Tên danh mục đã tồn tại.");
        if (!ModelState.IsValid) return View(model);
        var c = await db.Categories.FindAsync([id], ct);
        if (c is null) return NotFound();
        c.Name = model.Name; c.Description = model.Description?.Trim(); c.IsActive = model.IsActive;
        await db.SaveChangesAsync(ct);
        TempData["Success"] = "Đã cập nhật danh mục.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var c = await db.Categories.FindAsync([id], ct);
        if (c is null) return NotFound();
        if (await db.Products.AnyAsync(x => x.CategoryId == id, ct))
        {
            TempData["Error"] = "Không thể ẩn danh mục đang có sản phẩm.";
            return RedirectToAction(nameof(Index));
        }
        c.IsActive = false;
        await db.SaveChangesAsync(ct);
        TempData["Success"] = "Đã ẩn danh mục.";
        return RedirectToAction(nameof(Index));
    }
}
