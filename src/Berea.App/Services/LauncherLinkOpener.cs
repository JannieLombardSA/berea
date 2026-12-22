// LINK OPENER: opens a web address through Avalonia's launcher, which hands it to the phone's or computer's own
// browser (a page opens; a file such as the new APK downloads). It needs the app's window (desktop) or the view the
// phone is showing, because the launcher belongs to it. On Android the lifetime's MainView stays empty (Berea gives
// Avalonia a view factory), so the phone's view comes from the MainViewTracker the app keeps up to date.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;

namespace Berea.App.Services;

/// <summary>
/// Opens web addresses in the system's browser.
/// </summary>
/// <param name="views">The view the phone is showing; unused on the desktop.</param>
public sealed class LauncherLinkOpener(MainViewTracker views) : ILinkOpener
{
    /// <inheritdoc />
    public async Task<bool> OpenAsync(Uri address)
    {
        ArgumentNullException.ThrowIfNull(address);
        TopLevel? top = Application.Current?.ApplicationLifetime switch
        {
            IClassicDesktopStyleApplicationLifetime desktop => desktop.MainWindow,
            _ => TopLevel.GetTopLevel(views.View),
        };
        return top is not null && await top.Launcher.LaunchUriAsync(address).ConfigureAwait(true);
    }
}
