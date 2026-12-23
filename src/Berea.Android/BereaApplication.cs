// ANDROID APPLICATION: the first Berea code Android runs. Registers the Android platform services (animation
// setting, share sheet, and in the Google Play build the update source), then hands over to the shared app. Avalonia 12 pattern: an [Application] class derived from AvaloniaAndroidApplication.

using Android.App;
using Android.Runtime;
using Avalonia;
using Avalonia.Android;
using Berea.Core.Platform;
using Microsoft.Extensions.DependencyInjection;

namespace Berea.Android;

/// <summary>
/// Berea's Android application.
/// </summary>
[Application]
public sealed class BereaApplication : AvaloniaAndroidApplication<App.App>
{
    /// <summary>
    /// Create the application object. Android calls this; Berea code never does.
    /// </summary>
    /// <param name="javaReference">The handle of the Java object Android created.</param>
    /// <param name="transfer">Who owns that handle.</param>
    public BereaApplication(nint javaReference, JniHandleOwnership transfer)
        : base(javaReference, transfer)
    {
    }

    /// <summary>
    /// Gets the camera cut-out, measured by the activity and read by the shared app.
    /// </summary>
    public AndroidScreenCutout Cutout { get; } = new();

    /// <summary>
    /// Register the Android platform services before the shared app starts.
    /// </summary>
    /// <param name="builder">Avalonia's application builder.</param>
    /// <returns>The builder, unchanged apart from the base class's own settings.</returns>
    protected override AppBuilder CustomizeAppBuilder(AppBuilder builder)
    {
        App.App.PlatformServices = services =>
        {
            services.AddSingleton<IReducedMotionSource, AndroidReducedMotionSource>();
#if BEREA_PLAY
            // The copy for Google Play: Play keeps it up to date, so it never looks for versions itself.
            services.AddSingleton(Berea.App.Services.UpdateSource.GooglePlay);
#endif
            services.AddSingleton<IShareService, AndroidShareService>();
#if !BEREA_PLAY
            // The GitHub copy downloads new versions through Android's downloader (the Play copy never does).
            services.AddSingleton<IDownloadService, AndroidDownloadService>();
#endif
            services.AddSingleton<IScreenCutout>(Cutout);
        };
        return base.CustomizeAppBuilder(builder);
    }
}
