namespace DuanNet.Tests.Reporting;

public static class ReportPaths
{
    private static readonly Lazy<string> Root = new(FindSolutionRoot);
    private static readonly string RunFolderName = DateTime.Now.ToString("yyyyMMdd-HHmmss");

    /// <summary>Tên file báo cáo theo giờ chạy: yyyyMMddHHmm (vd. 202612080503 → 202612080503.pdf / .xlsx / .html / .log).</summary>
    public static string FileStem { get; } = DateTime.Now.ToString("yyyyMMddHHmm");

    /// <summary>Thư mục chứa mọi báo cáo: &lt;thư mục chứa .sln&gt;/TestReports</summary>
    public static string ReportsRoot => Path.Combine(Root.Value, "TestReports");

    /// <summary>Thư mục của lần chạy hiện tại.</summary>
    public static string RunDirectory => Path.Combine(ReportsRoot, RunFolderName);

    /// <summary>Đường dẫn file báo cáo của lần chạy hiện tại: &lt;RunDirectory&gt;/&lt;FileStem&gt;&lt;đuôi&gt;</summary>
    public static string FilePath(string extension) => Path.Combine(RunDirectory, FileStem + extension);

    public static string ScreenshotDirectory => Path.Combine(RunDirectory, "screenshots");

    private static string FindSolutionRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (dir.GetFiles("*.sln").Length > 0) return dir.FullName;
            dir = dir.Parent;
        }
        return AppContext.BaseDirectory;
    }

    public static string SafeFileName(string name)
    {
        foreach (var c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
        name = name.Replace(' ', '_');
        return name.Length > 90 ? name[..90] : name;
    }
}
