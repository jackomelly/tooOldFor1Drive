namespace TooOldFor1Drive;

/// <summary>
/// Numeric summary of one run of the procedure.
/// </summary>
public sealed class ArchiveResult
{
    public int FilesScanned { get; set; }
    public int OldFilesFound { get; set; }
    public int FilesMoved { get; set; }
    public int FilesSkippedCloudError { get; set; }
    public int FilesSkippedMoveError { get; set; }
    public int FilesRenamedForCollision { get; set; }

    /// <summary>Candidate files that, in a Debug build, were only simulated and not actually moved.</summary>
    public int FilesSimulatedDebug { get; set; }

    /// <summary>Empty folders removed from the OneDrive tree after moving their files out.</summary>
    public int EmptyFoldersRemoved { get; set; }

    /// <summary>Empty folders that, in a Debug build, would have been removed (simulation only).</summary>
    public int EmptyFoldersSimulatedDebug { get; set; }

    /// <summary>Detailed list of moved (or simulated, in Debug) files, used for the final report.</summary>
    public List<MovedFileEntry> MovedFiles { get; } = [];
}

/// <summary>A single moved (or simulated) file, for the summary report.</summary>
public sealed record MovedFileEntry(string SourceRelativePath, string DestinationPath, bool WasSimulated);

/// <summary>
/// Procedure 1: scans the OneDrive folder and moves files whose last write time is older
/// than 10 years to the destination folder, keeping the same relative folder structure.
/// Folders that become empty after moving their files out are removed on the spot, folder
/// by folder, so that interrupting the application at any point never leaves the cleanup
/// half-done: everything already finished stays finished.
/// </summary>
public static class FileArchiver
{
    private const int OldAgeYears = 10;

    public static ArchiveResult Run(string oneDrivePath, string destinationRoot)
    {
        var result = new ArchiveResult();
        var cutoffDate = DateTime.Now.AddYears(-OldAgeYears);

        var normalizedOneDrive = Path.GetFullPath(oneDrivePath).TrimEnd(Path.DirectorySeparatorChar);
        var normalizedDestination = Path.GetFullPath(destinationRoot).TrimEnd(Path.DirectorySeparatorChar);

        Logger.Info($"Procedure started: scanning '{normalizedOneDrive}'. Threshold: last write time older than {cutoffDate:dd/MM/yyyy}.");

#if DEBUG
        Logger.InfoFileOnly("DEBUG build: candidate files will only be shown/logged, NOT actually moved, and cloud-only files will NOT be downloaded.");
#endif

        ProcessDirectory(normalizedOneDrive, normalizedOneDrive, normalizedDestination, cutoffDate, result, isRoot: true);

        Logger.Info(
            $"Scan completed. Files scanned: {result.FilesScanned}, old files found: {result.OldFilesFound}, " +
            $"moved: {result.FilesMoved}, simulated (Debug): {result.FilesSimulatedDebug}, skipped due to cloud errors: {result.FilesSkippedCloudError}, " +
            $"skipped due to move errors: {result.FilesSkippedMoveError}, renamed due to duplicates: {result.FilesRenamedForCollision}, " +
            $"empty folders removed: {result.EmptyFoldersRemoved}, empty folders simulated (Debug): {result.EmptyFoldersSimulatedDebug}.");

        var reportPath = MoveReportWriter.Write(result, Logger.LogDirectory);
        Logger.Info($"Moved-files report saved to '{reportPath}'.");

        return result;
    }

    /// <summary>
    /// Recursively processes one folder: first recurses into (and cleans up) its
    /// subfolders, then moves the old files found directly inside it, and finally - unless
    /// it is the OneDrive root itself - removes the folder if it has become completely
    /// empty. Doing the cleanup right here, as soon as a folder is finished, means an
    /// interruption at any point leaves already-finished folders correctly cleaned up,
    /// instead of relying on a separate cleanup pass at the very end.
    /// </summary>
    /// <returns>True if the folder is now empty and was removed (or simulated as removed in Debug).</returns>
    private static bool ProcessDirectory(
        string directoryPath,
        string normalizedOneDrive,
        string normalizedDestination,
        DateTime cutoffDate,
        ArchiveResult result,
        bool isRoot)
    {
        if (IsSameOrSubPath(normalizedDestination, directoryPath))
        {
            return false;
        }

        string[] subDirs;

        try
        {
            subDirs = Directory.GetDirectories(directoryPath);
        }
        catch (Exception ex)
        {
            Logger.WarnFileOnly($"Could not read subfolders of '{directoryPath}': {ex.Message}");
            subDirs = [];
        }

        var allSubDirsGone = true;

        foreach (var subDir in subDirs)
        {
            if (ShouldSkipDirectory(subDir))
            {
                // A skipped folder (junction/symlink, OneDrive internal folder) counts as
                // "content present": the parent is not considered empty.
                allSubDirsGone = false;
                continue;
            }

            if (!ProcessDirectory(subDir, normalizedOneDrive, normalizedDestination, cutoffDate, result, isRoot: false))
            {
                allSubDirsGone = false;
            }
        }

        string[] files;

        try
        {
            files = Directory.GetFiles(directoryPath);
        }
        catch (Exception ex)
        {
            Logger.WarnFileOnly($"Could not read files in folder '{directoryPath}': {ex.Message}");
            files = [];
        }

        var anyFileRemains = false;

        foreach (var filePath in files)
        {
            result.FilesScanned++;

            if (!ProcessFile(filePath, normalizedOneDrive, normalizedDestination, cutoffDate, result))
            {
                anyFileRemains = true;
            }
        }

        if (isRoot || !allSubDirsGone || anyFileRemains)
        {
            return false;
        }

#if DEBUG
        result.EmptyFoldersSimulatedDebug++;
        Logger.InfoFileOnly($"[DEBUG] Simulation: empty folder would be removed: '{directoryPath}'.");
        return true;
#else
        try
        {
            Directory.Delete(directoryPath);
            result.EmptyFoldersRemoved++;
            Logger.InfoFileOnly($"Removed empty folder: '{directoryPath}'.");
            return true;
        }
        catch (Exception ex)
        {
            Logger.WarnFileOnly($"Could not remove empty folder '{directoryPath}': {ex.Message}");
            return false;
        }
#endif
    }

    /// <summary>
    /// Processes a single file: if it is older than the cutoff, moves it (or, in Debug,
    /// only simulates the move). Returns whether the file is now gone from its original
    /// location (actually moved, or simulated as moved in Debug) - used by the caller to
    /// decide whether the containing folder has become empty.
    /// </summary>
    private static bool ProcessFile(
        string filePath,
        string normalizedOneDrive,
        string normalizedDestination,
        DateTime cutoffDate,
        ArchiveResult result)
    {
        FileInfo fileInfo;

        try
        {
            fileInfo = new FileInfo(filePath);
        }
        catch (Exception ex)
        {
            Logger.WarnFileOnly($"Could not read information for file '{filePath}': {ex.Message}");
            return false;
        }

        if (fileInfo.LastWriteTime >= cutoffDate)
        {
            return false;
        }

        result.OldFilesFound++;

        var relativePath = Path.GetRelativePath(normalizedOneDrive, filePath);
        Console.Write(relativePath);

        Logger.InfoFileOnly($"Old file found: '{filePath}' (last write time {fileInfo.LastWriteTime:dd/MM/yyyy}).");

        var isCloudOnly = NativeMethods.IsCloudOnlyPlaceholder(filePath);

#if DEBUG
        if (isCloudOnly)
        {
            Logger.InfoFileOnly($"[DEBUG] The file is cloud-only (OneDrive placeholder): download skipped, simulation only: '{filePath}'.");
        }

        var destinationPath = ResolveCollision(Path.Combine(normalizedDestination, relativePath), result);

        result.FilesSimulatedDebug++;
        result.MovedFiles.Add(new MovedFileEntry(relativePath, destinationPath, WasSimulated: true));
        Logger.InfoFileOnly($"[DEBUG] Simulation: NOT moved. Would have been moved to '{destinationPath}'.");
        Console.WriteLine();
        return true;
#else
        if (isCloudOnly)
        {
            Logger.InfoFileOnly($"The file is still cloud-only (OneDrive placeholder): attempting to download '{filePath}'.");

            if (!TryHydrateFile(filePath))
            {
                Logger.WarnFileOnly($"Download failed, file skipped: '{filePath}'.");
                result.FilesSkippedCloudError++;
                Console.WriteLine();
                return false;
            }

            Console.Write(" downloaded");
        }

        var destinationPath = ResolveCollision(Path.Combine(normalizedDestination, relativePath), result);

        try
        {
            var destinationDir = Path.GetDirectoryName(destinationPath);

            if (!string.IsNullOrEmpty(destinationDir))
            {
                Directory.CreateDirectory(destinationDir);
            }

            File.Move(filePath, destinationPath);
            result.FilesMoved++;
            result.MovedFiles.Add(new MovedFileEntry(relativePath, destinationPath, WasSimulated: false));
            Logger.InfoFileOnly($"Moved: '{filePath}' -> '{destinationPath}'.");
            Console.Write(" moved");
            return true;
        }
        catch (Exception ex)
        {
            Logger.WarnFileOnly($"Move failed for '{filePath}': {ex.Message}");
            result.FilesSkippedMoveError++;
            return false;
        }
        finally
        {
            Console.WriteLine();
        }
#endif
    }

    /// <summary>
    /// Forces the full download of a OneDrive online-only file by opening it for reading:
    /// OneDrive's Cloud Filter driver performs hydration synchronously and transparently.
    /// </summary>
    private static bool TryHydrateFile(string filePath)
    {
        try
        {
            using var stream = new FileStream(
                filePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                bufferSize: 1024 * 1024,
                FileOptions.SequentialScan);

            stream.CopyTo(Stream.Null);
            return true;
        }
        catch (Exception ex)
        {
            Logger.WarnFileOnly($"Error while downloading file '{filePath}': {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// If a file with the same name already exists in the destination folder, computes an
    /// alternative name by adding a counter, so that data is never lost.
    /// </summary>
    private static string ResolveCollision(string destinationPath, ArchiveResult result)
    {
        if (!File.Exists(destinationPath))
        {
            return destinationPath;
        }

        var directory = Path.GetDirectoryName(destinationPath) ?? string.Empty;
        var fileNameNoExt = Path.GetFileNameWithoutExtension(destinationPath);
        var extension = Path.GetExtension(destinationPath);

        var counter = 1;
        string candidate;

        do
        {
            candidate = Path.Combine(directory, $"{fileNameNoExt} ({counter}){extension}");
            counter++;
        }
        while (File.Exists(candidate));

        result.FilesRenamedForCollision++;
        Logger.WarnFileOnly($"A file already exists at '{destinationPath}': using '{candidate}' instead.");
        return candidate;
    }

    private static bool ShouldSkipDirectory(string directoryPath)
    {
        try
        {
            var attributes = File.GetAttributes(directoryPath);

            if (attributes.HasFlag(FileAttributes.ReparsePoint))
            {
                // Avoids junctions/symlinks and potential infinite loops.
                return true;
            }

            var name = Path.GetFileName(directoryPath);

            if (name.StartsWith('.') && attributes.HasFlag(FileAttributes.Hidden) && attributes.HasFlag(FileAttributes.System))
            {
                // Internal folders used by OneDrive for synchronization.
                return true;
            }
        }
        catch
        {
            return true;
        }

        return false;
    }

    private static bool IsSameOrSubPath(string basePath, string candidatePath)
    {
        var baseFull = Path.GetFullPath(basePath).TrimEnd(Path.DirectorySeparatorChar);
        var candidateFull = Path.GetFullPath(candidatePath).TrimEnd(Path.DirectorySeparatorChar);

        return string.Equals(baseFull, candidateFull, StringComparison.OrdinalIgnoreCase)
            || candidateFull.StartsWith(baseFull + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }
}
