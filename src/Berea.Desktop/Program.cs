// DESKTOP START-UP: registers the desktop platform services, then starts Berea in a window.

using Avalonia;
using Berea.App;
using Berea.Core.Platform;
using Berea.Core.Updates;
using Microsoft.Extensions.DependencyInjection;

namespace Berea.Desktop;

/// <summary>
/// The desktop entry point.
/// </summary>
public static class Program
{
    /// <summary>
    /// Start Berea.
    /// </summary>
    /// <param name="args">Command-line arguments, passed on to Avalonia.</param>
    /// <remarks>
    /// Nothing from Avalonia may be used before <c>StartWithClassicDesktopLifetime</c>: the framework is not set up
    /// until then.
    /// </remarks>
    [STAThread]
    public static void Main(string[] args)
    {
        App.App.PlatformServices = services =>
        {
            services.AddSingleton<IReducedMotionSource, DesktopReducedMotionSource>();

            // Linux updates itself from its own channel, like Android does from version.json. Windows keeps the
            // default installer until it has its own.
            if (OperatingSystem.IsLinux())
            {
                services.AddSingleton(provider => new UpdateChecker(
                    provider.GetRequiredService<HttpClient>(), UpdateChecker.TrialLinuxChannel));
                services.AddSingleton<IUpdateInstaller, LinuxUpdateInstaller>();
            }
        };
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    /// <summary>
    /// Configure Avalonia for the desktop. Also used by the XAML previewer in the editor.
    /// </summary>
    /// <returns>The configured application builder.</returns>
    public static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder.Configure<App.App>()
            .UsePlatformDetect()
            .LogToTrace();
    }
}
