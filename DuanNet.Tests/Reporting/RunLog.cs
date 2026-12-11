using System.Text;

namespace DuanNet.Tests.Reporting;

/// <summary>
/// File LOG quá trình chạy test (yêu cầu "Log Report"):
/// TestReports/&lt;lần chạy&gt;/&lt;yyyyMMddHHmm&gt;.log  (và bản sao TestReports/latest.log).
/// Mỗi dòng có thời gian: bắt đầu test, từng bước workflow, kết quả đạt/lỗi, tổng kết.
/// </summary>
public static class RunLog
{
    private static readonly object Gate = new();
    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: true);

    public static string FilePath => ReportPaths.FilePath(".log");

    public static void Write(string line)
    {
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(ReportPaths.RunDirectory);
                File.AppendAllText(FilePath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] {line}{Environment.NewLine}", Utf8);
            }
        }
        catch
        {
            // Ghi log không bao giờ được làm hỏng test.
        }
    }

    /// <summary>Một bước của kịch bản workflow.</summary>
    public static void Step(string testName, string step, bool passed, string expected, string actual) =>
        Write($"    [BƯỚC {(passed ? "ĐẠT" : "LỖI")}] {testName} › {step}"
              + $"{Environment.NewLine}        Mong đợi: {OneLine(expected)}"
              + $"{Environment.NewLine}        Thực tế : {OneLine(actual)}");

    /// <summary>Tổng kết cuối lần chạy.</summary>
    public static void Summary(IReadOnlyList<TestResultRecord> results)
    {
        var passed = results.Count(r => r.Outcome == TestOutcome.Passed);
        var failed = results.Count(r => r.Outcome == TestOutcome.Failed);
        var skipped = results.Count(r => r.Outcome == TestOutcome.Skipped);
        Write($"===== TỔNG KẾT: {results.Count} test | đạt {passed} | lỗi {failed} | bỏ qua {skipped} | " +
              $"{results.Sum(r => r.DurationMs) / 1000.0:0.0}s =====");
        foreach (var r in results.Where(r => r.Outcome == TestOutcome.Failed))
            Write($"  TEST LỖI: {r.Group}/{r.ClassName}.{r.TestName}");
        Write("===== KẾT THÚC =====");
    }

    public static string OneLine(string? text) =>
        string.IsNullOrWhiteSpace(text) ? "—" : text.Replace("\r", "").Replace("\n", " | ").Trim();
}
