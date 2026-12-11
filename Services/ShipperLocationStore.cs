using System.Collections.Concurrent;

namespace DuanNet.Services;

public sealed record ShipperLocation(double Lat, double Lng, DateTime UpdatedAtUtc);

public interface IShipperLocationStore
{
    void Set(int orderId, double lat, double lng);
    ShipperLocation? Get(int orderId);
    void Remove(int orderId);
}

public sealed class ShipperLocationStore : IShipperLocationStore
{
    private readonly ConcurrentDictionary<int, ShipperLocation> _locations = new();

    public void Set(int orderId, double lat, double lng) =>
        _locations[orderId] = new ShipperLocation(lat, lng, DateTime.UtcNow);

    public ShipperLocation? Get(int orderId) =>
        _locations.TryGetValue(orderId, out var location) ? location : null;

    public void Remove(int orderId) =>
        _locations.TryRemove(orderId, out _);
}
