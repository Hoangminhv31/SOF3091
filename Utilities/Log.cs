namespace SOF3091.Utilities;

/// <summary>Ghi log ra màn hình test và ra file logs/test.log (an toàn khi chạy song song).</summary>
public static class Log
{
    private static readonly object khoa = new();
    private static readonly string tepLog =
        Path.Combine(AppContext.BaseDirectory, "logs", "test.log");

    public static void Info(string noiDung)  => Ghi("INFO ", noiDung);
    public static void Error(string noiDung) => Ghi("ERROR", noiDung);

    private static void Ghi(string muc, string noiDung)
    {
        var dong = $"[{DateTime.Now:HH:mm:ss.fff}] [{muc}] [T{Environment.CurrentManagedThreadId}] {noiDung}";
        TestContext.Progress.WriteLine(dong);

        try
        {
            lock (khoa)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(tepLog)!);
                File.AppendAllText(tepLog, dong + Environment.NewLine);
            }
        }
        catch (IOException)
        {
            // Không ghi được file log thì thôi, không làm hỏng test.
        }
    }
}
