// ANDROID APPLICATION: the first Berea code Android runs. Registers the Android platform services (animation
// setting, update installer, share sheet), then hands over to the shared app. Avalonia 12 pattern: an [Application] class derived from AvaloniaAndroidApplication.

using Android.App;
using Android.Runtime;
using Avalonia;
using Avalonia.Android;
using Berea.Core.Platform;
using Berea.Core.Updates;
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
            services.AddSingleton<IUpdateInstaller, AndroidUpdateInstaller>();
            services.AddSingleton<IShareService, AndroidShareService>();
            services.AddSingleton<IScreenCutout>(Cutout);
        };
        return base.CustomizeAppBuilder(builder);
    }
}
