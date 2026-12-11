using DuanNet.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QRCoder;

namespace DuanNet.Controllers;

[Authorize(Roles = "Admin")]
public class TablesController(IConfiguration configuration) : Controller
{
    private int TableCount => Math.Clamp(configuration.GetValue<int?>("Tables:Count") ?? 10, 1, 100);

    public IActionResult Index() => View(Enumerable.Range(1, TableCount));

    [HttpGet]
    public IActionResult Qr(int tableNumber)
    {
        if (tableNumber < 1 || tableNumber > TableCount) return BadRequest();
        Response.Headers.CacheControl = "no-store, no-cache";
        var baseUrl = configuration["PublicBaseUrl"]?.TrimEnd('/');
        var portalUrl = string.IsNullOrWhiteSpace(baseUrl)
            ? Url.ActionLink("Customer", "Home", new { tableNumber }) ?? $"/customer?tableNumber={tableNumber}"
            : $"{baseUrl}/customer?tableNumber={tableNumber}";
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(portalUrl, QRCodeGenerator.ECCLevel.Q);
        return File(new PngByteQRCode(data).GetGraphic(12), "image/png");
    }
}
