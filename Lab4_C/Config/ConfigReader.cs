using Microsoft.Extensions.Configuration;

namespace FirstTests.Config;

public static class ConfigReader
{
    // Lazy = an toàn khi chạy song song (Y6): nhiều luồng gọi Load() cùng lúc vẫn chỉ đọc file 1 lần
    private static readonly Lazy<TestConfig> cache = new(Doc);

    public static TestConfig Load() => cache.Value;

    private static TestConfig Doc()
    {
        var env = Environment.GetEnvironmentVariable("TEST_ENV");

        var builder = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)      // luôn trỏ đúng bin/Debug/..., không dùng GetCurrentDirectory()
            .AddJsonFile("Config/appsettings.json", optional: false);

        if (!string.IsNullOrWhiteSpace(env))
            builder.AddJsonFile($"Config/appsettings.{env}.json", optional: true);

        builder.AddEnvironmentVariables("TEST_");       // CI ghi đè được: TEST_Browser=firefox

        return builder.Build().Get<TestConfig>()
               ?? throw new InvalidOperationException(
                      "Không đọc được appsettings.json — kiểm tra CopyToOutputDirectory.");
    }
}
