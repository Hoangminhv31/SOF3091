using DuanNet.Options;

namespace DuanNet.Tests.Unit;

[TestFixture]
public class ImageStorageOptionsTests
{
    [Test, Description("Có cấu hình đường dẫn → trả về đường dẫn tuyệt đối đã chuẩn hoá")]
    public void Resolve_WithConfiguredPath_ReturnsFullPath()
    {
        var options = new ImageStorageOptions { UploadRootPath = "  " + Path.Combine("some", "dir") + "  " };
        Assert.That(options.ResolveUploadRootPath(), Is.EqualTo(Path.GetFullPath(Path.Combine("some", "dir"))));
    }

    [Test, Description("Không cấu hình → mặc định nằm trong LocalApplicationData/DuanNet/uploads")]
    public void Resolve_WithoutConfig_UsesLocalAppData()
    {
        var path = new ImageStorageOptions().ResolveUploadRootPath();
        Assert.That(path, Does.EndWith(Path.Combine("DuanNet", "uploads")));
    }
}
