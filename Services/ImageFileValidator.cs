using Microsoft.AspNetCore.Http;

namespace DuanNet.Services;

internal static class ImageFileValidator
{
    private const long MaxFileSize = 5 * 1024 * 1024;

    private static readonly IReadOnlyDictionary<string, string> AllowedContentTypes =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg",
            [".png"] = "image/png",
            [".webp"] = "image/webp"
        };

    public static string Validate(IFormFile file)
    {
        ArgumentNullException.ThrowIfNull(file);

        if (file.Length == 0)
            throw new InvalidDataException("Tệp ảnh đang trống.");
        if (file.Length > MaxFileSize)
            throw new InvalidDataException("Ảnh không được lớn hơn 5 MB.");

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedContentTypes.TryGetValue(extension, out var expectedContentType)
            || !string.Equals(file.ContentType, expectedContentType, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Chỉ nhận ảnh JPG, PNG hoặc WebP hợp lệ.");

        var header = new byte[12];
        using var input = file.OpenReadStream();
        var bytesRead = 0;
        while (bytesRead < header.Length)
        {
            var read = input.Read(header, bytesRead, header.Length - bytesRead);
            if (read == 0) break;
            bytesRead += read;
        }

        if (!HasValidSignature(extension, header.AsSpan(0, bytesRead)))
            throw new InvalidDataException("Tệp đã chọn không có định dạng ảnh hợp lệ.");

        return extension;
    }

    private static bool HasValidSignature(string extension, ReadOnlySpan<byte> header) => extension switch
    {
        ".jpg" or ".jpeg" => header.Length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
        ".png" => header.Length >= 8 && header[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
        ".webp" => header.Length >= 12 && header[..4].SequenceEqual("RIFF"u8) && header[8..12].SequenceEqual("WEBP"u8),
        _ => false
    };
}
