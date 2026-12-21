// PLATFORM SERVICE: installs a downloaded update. Android hands it to the phone's installer; Linux replaces its own
// program folder and starts again. Other platforms (Windows, for now) use the default installer, which says so.

namespace Berea.Core.Updates;

/// <summary>
/// What happened when an update was handed to the platform.
/// </summary>
public enum UpdateInstallResult
{
    /// <summary>The system's installer is open; the user confirms the update there.</summary>
    InstallerOpened,

    /// <summary>Berea may not install apps yet: the system's setting for that was opened for the user.</summary>
    PermissionNeeded,

    /// <summary>The download failed or the file did not match its checksum; nothing was installed.</summary>
    DownloadFailed,

    /// <summary>The update is installed and the new version is starting; this one closes.</summary>
    Restarting,

    /// <summary>This platform cannot install updates from inside Berea.</summary>
    NotSupported,
}

/// <summary>
/// Installs an update on this platform.
/// </summary>
public interface IUpdateInstaller
{
    /// <summary>Gets a value indicating whether this platform can install updates from inside Berea.</summary>
    bool IsSupported { get; }

    /// <summary>
    /// Download, check and install the update.
    /// </summary>
    /// <param name="update">The update to install.</param>
    /// <param name="progress">Receives the share downloaded, from 0 to 1; may be null.</param>
    /// <param name="cancellationToken">Stops the download.</param>
    /// <returns>What happened.</returns>
    Task<UpdateInstallResult> InstallAsync(
        UpdateInfo update, IProgress<double>? progress, CancellationToken cancellationToken);
}
