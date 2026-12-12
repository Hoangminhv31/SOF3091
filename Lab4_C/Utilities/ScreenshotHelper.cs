using OpenQA.Selenium;

namespace FirstTests.Utilities;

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

            // Tên ca test do [TestCase]/SetName sinh ra có thể chứa  " , ( )  -> ký tự cấm trong tên file
            var ten  = string.Join("_", ctx.Test.Name.Split(Path.GetInvalidFileNameChars()));
            var path = Path.Combine(thuMuc, $"{ten}_{DateTime.Now:HHmmss}.png");

            ((ITakesScreenshot)driver).GetScreenshot().SaveAsFile(path);
            TestContext.AddTestAttachment(path);
            Log.Error($"Ảnh lỗi: {path}");
        }
        catch (Exception ex)
        {
            // Cơ chế hỗ trợ không được tự gây lỗi (VD: có alert đang mở -> UnhandledAlertException)
            Log.Error($"Không chụp được ảnh: {ex.Message}");
        }
    }
}
