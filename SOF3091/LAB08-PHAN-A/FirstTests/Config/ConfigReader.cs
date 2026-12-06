using System.Text.Json;

namespace FirstTests.Config
{
    public class AppConfig
    {
        public string BaseUrl { get; set; } = "";
        public string Browser { get; set; } = "Chrome";
        public int Timeout { get; set; } = 10;
    }

    public static class ConfigReader
    {
        public static AppConfig Load()
        {
            string path = Path.Combine(
                AppContext.BaseDirectory,
                "Config",
                "appsettings.json"
            );

            string json = File.ReadAllText(path);

            return JsonSerializer.Deserialize<AppConfig>(
                json,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                }
            )!;
        }
    }
}
