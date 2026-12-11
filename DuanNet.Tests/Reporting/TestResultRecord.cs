namespace DuanNet.Tests.Reporting;

public enum TestOutcome { Passed, Failed, Skipped }

public sealed class TestResultRecord
{
    public string Id { get; init; } = "";
    public string Group { get; init; } = "";        // Unit | UI
    public string ClassName { get; init; } = "";
    public string TestName { get; init; } = "";
    public string Description { get; init; } = "";
    public TestOutcome Outcome { get; init; }
    public double DurationMs { get; init; }
    public string Expected { get; init; } = "";     // kết quả mong đợi
    public string Actual { get; init; } = "";       // kết quả thực tế
    public IReadOnlyList<StepRecord> Steps { get; init; } = Array.Empty<StepRecord>();   // các bước workflow (nếu có)
    public string Message { get; init; } = "";
    public string StackTrace { get; init; } = "";
    public string? ScreenshotPath { get; set; }
    public DateTime FinishedAt { get; init; } = DateTime.Now;
}
