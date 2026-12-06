using System.Text.Json;

namespace FirstTests.Data
{
    public class LoginData
    {
        public string Username { get; set; } = "";
        public string Password { get; set; } = "";

        public static LoginData Load()
        {
            string path = Path.Combine(
                AppContext.BaseDirectory,
                "Data",
                "LoginData.json"
            );

            string json = File.ReadAllText(path);

            return JsonSerializer.Deserialize<LoginData>(
                json,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                }
            )!;
        }
    }
}
