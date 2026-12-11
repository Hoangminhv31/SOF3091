using System.ComponentModel.DataAnnotations;

namespace DuanNet.Models;

public sealed class ShippingWebhookRequest
{
    [Required, StringLength(100)]
    public string TrackingNumber { get; set; } = "";

    [Required, StringLength(50)]
    public string Status { get; set; } = "";

    [StringLength(500)]
    public string? FailureReason { get; set; }
}
