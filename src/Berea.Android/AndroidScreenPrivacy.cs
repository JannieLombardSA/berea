// ANDROID SCREEN PRIVACY: while a study with the person's notes is open, or whenever the lock is on, the window is
// marked secure: Android then leaves it out of screenshots and screen recordings, and shows a blank card for it among
// the recent apps.

using Android.App;
using Android.Views;
using Berea.Core.Platform;

namespace Berea.Android;

/// <summary>
/// Sets the window's secure flag.
/// </summary>
public sealed class AndroidScreenPrivacy : IScreenPrivacy
{
    /// <summary>Whether the screen should be private now, kept so a new activity (after a turn) gets it too.</summary>
    private bool _isPrivate;

    /// <summary>The activity on screen, once it has started.</summary>
    private WeakReference<Activity>? _activity;

    /// <inheritdoc />
    public void SetPrivate(bool isPrivate)
    {
        _isPrivate = isPrivate;
        Apply();
    }

    /// <summary>
    /// Called by the activity when it is created, so the flag follows it.
    /// </summary>
    /// <param name="activity">The activity.</param>
    public void Attach(Activity activity)
    {
        _activity = new WeakReference<Activity>(activity);
        Apply();
    }

    /// <summary>
    /// Set or clear the flag on the activity's window.
    /// </summary>
    private void Apply()
    {
        if (_activity is null || !_activity.TryGetTarget(out Activity? activity) || activity.Window is not { } window)
        {
            return;
        }

        if (_isPrivate)
        {
            window.SetFlags(WindowManagerFlags.Secure, WindowManagerFlags.Secure);
        }
        else
        {
            window.ClearFlags(WindowManagerFlags.Secure);
        }
    }
}
