using DuanNet.Models;

namespace DuanNet.Services;

public interface IShippingService
{
    Task<string> CreateShippingOrder(SalesOrder order, CancellationToken cancellationToken = default);

    Task<bool> MapAndUpdateStatusAsync(
        string trackingNumber,
        string providerStatus,
        string? failureReason = null,
        CancellationToken cancellationToken = default);
}
