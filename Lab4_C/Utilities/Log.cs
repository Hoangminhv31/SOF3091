namespace FirstTests.Utilities;

/// <summary>Y6: log tiến trình từng test. TestContext.Progress hiện ngay trên console của dotnet test.</summary>
public static class Log
{
    public static void Info(string msg) =>
        TestContext.Progress.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] [INFO]  {msg}");

    public static void Error(string msg) =>
        TestContext.Progress.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] [ERROR] {msg}");
}
