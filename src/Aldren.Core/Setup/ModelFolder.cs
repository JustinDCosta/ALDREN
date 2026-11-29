using Aldren.Common;
using Aldren.Contracts;

namespace Aldren.Core.Setup;

/// <summary>
/// Where llama.cpp, the models and the voice models live (Phase 10, ADR-0015): <c>ALDREN_DATA_ROOT</c>, then the folder
/// chosen in first-run setup, then a Models folder next to the database.
/// </summary>
public static class ModelFolder
{
    public const string EnvironmentVariable = "ALDREN_DATA_ROOT";

    /// <summary>Room to spare on top of the downloads before a drive counts as big enough.</summary>
    private const long Headroom = 2L * 1024 * 1024 * 1024;

    public static string Default(AldrenPaths paths) => Path.Combine(paths.DataDirectory, "Models");

    public static string Resolve(AldrenSettings settings, AldrenPaths paths, string? environment = null)
    {
        environment ??= Environment.GetEnvironmentVariable(EnvironmentVariable);
        if (!string.IsNullOrWhiteSpace(environment))
        {
            return environment;
        }

        return settings.Setup.ModelFolder is { Length: > 0 } chosen ? chosen : Default(paths);
    }

    /// <summary>The default folder, unless its drive is short of space: then AldrenData on the fixed drive with the most free space.</summary>
    public static string Suggest(AldrenPaths paths, long neededBytes)
    {
        var fallback = Default(paths);
        var free = FreeBytes(fallback);
        if (free < 0 || free >= neededBytes + Headroom)
        {
            return fallback;
        }

        var best = DriveInfo.GetDrives()
            .Where(d => d.DriveType == DriveType.Fixed && d.IsReady)
            .OrderByDescending(d => d.AvailableFreeSpace)
            .FirstOrDefault();
        return best is null || best.AvailableFreeSpace <= free ? fallback : Path.Combine(best.RootDirectory.FullName, "AldrenData");
    }

    /// <summary>Free bytes on the folder's drive, or -1 when it can't be read.</summary>
    public static long FreeBytes(string folder)
    {
        try
        {
            var root = Path.GetPathRoot(Path.GetFullPath(folder));
            return string.IsNullOrEmpty(root) ? -1 : new DriveInfo(root).AvailableFreeSpace;
        }
        catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException)
        {
            return -1;
        }
    }
}
