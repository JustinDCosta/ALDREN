namespace Aldren.Contracts;

/// <summary>One download first-run setup offers, and whether it's already in the model folder.</summary>
public sealed record SetupAsset(string Id, string Title, long Bytes, bool Present);

/// <summary>What first-run setup shows: the hardware, the tier it implies, the model folder and what's missing in it.</summary>
/// <param name="Tier">"gpu" or "cpu".</param>
/// <param name="TierReason">One sentence: why this tier ("RTX 3060 Laptop GPU with 6 GB").</param>
/// <param name="SuggestedFolder">The default, or a folder on the fixed drive with the most free space when the default's drive is short.</param>
/// <param name="FreeBytes">Free space on the chosen folder's drive; -1 when it can't be read.</param>
/// <param name="WakeWordAvailable">The wake-word model is in the model folder (it isn't part of the public download).</param>
public sealed record SetupInfo(
    string Tier,
    string TierReason,
    string ModelFolder,
    string SuggestedFolder,
    long FreeBytes,
    IReadOnlyList<SetupAsset> Assets,
    bool WakeWordAvailable,
    bool Installed,
    string Version);

/// <summary>The model download's progress, polled by setup.</summary>
/// <param name="Done">Everything is downloaded, checked and unpacked.</param>
/// <param name="Error">Why it stopped, or null.</param>
public sealed record DownloadProgress(bool Running, bool Done, string? Error, string Current, int Index, int Count, long Received, long Total);

/// <summary>An installed copy's update state.</summary>
/// <param name="Available">The newer version that's downloaded and ready, or null.</param>
public sealed record UpdateState(bool Installed, string Current, string? Available, string? Message);
