using System.Runtime.InteropServices;

namespace TooOldFor1Drive;

/// <summary>
/// Access to Win32 file attributes not exposed by System.IO.FileAttributes, needed to
/// recognize OneDrive "online-only" files (not yet downloaded to the local disk).
/// </summary>
internal static class NativeMethods
{
    private const uint InvalidFileAttributes = 0xFFFFFFFF;

    // Flags not present in System.IO.FileAttributes but returned by GetFileAttributes for
    // files managed by the Cloud Filter driver (OneDrive Files On-Demand).
    private const uint FileAttributeRecallOnDataAccess = 0x00400000;
    private const uint FileAttributeRecallOnOpen = 0x00040000;
    private const uint FileAttributeOffline = 0x00001000;

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern uint GetFileAttributesW(string lpFileName);

    /// <summary>
    /// Indicates whether the file is a OneDrive placeholder that has not been fully
    /// downloaded yet (online-only).
    /// </summary>
    public static bool IsCloudOnlyPlaceholder(string path)
    {
        var attributes = GetFileAttributesW(path);

        if (attributes == InvalidFileAttributes)
        {
            return false;
        }

        return (attributes & FileAttributeRecallOnDataAccess) != 0
            || (attributes & FileAttributeRecallOnOpen) != 0
            || (attributes & FileAttributeOffline) != 0;
    }
}
