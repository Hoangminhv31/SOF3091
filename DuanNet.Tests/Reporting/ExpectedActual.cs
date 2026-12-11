using System.Text.RegularExpressions;

namespace DuanNet.Tests.Reporting;

/// <summary>
/// Tạo nội dung cột "Kết quả mong đợi" và "Kết quả thực tế" cho báo cáo HTML.
/// - Mong đợi: lấy từ [Property("Expected", "...")] nếu có, không thì từ [Description], không thì tên test.
/// - Thực tế: ĐẠT → "Đúng như mong đợi"; LỖI → nội dung thông báo lỗi + giá trị thực tế do NUnit báo ("But was").
/// </summary>
public static class ExpectedActual
{
    // NUnit ghi lỗi so sánh dạng:   Expected: <giá trị>   (xuống dòng)   But was:  <giá trị>
    private static readonly Regex Pair = new(
        @"Expected:[ \t]*(?<e>[^\r\n]+)\r?\n[ \t]*But was:[ \t]*(?<a>[^\r\n]*)",
        RegexOptions.Compiled);

    // Các dòng "nhiễu" của NUnit không cần hiện lại ở cột thực tế
    private static readonly Regex Noise = new(
        @"^\s*(Expected:|But was:|-+\^|Assert\.|Multiple failures or warnings in test:)",
        RegexOptions.Compiled);

    public static (string Expected, string Actual) Build(
        TestOutcome outcome, string testName, string description, string? expectedProperty, string message)
    {
        var scenario =
            !string.IsNullOrWhiteSpace(expectedProperty) ? expectedProperty!.Trim() :
            !string.IsNullOrWhiteSpace(description) ? description.Trim() : testName;

        if (outcome == TestOutcome.Passed)
            return (scenario, "Đúng như mong đợi.");

        var pairs = Pair.Matches(message ?? "");
        var cleaned = string.Join("\n", (message ?? "")
            .Split('\n').Select(l => l.TrimEnd('\r').Trim())
            .Where(l => l.Length > 0 && !Noise.IsMatch(l)));

        if (outcome == TestOutcome.Skipped)
            return (scenario, "Bỏ qua: " + (cleaned.Length > 0 ? Cut(cleaned) : "test không được chạy."));

        // Failed
        var expected = scenario;
        var actual = cleaned.Length > 0 ? Cut(cleaned) : "Test báo lỗi (xem phần Chi tiết).";
        if (pairs.Count > 0)
        {
            expected += "\nGiá trị mong đợi: " + string.Join(" | ", pairs.Select(m => m.Groups["e"].Value.Trim()));
            actual += "\nGiá trị thực tế: " + string.Join(" | ", pairs.Select(m => m.Groups["a"].Value.Trim()));
        }
        return (expected, actual);
    }

    private static string Cut(string s) => s.Length <= 600 ? s : s[..600] + "…";
}
