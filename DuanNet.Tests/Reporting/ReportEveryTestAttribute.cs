using NUnit.Framework.Interfaces;

namespace DuanNet.Tests.Reporting;

/// <summary>
/// Gắn ở mức assembly ([assembly: ReportEveryTest]) để ghi lại kết quả của MỌI test
/// (Unit lẫn UI) phục vụ xuất báo cáo HTML / Excel.
/// </summary>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = false)]
public sealed class ReportEveryTestAttribute : Attribute, ITestAction
{
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, System.Diagnostics.Stopwatch> Timers = new();

    public ActionTargets Targets => ActionTargets.Test;

    public void BeforeTest(ITest test)
    {
        Timers[test.Id] = System.Diagnostics.Stopwatch.StartNew();
        RunLog.Write($"[BẮT ĐẦU] {test.TypeInfo?.Type.Name}.{test.Name}");
    }

    public void AfterTest(ITest test)
    {
        double ms = 0;
        if (Timers.TryRemove(test.Id, out var sw)) { sw.Stop(); ms = sw.Elapsed.TotalMilliseconds; }

        var result = TestContext.CurrentContext.Result;
        var outcome = result.Outcome.Status switch
        {
            TestStatus.Passed => TestOutcome.Passed,
            TestStatus.Failed => TestOutcome.Failed,
            _ => TestOutcome.Skipped
        };

        var description = test.Properties.Get("Description")?.ToString() ?? "";
        var (expected, actual) = ExpectedActual.Build(
            outcome, test.Name, description, test.Properties.Get("Expected")?.ToString(), result.Message ?? "");

        var ns = test.TypeInfo?.Type.Namespace ?? "";
        var group = ns.EndsWith(".UI", StringComparison.Ordinal) ? "UI" : "Unit";

        var label = outcome switch { TestOutcome.Passed => "ĐẠT", TestOutcome.Failed => "LỖI", _ => "BỎ QUA" };
        RunLog.Write($"[{label}] {group}/{test.TypeInfo?.Type.Name}.{test.Name} ({ms:0} ms)");
        if (outcome != TestOutcome.Passed)
        {
            RunLog.Write($"    Mong đợi: {RunLog.OneLine(expected)}");
            RunLog.Write($"    Thực tế : {RunLog.OneLine(actual)}");
        }

        TestRunCollector.Add(new TestResultRecord
        {
            Id = test.Id,
            Group = group,
            ClassName = test.TypeInfo?.Type.Name ?? test.ClassName ?? "",
            TestName = test.Name,
            Description = description,
            Expected = expected,
            Actual = actual,
            Steps = TestRunCollector.GetSteps(test.Id),
            Outcome = outcome,
            DurationMs = ms,
            Message = result.Message ?? "",
            StackTrace = result.StackTrace ?? "",
            ScreenshotPath = TestRunCollector.GetScreenshot(test.Id)
        });
    }
}
