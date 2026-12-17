namespace TooOldFor1Drive;

/// <summary>
/// Locates the logged-in user's OneDrive folder via the standard environment variable.
/// </summary>
public static class OneDriveLocator
{
    /// <summary>
    /// Returns the path from the "OneDrive" environment variable, or null if it is not set.
    /// </summary>
    public static string? GetDefaultPath()
    {
        var path = Environment.GetEnvironmentVariable("OneDrive");
        return string.IsNullOrWhiteSpace(path) ? null : path;
    }
}
