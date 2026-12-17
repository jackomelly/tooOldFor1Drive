namespace TooOldFor1Drive;

/// <summary>
/// Persisted application configuration: configured paths and the state of the last run.
/// </summary>
public sealed class AppConfig
{
    /// <summary>Path of the user's OneDrive folder to scan.</summary>
    public string OneDrivePath { get; set; } = string.Empty;

    /// <summary>Root folder where files that are too old are moved to.</summary>
    public string DestinationRoot { get; set; } = string.Empty;

    /// <summary>Year of the last successfully completed run of the procedure (0 = never run).</summary>
    public int LastRunYear { get; set; }

    /// <summary>Month of the last successfully completed run of the procedure (0 = never run).</summary>
    public int LastRunMonth { get; set; }

    /// <summary>Time (HH:mm) at which the daily check is scheduled in Task Scheduler.</summary>
    public string DailyRunTime { get; set; } = "09:00";
}
