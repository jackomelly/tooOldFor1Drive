using System.Text;

namespace TooOldFor1Drive;

/// <summary>
/// At the end of the procedure, writes a report file named "yyyyMMdd.log" (e.g. 20261217.log)
/// that summarizes every file moved (or simulated, in Debug) during the run.
/// </summary>
public static class MoveReportWriter
{
    public static string Write(ArchiveResult result, string logDirectory)
    {
        Directory.CreateDirectory(logDirectory);
        var reportPath = Path.Combine(logDirectory, $"{DateTime.Now:yyyyMMdd}.log");

        var report = new StringBuilder();
        report.AppendLine($"TooOldFor1Drive procedure report - {DateTime.Now:dd/MM/yyyy HH:mm:ss}");
        report.AppendLine(new string('=', 70));
        report.AppendLine($"Files scanned:                      {result.FilesScanned}");
        report.AppendLine($"Files older than 10 years found:    {result.OldFilesFound}");
        report.AppendLine($"Files moved:                        {result.FilesMoved}");

        if (result.FilesSimulatedDebug > 0)
        {
            report.AppendLine($"Files simulated (Debug build):      {result.FilesSimulatedDebug}");
        }

        report.AppendLine($"Files skipped (cloud download failed): {result.FilesSkippedCloudError}");
        report.AppendLine($"Files skipped (move error):         {result.FilesSkippedMoveError}");
        report.AppendLine($"Files renamed due to duplicates:    {result.FilesRenamedForCollision}");
        report.AppendLine($"Empty folders removed:              {result.EmptyFoldersRemoved}");

        if (result.EmptyFoldersSimulatedDebug > 0)
        {
            report.AppendLine($"Empty folders simulated (Debug build): {result.EmptyFoldersSimulatedDebug}");
        }

        report.AppendLine();

        if (result.MovedFiles.Count == 0)
        {
            report.AppendLine("No files were moved during this run.");
        }
        else
        {
            report.AppendLine("List of moved files:");
            report.AppendLine(new string('-', 70));

            foreach (var entry in result.MovedFiles)
            {
                var prefix = entry.WasSimulated ? "[SIMULATED - DEBUG] " : string.Empty;
                report.AppendLine($"{prefix}{entry.SourceRelativePath}");
                report.AppendLine($"    -> {entry.DestinationPath}");
            }
        }

        File.WriteAllText(reportPath, report.ToString());
        return reportPath;
    }
}
