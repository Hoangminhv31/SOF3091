using OpenQA.Selenium;

namespace SOF3091.Utilities;

public static class ScreenshotHelper
{
    public static void Chup(IWebDriver? driver)
    {
        if (driver is null) return;

        try
        {
            var ctx    = TestContext.CurrentContext;
            var thuMuc = Path.Combine(ctx.WorkDirectory, "screenshots");
            Directory.CreateDirectory(thuMuc);

            // Tên ca test có thể chứa ký tự cấm trong tên file -> thay bằng "_"
            var ten  = string.Join("_", ctx.Test.Name.Split(Path.GetInvalidFileNameChars()));
            var path = Path.Combine(thuMuc, $"{ten}_{DateTime.Now:HHmmss}.png");

            ((ITakesScreenshot)driver).GetScreenshot().SaveAsFile(path);
            TestContext.AddTestAttachment(path);
            Log.Info($"Đã chụp ảnh lỗi: {path}");
        }
        catch (Exception ex)
        {
            // Chụp ảnh chỉ là hỗ trợ, tuyệt đối không được tự gây thêm lỗi.
            Log.Error($"Không chụp được ảnh: {ex.Message}");
        }
    }
}
