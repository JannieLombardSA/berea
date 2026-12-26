// THE APPLICATION'S START: builds the services, creates the shell and hands it to the platform, as a window on
// the desktop or as the single view on Android.

using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Berea.App.Services;
using Berea.App.ViewModels;
using Berea.App.Views;
using Berea.Core.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace Berea.App;

/// <summary>
/// The Berea application, shared by the Desktop and Android heads.
/// </summary>
public partial class App : Application
{
    /// <summary>
    /// The services the app was built with; set once the framework has started.
    /// </summary>
    private ServiceProvider? _services;

    /// <summary>
    /// Gets or sets the head's own platform services (for example how to read the system's animation setting).
    /// Each head sets this before the app starts; when it is left null, safe defaults are used.
    /// </summary>
    public static Action<IServiceCollection>? PlatformServices { get; set; }

    /// <summary>
    /// Load the application's XAML: the theme, the style file and the view pairs.
    /// </summary>
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    /// <summary>
    /// Build the services and show the shell, once Avalonia itself is ready.
    /// </summary>
    public override void OnFrameworkInitializationCompleted()
    {
        _services = AppServices.Build(PlatformServices);
        _services.GetRequiredService<IThemeSwitch>().Apply(_services.GetRequiredService<SettingsStore>().Load().Theme);

        // The share button is created by XAML, so it gets the platform's share service here, once.
        Controls.ShareButton.Service = _services.GetRequiredService<Berea.Core.Platform.IShareService>();
        ShellViewModel shell = _services.GetRequiredService<ShellViewModel>();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow { DataContext = shell };
            desktop.Exit += (_, _) => _services.Dispose();
        }
        else if (ApplicationLifetime is IActivityApplicationLifetime activity)
        {
            // Android can recreate the activity at any time (turning the phone, coming back from the background),
            // so it asks for a fresh view each time; the shell and its state stay the same.
            // Each new view is recorded, so the browser launcher can find the phone's screen (MainViewTracker).
            // A view asked for after the first means the screen was closed and opened again while the app stayed in
            // memory (turning the phone does not ask: the activity handles that itself), so the cards are dealt
            // afresh and the app opens on them, as after a fresh start.
            MainViewTracker views = _services.GetRequiredService<MainViewTracker>();
            activity.MainViewFactory = () =>
            {
                if (views.View is not null)
                {
                    shell.Reopen();
                }

                return views.View = CreateShellView(shell);
            };
        }
        else if (ApplicationLifetime is ISingleViewApplicationLifetime singleView)
        {
            singleView.MainView = _services.GetRequiredService<MainViewTracker>().View = CreateShellView(shell);
        }

        base.OnFrameworkInitializationCompleted();

        // The update check, if switched on, runs once the first screen is showing, so it never delays it.
        // Fire and forget is safe: the check catches its own failures and only updates the settings screen.
        _ = shell.StartAsync();
    }

    /// <summary>
    /// Create the shell view for platforms that show one view rather than a window.
    /// </summary>
    /// <param name="shell">The shell's view model.</param>
    /// <returns>The view, bound to the shell.</returns>
    private static ShellView CreateShellView(ShellViewModel shell)
    {
        return new ShellView { DataContext = shell };
    }
}
