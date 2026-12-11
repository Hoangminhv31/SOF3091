using System.Security.Cryptography;
using System.Text;
using DuanNet.Models;
using DuanNet.Options;
using DuanNet.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace DuanNet.Controllers;

[ApiController]
[AllowAnonymous]
[Route("webhook/shipping")]
public sealed class ShippingWebhookController(
    IShippingService shippingService,
    IOptions<ShippingWebhookOptions> webhookOptions,
    ILogger<ShippingWebhookController> logger) : ControllerBase
{
    [HttpPost("{provider}")]
    public async Task<IActionResult> Receive(
        string provider,
        [FromBody] ShippingWebhookRequest request,
        CancellationToken cancellationToken)
    {
        if (!string.Equals(provider, "GHN", StringComparison.OrdinalIgnoreCase))
            return NotFound();

        var configuredSecret = webhookOptions.Value.Secret;
        if (string.IsNullOrWhiteSpace(configuredSecret))
        {
            logger.LogError("Chưa cấu hình secret cho webhook giao hàng.");
            return StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        var suppliedSecret = Request.Headers["X-Shipping-Token"].ToString();
        if (!HasValidToken(configuredSecret, suppliedSecret))
            return Unauthorized();

        try
        {
            var updated = await shippingService.MapAndUpdateStatusAsync(
                request.TrackingNumber,
                request.Status,
                request.FailureReason,
                cancellationToken);
            return Ok(new { updated });
        }
        catch (ArgumentException)
        {
            return BadRequest(new { error = "Trạng thái giao hàng không được hỗ trợ." });
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    private static bool HasValidToken(string expected, string supplied)
    {
        if (string.IsNullOrEmpty(supplied))
            return false;

        var expectedHash = SHA256.HashData(Encoding.UTF8.GetBytes(expected));
        var suppliedHash = SHA256.HashData(Encoding.UTF8.GetBytes(supplied));
        return CryptographicOperations.FixedTimeEquals(expectedHash, suppliedHash);
    }
}
