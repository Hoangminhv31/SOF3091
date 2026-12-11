namespace DuanNet.Options;

/// <summary>Cấu hình Trợ lý AI. Để trống ApiKey thì trợ lý chạy chế độ "ngoại tuyến" (nhận diện từ khóa) vẫn dùng được các chức năng.</summary>
public class AssistantOptions
{
    public string ApiKey { get; set; } = "";
    public string Model { get; set; } = "claude-sonnet-5-5";
    public string BaseUrl { get; set; } = "https://api.anthropic.com";
    public int MaxToolRounds { get; set; } = 5;
    public int MaxTokens { get; set; } = 1024;
}
