namespace TooOldFor1Drive;

/// <summary>
/// Minimal logger: writes both to the console and to a daily log file under the "logs" folder.
/// </summary>
public static class Logger
{
    /// <summary>Log folder, also shared by the moved-files summary report.</summary>
    public static string LogDirectory { get; }

    private static readonly string LogFilePath;

    static Logger()
    {
        LogDirectory = Path.Combine(AppContext.BaseDirectory, "logs");
        Directory.CreateDirectory(LogDirectory);
        LogFilePath = Path.Combine(LogDirectory, $"TooOldFor1Drive_{DateTime.Now:yyyyMMdd}.log");
    }

    public static void Info(string message) => Write("INFO", message, toConsole: true);

    public static void Warn(string message) => Write("WARN", message, toConsole: true);

    public static void Error(string message) => Write("ERROR", message, toConsole: true);

    /// <summary>
    /// Writes to the log file only, without printing to the console. Used for per-file
    /// details during the scan, which must not interfere with the progress line shown on screen.
    /// </summary>
    public static void InfoFileOnly(string message) => Write("INFO", message, toConsole: false);

    public static void WarnFileOnly(string message) => Write("WARN", message, toConsole: false);

    private static void Write(string level, string message, bool toConsole)
    {
        var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{level}] {message}";

        if (toConsole)
        {
            Console.WriteLine(line);
        }

        try
        {
            File.AppendAllText(LogFilePath, line + Environment.NewLine);
        }
        catch
        {
            // If writing to the log file fails, the application should not be blocked.
        }
    }
}
