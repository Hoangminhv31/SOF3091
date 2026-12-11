namespace DuanNet.Tests.UI;

/// <summary>Cấu hình UI test, đọc từ biến môi trường (xem test.runsettings).</summary>
public static class UiSettings
{
    public static string BaseUrl => (Env("DUANNET_BASE_URL") ?? "http://localhost:5214").TrimEnd('/');
    public static string Browser => (Env("DUANNET_BROWSER") ?? "edge").ToLowerInvariant();
    public static bool Headless => !string.Equals(Env("DUANNET_HEADLESS"), "false", StringComparison.OrdinalIgnoreCase);
    public static string? AdminUser => Env("DUANNET_ADMIN_USER");
    public static string? AdminPass => Env("DUANNET_ADMIN_PASS");

    private static readonly Lazy<(bool Ok, string Reason)> Reachability = new(CheckServer);

    /// <summary>Kiểm tra web đã chạy chưa (kết quả được nhớ lại cho cả lần chạy test).</summary>
    public static bool IsServerReachable(out string reason)
    {
        (var ok, reason) = Reachability.Value;
        return ok;
    }

    private static (bool, string) CheckServer()
    {
        try
        {
            using var handler = new HttpClientHandler
            {
                ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
            };
            using var http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(8) };
            using var response = http.GetAsync(BaseUrl + "/Auth/Login").GetAwaiter().GetResult();
            return (true, "");
        }
        catch (Exception ex)
        {
            return (false,
                $"Chưa truy cập được web tại {BaseUrl} ({ex.GetType().Name}). " +
                "Hãy chạy dự án DuanNet (F5 hoặc 'dotnet run') rồi chạy lại UI test, " +
                "hoặc sửa DUANNET_BASE_URL trong test.runsettings.");
        }
    }

    private static string? Env(string name)
    {
        var value = Environment.GetEnvironmentVariable(name);
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
