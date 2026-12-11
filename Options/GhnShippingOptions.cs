namespace DuanNet.Options;

public sealed class GhnShippingOptions
{
    public bool DemoMode { get; set; } = true;
    public string BaseUrl { get; set; } = "";
    public string CreateOrderPath { get; set; } = "v2/shipping-order/create";
    public string Token { get; set; } = "";
    public string ShopId { get; set; } = "";
}
