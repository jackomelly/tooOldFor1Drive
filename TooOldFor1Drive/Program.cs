namespace TooOldFor1Drive;

/// <summary>
/// Console application launched every day: checks whether procedure 1 (moving OneDrive
/// files older than 10 years) has already run in the current month and, if not, runs it.
/// </summary>
internal static class Program
{
    private static int Main()
    {
        Console.Title = "TooOldFor1Drive";
        Logger.Info("Starting TooOldFor1Drive.");

#if DEBUG
        PrintDebugBanner();
#endif

        var (exitCode, shouldWait) = RunApplication();

        if (shouldWait)
        {
            Console.WriteLine();
            Console.Write("Press Enter to close this window...");
            Console.ReadLine();
        }

        return exitCode;
    }

    /// <summary>
    /// Runs the application logic.
    /// </summary>
    /// <returns>
    /// The process exit code, and whether the console window should stay open waiting for
    /// the user to press Enter. Since this is not a background service but something the
    /// user only sees while logged on, the window is only kept open when there is
    /// something worth reviewing: an error, or at least one old file found during the scan.
    /// If there was nothing to do (e.g. already run this month, or no old files found), the
    /// window closes automatically.
    /// </returns>
    private static (int ExitCode, bool ShouldWait) RunApplication()
    {
        try
        {
            AppConfig config;

            if (!ConfigManager.Exists())
            {
                config = SetupWizard.RunFirstTimeSetup();
                ConfigManager.Save(config);
                Logger.Info("Initial configuration saved to config.json.");
            }
            else
            {
                config = ConfigManager.Load();
            }

#if DEBUG
            Logger.InfoFileOnly("Debug build: skipping Windows Task Scheduler registration.");
#else
            TaskSchedulerRegistration.EnsureDailyTaskRegistered(config.DailyRunTime);
#endif

            if (!Directory.Exists(config.OneDrivePath))
            {
                Logger.Error(
                    $"The configured OneDrive folder no longer exists: '{config.OneDrivePath}'. " +
                    "Delete config.json to run the setup wizard again on the next start.");
                return (1, true);
            }

            var now = DateTime.Now;
            var alreadyRunThisMonth = config.LastRunYear == now.Year && config.LastRunMonth == now.Month;

            if (alreadyRunThisMonth)
            {
                Logger.Info($"The procedure already ran this month ({now:MM/yyyy}). Nothing to do.");
                return (0, false);
            }

            var lastRunDescription = config.LastRunMonth == 0
                ? "never"
                : $"{config.LastRunMonth:00}/{config.LastRunYear}";

            Logger.Info($"Last run: {lastRunDescription}. Current month: {now:MM/yyyy}. Starting the procedure.");

            var result = FileArchiver.Run(config.OneDrivePath, config.DestinationRoot);

            config.LastRunYear = now.Year;
            config.LastRunMonth = now.Month;
            ConfigManager.Save(config);

            Logger.Info("Procedure completed successfully.");

            return (0, result.OldFilesFound > 0);
        }
        catch (Exception ex)
        {
            Logger.Error($"Unhandled error: {ex}");
            return (1, true);
        }
    }

#if DEBUG
    private static void PrintDebugBanner()
    {
        Console.WriteLine();
        Console.WriteLine("==================== DEBUG BUILD ====================");
        Console.WriteLine("This is a DEBUG build: no real changes will be made.");
        Console.WriteLine(" 1) No scheduled task will be registered in Windows Task Scheduler.");
        Console.WriteLine(" 2) Files will NOT be moved or copied.");
        Console.WriteLine(" 3) Cloud-only (OneDrive placeholder) files will NOT be downloaded.");
        Console.WriteLine("======================================================");
        Console.WriteLine();
    }
#endif
}
