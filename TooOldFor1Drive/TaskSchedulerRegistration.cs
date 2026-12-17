using System.Diagnostics;

namespace TooOldFor1Drive;

/// <summary>
/// Registers (or updates) a daily task in Windows Task Scheduler that relaunches this
/// application every day, so the "once a month" logic can work on its own.
/// Only called in Release builds; see Program.cs.
/// </summary>
public static class TaskSchedulerRegistration
{
    private const string TaskName = "TooOldFor1Drive";

    public static void EnsureDailyTaskRegistered(string dailyRunTime)
    {
        try
        {
            var exePath = Environment.ProcessPath ?? Process.GetCurrentProcess().MainModule?.FileName;

            if (string.IsNullOrWhiteSpace(exePath))
            {
                Logger.Warn("Could not determine the executable path: Task Scheduler registration skipped.");
                return;
            }

            var startInfo = new ProcessStartInfo("schtasks.exe")
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            };

            startInfo.ArgumentList.Add("/Create");
            startInfo.ArgumentList.Add("/SC");
            startInfo.ArgumentList.Add("DAILY");
            startInfo.ArgumentList.Add("/TN");
            startInfo.ArgumentList.Add(TaskName);
            startInfo.ArgumentList.Add("/TR");
            startInfo.ArgumentList.Add(exePath);
            startInfo.ArgumentList.Add("/ST");
            startInfo.ArgumentList.Add(dailyRunTime);
            startInfo.ArgumentList.Add("/F");

            using var process = Process.Start(startInfo);

            if (process is null)
            {
                Logger.Warn("Could not start schtasks.exe to register the scheduled task.");
                return;
            }

            var standardOutput = process.StandardOutput.ReadToEnd();
            var standardError = process.StandardError.ReadToEnd();
            process.WaitForExit(10000);

            if (process.ExitCode == 0)
            {
                Logger.Info($"Scheduled task '{TaskName}' registered/updated: runs every day at {dailyRunTime}.");
            }
            else
            {
                Logger.Warn($"Scheduled task registration failed (exit code {process.ExitCode}). {standardOutput} {standardError}".Trim());
            }
        }
        catch (Exception ex)
        {
            Logger.Warn($"Error while registering the scheduled task: {ex.Message}");
        }
    }
}
