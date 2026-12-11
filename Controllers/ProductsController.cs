using DuanNet.Data;
using DuanNet.Models;
using DuanNet.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DuanNet.Controllers;

[Authorize(Roles = "Admin")]
public class ProductsController(StoreDbContext db, IImageService imageService) : Controller
{
    public async Task<IActionResult> Index(string? search, CancellationToken ct)
    {
        var q = db.Products.AsNoTracking().Include(x => x.Category).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search)) q = q.Where(x => x.Name.Contains(search.Trim()));
        ViewBag.Search = search;
        return View(await q.OrderBy(x => x.Name).ToListAsync(ct));
    }

    public async Task<IActionResult> Create(CancellationToken ct) => View(await PrepareFormAsync(new ProductFormViewModel(), ct));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProductFormViewModel model, CancellationToken ct)
    {
        if (!await db.Categories.AnyAsync(x => x.CategoryId == model.CategoryId && x.IsActive, ct)) ModelState.AddModelError(nameof(model.CategoryId), "Loại đồ uống không tồn tại hoặc đang ẩn.");
        if (!ModelState.IsValid) return View(await PrepareFormAsync(model, ct));
        var imageUrl = await ResolveImageAsync(model, ct);
        if (!ModelState.IsValid) return View(await PrepareFormAsync(model, ct));
        db.Products.Add(new Product { Name = model.Name.Trim(), CategoryId = model.CategoryId, Description = model.Description?.Trim(), Price = model.Price, ImageUrl = imageUrl, IsAvailable = model.IsAvailable, CreatedAt = DateTime.UtcNow });
        await db.SaveChangesAsync(ct); TempData["Success"] = "Đã thêm đồ uống.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var p = await db.Products.FindAsync([id], ct);
        if (p is null) return NotFound();
        return View(await PrepareFormAsync(new ProductFormViewModel { ProductId = p.ProductId, Name = p.Name, CategoryId = p.CategoryId, Description = p.Description, Price = p.Price, ImageUrl = p.ImageUrl, IsAvailable = p.IsAvailable }, ct));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ProductFormViewModel model, CancellationToken ct)
    {
        if (id != model.ProductId) return BadRequest();
        if (!await db.Categories.AnyAsync(x => x.CategoryId == model.CategoryId && x.IsActive, ct)) ModelState.AddModelError(nameof(model.CategoryId), "Loại đồ uống không tồn tại hoặc đang ẩn.");
        if (!ModelState.IsValid) return View(await PrepareFormAsync(model, ct));
        var p = await db.Products.FindAsync([id], ct);
        if (p is null) return NotFound();
        var imageUrl = await ResolveImageAsync(model, ct);
        if (!ModelState.IsValid) return View(await PrepareFormAsync(model, ct));
        p.Name = model.Name.Trim(); p.CategoryId = model.CategoryId; p.Description = model.Description?.Trim(); p.Price = model.Price; p.ImageUrl = imageUrl; p.IsAvailable = model.IsAvailable;
        await db.SaveChangesAsync(ct); TempData["Success"] = "Đã cập nhật đồ uống.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleAvailable(int id, CancellationToken ct)
    {
        var p = await db.Products.FindAsync([id], ct);
        if (p is null) return NotFound();
        p.IsAvailable = !p.IsAvailable;
        await db.SaveChangesAsync(ct);
        TempData["Success"] = p.IsAvailable ? $"Đã mở bán lại món \"{p.Name}\"." : $"Đã chuyển món \"{p.Name}\" sang Tạm hết.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var p = await db.Products.FindAsync([id], ct);
        if (p is null) return NotFound();
        p.IsAvailable = false; await db.SaveChangesAsync(ct); TempData["Success"] = "Đã chuyển đồ uống sang ngừng bán.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<ProductFormViewModel> PrepareFormAsync(ProductFormViewModel model, CancellationToken ct)
    {
        model.Categories = await db.Categories.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Name).ToListAsync(ct);
        return model;
    }

    private async Task<string?> ResolveImageAsync(ProductFormViewModel model, CancellationToken ct)
    {
        var file = model.ImageFile;
        if (file is null || file.Length == 0)
        {
            var suppliedUrl = model.ImageUrl?.Trim();
            if (string.IsNullOrEmpty(suppliedUrl)) return null;
            if (!IsValidImageUrl(suppliedUrl))
                ModelState.AddModelError(nameof(model.ImageUrl), "Đường dẫn ảnh cần bắt đầu bằng http://, https://, /uploads/ hoặc /images/.");
            return suppliedUrl;
        }

        try
        {
            return await imageService.UploadImageAsync(file, ct);
        }
        catch (Exception ex) when (ex is InvalidDataException or InvalidOperationException)
        {
            ModelState.AddModelError(nameof(model.ImageFile), ex.Message);
            return model.ImageUrl;
        }
    }

    private static bool IsValidImageUrl(string url)
    {
        if ((url.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase)
                || url.StartsWith("/images/", StringComparison.OrdinalIgnoreCase))
            && !url.Contains("..", StringComparison.Ordinal))
        {
            return true;
        }

        return Uri.TryCreate(url, UriKind.Absolute, out var parsed)
            && parsed.Scheme is "http" or "https";
    }
}
