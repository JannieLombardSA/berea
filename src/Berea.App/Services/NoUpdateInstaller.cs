// DEFAULT UPDATE INSTALLER: for platforms that cannot install updates from inside Berea yet (the desktop).

using Berea.Core.Updates;

namespace Berea.App.Services;

/// <summary>
/// Says that updates cannot be installed from inside Berea on this platform.
/// </summary>
public sealed class NoUpdateInstaller : IUpdateInstaller
{
    /// <inheritdoc />
    public bool IsSupported => false;

    /// <inheritdoc />
    public Task<UpdateInstallResult> InstallAsync(
        UpdateInfo update, IProgress<double>? progress, CancellationToken cancellationToken)
    {
        return Task.FromResult(UpdateInstallResult.NotSupported);
    }
}
