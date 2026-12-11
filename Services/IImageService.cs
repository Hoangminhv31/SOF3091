using Microsoft.AspNetCore.Http;

namespace DuanNet.Services;

public interface IImageService
{
    Task<string> UploadImageAsync(IFormFile file, CancellationToken cancellationToken = default);
}
