// LINUX UPDATE INSTALLER: the Linux counterpart of the Android installer. It downloads the new archive into Berea's
// install folder, checks its SHA-256, puts the new program in place (ProgramFolderUpdate) and starts it, then
// closes this copy. Everything stays in the user's own home folder, so no password is asked. Only a copy installed
// by install.sh updates itself; a copy run straight from a download is never overwritten.

using System.Diagnostics;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using Berea.Core.Updates;

namespace Berea.Desktop;

/// <summary>
/// Installs updates on Linux.
/// </summary>
/// <param name="downloader">Downloads and checks the archive.</param>
public sealed class LinuxUpdateInstaller(UpdateDownloader downloader) : IUpdateInstaller
{
    /// <summary>How long the "updated, starting again" message shows before this copy closes.</summary>
    private static readonly TimeSpan CloseDelay = TimeSpan.FromSeconds(2);

    /// <summary>The install folder, or null when this copy may not update itself.</summary>
    private readonly string? _installFolder = ProgramFolderUpdate.FindInstallFolder(AppContext.BaseDirectory);

    /// <inheritdoc />
    public bool IsSupported => _installFolder is not null;

    /// <inheritdoc />
    public async Task<UpdateInstallResult> InstallAsync(
        UpdateInfo update, IProgress<double>? progress, CancellationToken cancellationToken)
    {
        if (_installFolder is null)
        {
            return UpdateInstallResult.NotSupported;
        }

        // Downloaded inside the install folder, so the unpacked program is moved, not copied, into place.
        string archive = Path.Combine(_installFolder, "Berea-update.tar.gz");
        bool ok = await downloader.DownloadAndVerifyAsync(update, archive, progress, cancellationToken)
            .ConfigureAwait(false);
        if (!ok)
        {
            return UpdateInstallResult.DownloadFailed;
        }

        string program;
        try
        {
            program = await ProgramFolderUpdate.ApplyAsync(archive, _installFolder, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (InvalidDataException)
        {
            return UpdateInstallResult.DownloadFailed;
        }
        finally
        {
            File.Delete(archive);
        }

        // The new version starts alongside, then this one closes once the user has seen the message.
        Process.Start(new ProcessStartInfo(program) { UseShellExecute = false })?.Dispose();
        _ = CloseSoonAsync();
        return UpdateInstallResult.Restarting;
    }

    /// <summary>
    /// Close this copy of Berea after a short pause.
    /// </summary>
    /// <returns>A task that finishes when the app has been asked to close.</returns>
    private static async Task CloseSoonAsync()
    {
        await Task.Delay(CloseDelay).ConfigureAwait(false);
        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                desktop.Shutdown();
            }
        });
    }
}
