using System.Collections.Concurrent;

namespace DuanNet.Tests.Reporting;

/// <summary>Gom kết quả của mọi test trong một lần chạy.</summary>
public static class TestRunCollector
{
    private static readonly ConcurrentQueue<TestResultRecord> Results = new();
    private static readonly ConcurrentDictionary<string, string> Screenshots = new();

    private static readonly ConcurrentDictionary<string, List<StepRecord>> Steps = new();

    public static DateTime StartedAt { get; } = DateTime.Now;

    /// <summary>Ghi thêm một bước của kịch bản workflow cho test có Id tương ứng.</summary>
    public static void AddStep(string testId, StepRecord step)
    {
        var list = Steps.GetOrAdd(testId, _ => new List<StepRecord>());
        lock (list) list.Add(step);
    }

    public static IReadOnlyList<StepRecord> GetSteps(string testId)
    {
        if (!Steps.TryGetValue(testId, out var list)) return Array.Empty<StepRecord>();
        lock (list) return list.ToList();
    }

    public static void Add(TestResultRecord record) => Results.Enqueue(record);

    public static void RegisterScreenshot(string testId, string path) => Screenshots[testId] = path;

    public static string? GetScreenshot(string testId) =>
        Screenshots.TryGetValue(testId, out var path) ? path : null;

    public static IReadOnlyList<TestResultRecord> Snapshot() => Results.ToList();
}
