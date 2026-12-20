// PLATFORM SERVICE: installs a downloaded update. Only Android can do this for now; on the desktop updates come
// later, and the default installer says so.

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
    /// Download, check and hand the update to the system's installer.
    /// </summary>
    /// <param name="update">The update to install.</param>
    /// <param name="progress">Receives the share downloaded, from 0 to 1; may be null.</param>
    /// <param name="cancellationToken">Stops the download.</param>
    /// <returns>What happened.</returns>
    Task<UpdateInstallResult> InstallAsync(
        UpdateInfo update, IProgress<double>? progress, CancellationToken cancellationToken);
}
