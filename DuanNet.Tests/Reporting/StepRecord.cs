namespace DuanNet.Tests.Reporting;

/// <summary>Một bước trong kịch bản workflow (ví dụ "1. Chọn món trong thực đơn").</summary>
public sealed class StepRecord
{
    public string Name { get; init; } = "";
    public string Expected { get; init; } = "";      // kết quả mong đợi của bước
    public string Actual { get; init; } = "";        // kết quả thực tế của bước
    public bool Passed { get; init; }
    public string? ScreenshotPath { get; init; }     // ảnh chụp màn hình sau bước
}
