// ANDROID ACTIVITY: the screen Android opens when Berea's icon is tapped. In Avalonia 12 it inherits the plain
// AvaloniaMainActivity; the view itself comes from the shared app (App.MainViewFactory).

using Android.App;
using Android.Content.PM;
using Avalonia.Android;

namespace Berea.Android;

/// <summary>
/// Berea's only Android screen.
/// </summary>
[Activity(
    Label = "Berea",
    Theme = "@style/MyTheme.NoActionBar",
    Icon = "@drawable/icon",
    MainLauncher = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode)]
public sealed class MainActivity : AvaloniaMainActivity
{
}
