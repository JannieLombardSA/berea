// UPDATE CHECK RESULT: the outcome of asking the update channel for the newest version.

namespace Berea.Core.Updates;

/// <summary>
/// What an update check found.
/// </summary>
public enum UpdateCheckStatus
{
    /// <summary>This device already has the newest version.</summary>
    UpToDate,

    /// <summary>A newer version can be installed.</summary>
    UpdateAvailable,

    /// <summary>The channel could not be reached or its answer could not be read; try again later.</summary>
    Failed,
}

/// <summary>
/// The outcome of an update check.
/// </summary>
/// <param name="Status">What was found.</param>
/// <param name="Update">The newer version when one is available; otherwise null.</param>
public sealed record UpdateCheckResult(UpdateCheckStatus Status, UpdateInfo? Update);
