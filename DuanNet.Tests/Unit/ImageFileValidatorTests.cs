using DuanNet.Services;
using Microsoft.AspNetCore.Http;

namespace DuanNet.Tests.Unit;

[TestFixture]
public class ImageFileValidatorTests
{
    private static readonly byte[] PngBytes = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0];
    private static readonly byte[] JpgBytes = [0xFF, 0xD8, 0xFF, 0xE0, 0, 0, 0, 0, 0, 0, 0, 0];
    private static readonly byte[] WebpBytes = [(byte)'R', (byte)'I', (byte)'F', (byte)'F', 0, 0, 0, 0, (byte)'W', (byte)'E', (byte)'B', (byte)'P'];

    private static IFormFile MakeFile(byte[] content, string fileName, string contentType, long? length = null) =>
        new FormFile(new MemoryStream(content), 0, length ?? content.Length, "file", fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType
        };

    [Test, Description("PNG hợp lệ → trả về đuôi .png")]
    public void Validate_ValidPng_ReturnsExtension() =>
        Assert.That(ImageFileValidator.Validate(MakeFile(PngBytes, "a.png", "image/png")), Is.EqualTo(".png"));

    [Test, Description("JPG hợp lệ → trả về đuôi .jpg")]
    public void Validate_ValidJpg_ReturnsExtension() =>
        Assert.That(ImageFileValidator.Validate(MakeFile(JpgBytes, "a.jpg", "image/jpeg")), Is.EqualTo(".jpg"));

    [Test, Description("WebP hợp lệ → trả về đuôi .webp")]
    public void Validate_ValidWebp_ReturnsExtension() =>
        Assert.That(ImageFileValidator.Validate(MakeFile(WebpBytes, "a.webp", "image/webp")), Is.EqualTo(".webp"));

    [Test, Description("Đuôi viết hoa (.PNG) vẫn được chấp nhận")]
    public void Validate_UppercaseExtension_IsAccepted() =>
        Assert.That(ImageFileValidator.Validate(MakeFile(PngBytes, "A.PNG", "image/png")), Is.EqualTo(".png"));

    [Test, Description("Tệp rỗng bị từ chối")]
    public void Validate_EmptyFile_Throws() =>
        Assert.Throws<InvalidDataException>(() => ImageFileValidator.Validate(MakeFile([], "a.png", "image/png")));

    [Test, Description("Tệp lớn hơn 5 MB bị từ chối")]
    public void Validate_FileOver5MB_Throws()
    {
        var file = MakeFile(PngBytes, "a.png", "image/png", length: 5 * 1024 * 1024 + 1);
        var ex = Assert.Throws<InvalidDataException>(() => ImageFileValidator.Validate(file));
        Assert.That(ex!.Message, Does.Contain("5 MB"));
    }

    [Test, Description("Đuôi không cho phép (.gif) bị từ chối")]
    public void Validate_DisallowedExtension_Throws() =>
        Assert.Throws<InvalidDataException>(() => ImageFileValidator.Validate(MakeFile(PngBytes, "a.gif", "image/gif")));

    [Test, Description("Content-Type không khớp đuôi tệp bị từ chối")]
    public void Validate_ContentTypeMismatch_Throws() =>
        Assert.Throws<InvalidDataException>(() => ImageFileValidator.Validate(MakeFile(PngBytes, "a.png", "image/jpeg")));

    [Test, Description("Đổi tên tệp văn bản thành .png (sai chữ ký file) bị từ chối")]
    public void Validate_FakeImageWithWrongSignature_Throws() =>
        Assert.Throws<InvalidDataException>(() =>
            ImageFileValidator.Validate(MakeFile("this is not an image"u8.ToArray(), "a.png", "image/png")));

    [Test, Description("Truyền null thì ném ArgumentNullException")]
    public void Validate_Null_Throws() =>
        Assert.Throws<ArgumentNullException>(() => ImageFileValidator.Validate(null!));
}
