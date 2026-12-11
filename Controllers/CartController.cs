using DuanNet.Data;
using DuanNet.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DuanNet.Controllers;

[AllowAnonymous]
public class CartController(StoreDbContext db) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var model = new CartPageViewModel
        {
            Products = await db.Products.AsNoTracking()
                .Where(x => x.Category.IsActive)
                .OrderBy(x => x.Name).ToListAsync(cancellationToken)
        };
        return View(model);
    }
}
