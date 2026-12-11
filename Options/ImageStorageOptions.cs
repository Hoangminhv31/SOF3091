namespace DuanNet.Options;

public sealed class ImageStorageOptions
{
    public const string RequestPath = "/uploads";

    public string UploadRootPath { get; set; } = "";

    public string ResolveUploadRootPath()
    {
        if (!string.IsNullOrWhiteSpace(UploadRootPath))
            return Path.GetFullPath(UploadRootPath.Trim());

        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "DuanNet",
            "uploads");
    }
}
