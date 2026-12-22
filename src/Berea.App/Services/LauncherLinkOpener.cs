// LINK OPENER: opens a web page through Avalonia's launcher, which hands it to the phone's or computer's own browser.
// It finds the app's window (desktop) or view (phone) to ask, because the launcher belongs to it.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;

namespace Berea.App.Services;

/// <summary>
/// Opens web pages in the system's browser.
/// </summary>
public sealed class LauncherLinkOpener : ILinkOpener
{
    /// <inheritdoc />
    public async Task<bool> OpenAsync(Uri address)
    {
        ArgumentNullException.ThrowIfNull(address);
        TopLevel? top = Application.Current?.ApplicationLifetime switch
        {
            IClassicDesktopStyleApplicationLifetime desktop => desktop.MainWindow,
            ISingleViewApplicationLifetime single => TopLevel.GetTopLevel(single.MainView),
            _ => null,
        };
        return top is not null && await top.Launcher.LaunchUriAsync(address).ConfigureAwait(true);
    }
}
