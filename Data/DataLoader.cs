using System.Text.Json;

namespace SOF3091.Data;

/// <summary>Đọc file JSON trong thư mục Data thành danh sách đối tượng.</summary>
public static class DataLoader
{
    private static readonly JsonSerializerOptions tuyChon = new() { PropertyNameCaseInsensitive = true };

    public static List<T> Doc<T>(string tenFile)
    {
        var duongDan = Path.Combine(AppContext.BaseDirectory, "Data", tenFile);
        var json = File.ReadAllText(duongDan);
        return JsonSerializer.Deserialize<List<T>>(json, tuyChon)
               ?? throw new InvalidOperationException($"File dữ liệu rỗng hoặc sai định dạng: {tenFile}");
    }
}
