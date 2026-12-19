using System.Runtime.InteropServices;

namespace RoslynPad.Build;

/// <summary>
/// Detects the marker browsers and mail clients attach to downloaded files: Mark-of-the-Web on Windows,
/// the quarantine attribute on macOS. Linux has no equivalent, and tools like git or curl set neither.
/// </summary>
internal static partial class DownloadMark
{
    public static bool IsPresent(string path) =>
        OperatingSystem.IsWindows()
            ? HasUntrustedZone(path)
            : OperatingSystem.IsMacOS() && GetXAttr(path, "com.apple.quarantine", 0, 0, 0, 0) >= 0;

    private static bool HasUntrustedZone(string path)
    {
        string[] lines;
        try
        {
            lines = File.ReadAllLines(path + ":Zone.Identifier");
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            return false;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // The mark exists but can't be read: fail closed.
            return true;
        }

        return IsUntrustedZone(lines);
    }

    // Zones 3 (Internet) and 4 (Restricted Sites) are the ones Windows itself treats as untrusted;
    // a stream without a readable ZoneId fails closed.
    private static bool IsUntrustedZone(IEnumerable<string> zoneIdentifierLines) =>
        zoneIdentifierLines
            .Select(line => line.Split('=', 2))
            .FirstOrDefault(pair => pair.Length == 2 && pair[0].Trim().Equals("ZoneId", StringComparison.OrdinalIgnoreCase))
            is not [_, var value] || !int.TryParse(value.Trim(), out var zone) || zone >= 3;

    [LibraryImport("libc", EntryPoint = "getxattr", StringMarshalling = StringMarshalling.Utf8)]
    private static partial nint GetXAttr(string path, string name, nint value, nuint size, uint position, int options);
}
