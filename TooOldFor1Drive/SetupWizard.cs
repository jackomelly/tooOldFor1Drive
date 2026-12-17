using System.Globalization;

namespace TooOldFor1Drive;

/// <summary>
/// Interactive wizard run on first start to collect the initial configuration.
/// </summary>
public static class SetupWizard
{
    private static readonly string DefaultDestinationRoot = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "TooOldFor1Drive");

    private const string DefaultDailyRunTime = "09:00";

    public static AppConfig RunFirstTimeSetup()
    {
        Console.WriteLine("=== TooOldFor1Drive - first run ===");
        Console.WriteLine("This wizard collects the information needed for the application to work.");
        Console.WriteLine();

        var oneDrivePath = AskOneDrivePath();
        var destinationRoot = AskDestinationRoot();
        var dailyRunTime = AskDailyRunTime();

        Console.WriteLine();
        Console.WriteLine("Configuration completed:");
        Console.WriteLine($" - OneDrive folder: {oneDrivePath}");
        Console.WriteLine($" - Destination folder: {destinationRoot}");
        Console.WriteLine($" - Daily check time: {dailyRunTime}");
        Console.WriteLine();

        return new AppConfig
        {
            OneDrivePath = oneDrivePath,
            DestinationRoot = destinationRoot,
            DailyRunTime = dailyRunTime,
            LastRunYear = 0,
            LastRunMonth = 0,
        };
    }

    private static string AskOneDrivePath()
    {
        var detected = OneDriveLocator.GetDefaultPath();

        while (true)
        {
            if (!string.IsNullOrWhiteSpace(detected) && Directory.Exists(detected))
            {
                Console.WriteLine($"Automatically detected OneDrive folder: {detected}");
                Console.Write("Is this correct? [Y/n]: ");
                var answer = Console.ReadLine()?.Trim().ToLowerInvariant();

                if (IsYes(answer))
                {
                    return detected;
                }
            }
            else if (detected is not null)
            {
                Console.WriteLine($"The detected path ('{detected}') does not exist.");
            }
            else
            {
                Console.WriteLine("Could not automatically detect the OneDrive folder ('OneDrive' environment variable not found).");
            }

            Console.Write("Enter the full path of the OneDrive folder to scan: ");
            var custom = Console.ReadLine()?.Trim().Trim('"');

            if (!string.IsNullOrWhiteSpace(custom) && Directory.Exists(custom))
            {
                return custom;
            }

            Console.WriteLine("Invalid or non-existent path, please try again.");
            detected = null;
        }
    }

    private static string AskDestinationRoot()
    {
        Console.WriteLine();

        while (true)
        {
            Console.Write($"Destination root folder for files that are too old [press Enter for the default: {DefaultDestinationRoot}]: ");
            var input = Console.ReadLine()?.Trim().Trim('"');
            var root = string.IsNullOrWhiteSpace(input) ? DefaultDestinationRoot : input;

            try
            {
                Directory.CreateDirectory(root);
                return Path.GetFullPath(root);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Could not use/create folder '{root}': {ex.Message}. Please try again.");
            }
        }
    }

    private static string AskDailyRunTime()
    {
        Console.WriteLine();
        Console.Write($"At what time should the daily check run? [press Enter for the default: {DefaultDailyRunTime}]: ");
        var input = Console.ReadLine()?.Trim();

        if (string.IsNullOrWhiteSpace(input))
        {
            return DefaultDailyRunTime;
        }

        if (TimeSpan.TryParseExact(input, @"hh\:mm", CultureInfo.InvariantCulture, out _))
        {
            return input;
        }

        Console.WriteLine($"Unrecognized format (expected HH:mm), using the default {DefaultDailyRunTime}.");
        return DefaultDailyRunTime;
    }

    private static bool IsYes(string? answer)
    {
        return string.IsNullOrEmpty(answer)
            || answer is "y" or "yes";
    }
}
