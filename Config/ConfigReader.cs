using Microsoft.Extensions.Configuration;

namespace SOF3091.Config;

public static class ConfigReader
{
    // Lazy: đọc file đúng 1 lần, an toàn khi nhiều luồng test chạy song song.
    private static readonly Lazy<TestConfig> cache = new(Doc);

    public static TestConfig Load() => cache.Value;

    private static TestConfig Doc()
    {
        var builder = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)   // thư mục bin/Debug/netX.0
            .AddJsonFile("Config/appsettings.json", optional: false);

        // Cho phép ghi đè từ dòng lệnh / CI, ví dụ:  TEST_Browser=firefox dotnet test
        builder.AddEnvironmentVariables("TEST_");

        return builder.Build().Get<TestConfig>()
               ?? throw new InvalidOperationException("Không đọc được Config/appsettings.json");
    }
}
