using DuanNet.Tests.Reporting;

[assembly: ReportEveryTest]

/// <summary>
/// SetUpFixture ở namespace toàn cục:
///  - OneTimeSetUp  chạy TRƯỚC toàn bộ test  → mở file log.
///  - OneTimeTearDown chạy SAU toàn bộ test   → xuất báo cáo HTML + Excel + PDF và chốt file log.
/// Tên file theo giờ chạy: TestReports/&lt;lần chạy&gt;/&lt;yyyyMMddHHmm&gt;.html|.xlsx|.pdf|.log
/// </summary>
[SetUpFixture]
public class TestRunHooks
{
    [OneTimeSetUp]
    public void StartLog()
    {
        RunLog.Write("===== BẮT ĐẦU CHẠY KIỂM THỬ DUANNET (MỘC MARKET) =====");
        RunLog.Write($"Máy: {Environment.MachineName} | .NET {Environment.Version} | Thư mục: {ReportPaths.RunDirectory}");
    }

    [OneTimeTearDown]
    public void WriteReports()
    {
        var results = TestRunCollector.Snapshot();
        if (results.Count == 0) return;

        RunLog.Summary(results);

        try
        {
            Directory.CreateDirectory(ReportPaths.RunDirectory);
            var htmlPath = ReportPaths.FilePath(".html");
            var xlsxPath = ReportPaths.FilePath(".xlsx");
            var pdfPath = ReportPaths.FilePath(".pdf");

            HtmlReportWriter.Write(htmlPath, results, TestRunCollector.StartedAt);
            ExcelReportWriter.Write(xlsxPath, results, TestRunCollector.StartedAt);

            // PDF: lỗi ở đây không được làm mất báo cáo HTML / Excel
            var pdfOk = false;
            try
            {
                PdfReportWriter.Write(pdfPath, results, TestRunCollector.StartedAt);
                pdfOk = true;
            }
            catch (Exception pdfEx)
            {
                TestContext.Progress.WriteLine($"[Báo cáo] Không thể ghi PDF: {pdfEx.Message}");
                RunLog.Write($"[Báo cáo] Không thể ghi PDF: {pdfEx.Message}");
            }

            // Bản "mới nhất" để mở nhanh
            File.Copy(htmlPath, Path.Combine(ReportPaths.ReportsRoot, "latest.html"), overwrite: true);
            File.Copy(xlsxPath, Path.Combine(ReportPaths.ReportsRoot, "latest.xlsx"), overwrite: true);
            if (pdfOk) File.Copy(pdfPath, Path.Combine(ReportPaths.ReportsRoot, "latest.pdf"), overwrite: true);
            if (File.Exists(RunLog.FilePath)) File.Copy(RunLog.FilePath, Path.Combine(ReportPaths.ReportsRoot, "latest.log"), overwrite: true);

            TestContext.Progress.WriteLine($"[Báo cáo] HTML : {htmlPath}");
            TestContext.Progress.WriteLine($"[Báo cáo] Excel: {xlsxPath}");
            if (pdfOk) TestContext.Progress.WriteLine($"[Báo cáo] PDF  : {pdfPath}");
            TestContext.Progress.WriteLine($"[Báo cáo] Log  : {RunLog.FilePath}");
        }
        catch (Exception ex)
        {
            TestContext.Progress.WriteLine($"[Báo cáo] Không thể ghi báo cáo: {ex.Message}");
        }
    }
}
