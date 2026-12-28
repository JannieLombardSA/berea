// ANDROID ACTIVITY: the screen Android opens when Berea's icon is tapped. In Avalonia 12 it inherits the plain
// AvaloniaMainActivity; the view itself comes from the shared app (App.MainViewFactory).
//
// Berea runs full screen ("sticky immersive"): the status and navigation bars are hidden, and a swipe from the top
// or bottom edge shows them for a moment. The left and right edges belong to Berea, so a sideways swipe to turn a
// card is never taken for Android's back gesture and the app does not close by accident. The swipe up from the
// bottom always still goes home: Android does not let an app take that away, and Berea would not want to.
//
// It also tells the phone-lock service (AndroidAppLock) when Waterpoort comes and goes, and gives it and the screen
// privacy (AndroidScreenPrivacy) the activity they work with.

using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Views;
using Avalonia.Android;
using AndroidRect = Android.Graphics.Rect;

namespace Berea.Android;

/// <summary>
/// Berea's only Android screen.
/// </summary>
[Activity(
    Label = "Waterpoort",
    Theme = "@style/MyTheme.NoActionBar",
    Icon = "@drawable/icon",
    MainLauncher = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode)]
public sealed class MainActivity : AvaloniaMainActivity
{
    /// <summary>
    /// How wide each side edge is that Berea keeps from the back gesture, in density-independent pixels. Android's
    /// own back-gesture zone is narrower than this on every phone's default setting.
    /// </summary>
    private const int EdgeWidthDp = 48;

    /// <summary>
    /// Android's WindowInsetsController.BEHAVIOR_SHOW_TRANSIENT_BARS_BY_SWIPE: a swipe from an edge shows the bars
    /// for a moment, then they hide again by themselves.
    /// </summary>
    private const int ShowTransientBarsBySwipe = 2;

    /// <summary>
    /// Set up the screen: full screen, and the side edges kept for Berea whenever the screen is laid out.
    /// </summary>
    /// <param name="savedInstanceState">Android's saved state, passed on.</param>
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        if (Application is BereaApplication app)
        {
            app.AppLock.Attach(this);
            app.ScreenPrivacy.Attach(this);
        }

        EnterFullScreen();
        View? decor = Window?.DecorView;
        if (decor is not null)
        {
            decor.LayoutChange += (_, _) =>
            {
                KeepSideEdges(decor);
                MeasureCutout(decor);
            };
        }
    }

    /// <summary>
    /// Waterpoort comes into sight: the lock decides whether it was away long enough to lock again.
    /// </summary>
    protected override void OnStart()
    {
        base.OnStart();
        (Application as BereaApplication)?.AppLock.OnStarted();
    }

    /// <summary>
    /// Waterpoort is in front: the unlock screen may be shown now.
    /// </summary>
    protected override void OnResume()
    {
        base.OnResume();
        (Application as BereaApplication)?.AppLock.OnResumed();
    }

    /// <summary>
    /// Waterpoort is no longer in front.
    /// </summary>
    protected override void OnPause()
    {
        (Application as BereaApplication)?.AppLock.OnPaused();
        base.OnPause();
    }

    /// <summary>
    /// Waterpoort went out of sight; turning the phone does not count.
    /// </summary>
    protected override void OnStop()
    {
        (Application as BereaApplication)?.AppLock.OnStopped(IsChangingConfigurations);
        base.OnStop();
    }

    /// <summary>
    /// The older unlock screen's answer (Android 7 to 9), passed on to the lock.
    /// </summary>
    /// <param name="requestCode">Which request it answers.</param>
    /// <param name="resultCode">Whether the person unlocked.</param>
    /// <param name="data">Not used.</param>
    protected override void OnActivityResult(int requestCode, Result resultCode, global::Android.Content.Intent? data)
    {
        base.OnActivityResult(requestCode, resultCode, data);
        if (requestCode == AndroidAppLock.ConfirmRequest)
        {
            (Application as BereaApplication)?.AppLock.OnConfirmResult(resultCode == Result.Ok);
        }
    }

    /// <summary>
    /// Go full screen again when Berea comes back, e.g. after the share sheet or the installer.
    /// </summary>
    /// <param name="hasFocus">Whether Berea now has the focus.</param>
    public override void OnWindowFocusChanged(bool hasFocus)
    {
        base.OnWindowFocusChanged(hasFocus);
        if (hasFocus)
        {
            EnterFullScreen();
        }
    }

    /// <summary>
    /// Keep the left and right edges, the full height of the screen, from Android's back gesture. Android limits
    /// this to 200 dp of height on each edge, except while the bars are hidden in sticky immersive mode, which is
    /// how Berea runs. Android 10 (API 29) and later; older phones have no back gesture.
    /// </summary>
    /// <param name="view">The window's top view.</param>
    private static void KeepSideEdges(View view)
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(29) || view.Resources?.DisplayMetrics is not { } metrics)
        {
            return;
        }

        int edge = (int)(EdgeWidthDp * metrics.Density);
        view.SystemGestureExclusionRects =
        [
            new AndroidRect(0, 0, edge, view.Height),
            new AndroidRect(view.Width - edge, 0, view.Width, view.Height),
        ];
    }

    /// <summary>
    /// Measure how far a camera cut-out reaches down from the top, and pass it to the app, which keeps only that
    /// strip clear. Android 9 (API 28) and later; older phones have no cut-out support and get 0.
    /// </summary>
    /// <param name="view">The window's top view.</param>
    private void MeasureCutout(View view)
    {
        if (Application is not BereaApplication app || view.Resources?.DisplayMetrics is not { } metrics)
        {
            return;
        }

        int pixels = OperatingSystem.IsAndroidVersionAtLeast(28)
            ? view.RootWindowInsets?.DisplayCutout?.SafeInsetTop ?? 0
            : 0;
        app.Cutout.Update(pixels / metrics.Density);
    }

    /// <summary>
    /// Hide the status and navigation bars, sticky: an edge swipe shows them for a moment.
    /// </summary>
    private void EnterFullScreen()
    {
        if (Window is not { } window)
        {
            return;
        }

        // Draw into the camera cut-out's strip too, so no empty band is left at the top; the shell keeps its own
        // content clear of the cut-out itself (ShellView, safe area). Android 9 (API 28) and later.
        if (OperatingSystem.IsAndroidVersionAtLeast(28) && window.Attributes is { } attributes)
        {
            attributes.LayoutInDisplayCutoutMode = LayoutInDisplayCutoutMode.ShortEdges;
            window.Attributes = attributes;
        }

        if (OperatingSystem.IsAndroidVersionAtLeast(30))
        {
            if (window.InsetsController is { } controller)
            {
                controller.SystemBarsBehavior = ShowTransientBarsBySwipe;
                controller.Hide(WindowInsets.Type.SystemBars());
            }

            return;
        }

        // Android 7 to 10 (API 24–29) only have the older flags. They are marked obsolete from API 30, which this
        // branch never reaches.
#pragma warning disable CA1422, CS0618
        window.DecorView.SystemUiVisibility = (StatusBarVisibility)(int)(
            SystemUiFlags.ImmersiveSticky | SystemUiFlags.Fullscreen | SystemUiFlags.HideNavigation
            | SystemUiFlags.LayoutStable | SystemUiFlags.LayoutFullscreen | SystemUiFlags.LayoutHideNavigation);
#pragma warning restore CA1422, CS0618
    }
}
