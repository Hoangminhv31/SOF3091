namespace FirstTests.Config;

/// <summary>Ánh xạ appsettings.json. Tên thuộc tính PHẢI khớp tên khóa (phân biệt hoa/thường).</summary>
public class TestConfig
{
    public string BaseUrl        { get; set; } = "";
    public string TheInternetUrl { get; set; } = "";
    public string Browser        { get; set; } = "chrome";
    public int    TimeoutSeconds { get; set; } = 10;
    public bool   Headless       { get; set; }
    public int    WindowWidth    { get; set; } = 1920;
    public int    WindowHeight   { get; set; } = 1080;
}
