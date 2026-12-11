using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using DuanNet.Options;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace DuanNet.Services;

public sealed class ImageService(
    IOptions<CloudinaryOptions> cloudinaryOptions,
    IOptions<ImageStorageOptions> storageOptions,
    ILogger<ImageService> logger) : IImageService
{
    private const string AssetFolder = "moc_market/drinks";

    public async Task<string> UploadImageAsync(IFormFile file, CancellationToken cancellationToken = default)
    {
        var extension = ImageFileValidator.Validate(file);
        var publicId = $"drink-{Guid.NewGuid():N}";
        var settings = cloudinaryOptions.Value;

        if (!string.IsNullOrWhiteSpace(settings.CloudName)
            && !string.IsNullOrWhiteSpace(settings.ApiKey)
            && !string.IsNullOrWhiteSpace(settings.ApiSecret))
        {
            try
            {
                return await UploadToCloudinaryAsync(file, settings, publicId, extension, cancellationToken);
            }
            catch (Exception ex) when (ex is InvalidOperationException or HttpRequestException or TaskCanceledException)
            {
                logger.LogWarning(ex, "Cloudinary upload failed; falling back to local image storage.");
            }
        }

        return await SaveToExternalFolderAsync(file, publicId, extension, cancellationToken);
    }

    private async Task<string> UploadToCloudinaryAsync(
        IFormFile file,
        CloudinaryOptions settings,
        string publicId,
        string extension,
        CancellationToken cancellationToken)
    {
        var cloudinary = new Cloudinary(new Account(settings.CloudName, settings.ApiKey, settings.ApiSecret));

        await using var uploadStream = file.OpenReadStream();
        var result = await cloudinary.UploadAsync(new ImageUploadParams
        {
            File = new FileDescription($"{publicId}{extension}", uploadStream),
            PublicId = publicId,
            AssetFolder = AssetFolder,
            Overwrite = false,
            Transformation = new Transformation()
                .Width(800)
                .Height(800)
                .Crop("limit")
        }, cancellationToken);

        if (result.Error is not null)
            throw new InvalidOperationException($"Cloudinary không tải được ảnh: {result.Error.Message}");
        if (string.IsNullOrWhiteSpace(result.PublicId)
            || result.SecureUrl is null
            || result.SecureUrl.Scheme != Uri.UriSchemeHttps)
            throw new InvalidOperationException("Cloudinary không trả về ảnh đã tải lên với URL HTTPS hợp lệ.");

        var optimizedUrl = cloudinary.Api.UrlImgUp
            .Secure(true)
            .Transform(new Transformation()
                .Width(800)
                .Height(800)
                .Crop("limit")
                .Quality("auto")
                .FetchFormat("auto"))
            .BuildUrl(result.PublicId);

        if (!Uri.TryCreate(optimizedUrl, UriKind.Absolute, out var secureUrl)
            || secureUrl.Scheme != Uri.UriSchemeHttps)
            throw new InvalidOperationException("Cloudinary không trả về URL ảnh HTTPS hợp lệ.");

        return secureUrl.ToString();
    }

    private async Task<string> SaveToExternalFolderAsync(
        IFormFile file,
        string publicId,
        string extension,
        CancellationToken cancellationToken)
    {
        var uploadRoot = storageOptions.Value.ResolveUploadRootPath();
        Directory.CreateDirectory(uploadRoot);

        var fileName = $"{publicId}{extension}";
        var destinationPath = Path.Combine(uploadRoot, fileName);

        await using var inputStream = file.OpenReadStream();
        await using var outputStream = new FileStream(
            destinationPath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 81920,
            useAsync: true);
        await inputStream.CopyToAsync(outputStream, cancellationToken);

        return $"{ImageStorageOptions.RequestPath}/{fileName}";
    }
}
