// ANDROID REDUCED MOTION: reads Android's "Remove animations" setting (Settings > Accessibility), which sets the
// system's animator duration scale to 0. Avalonia does not expose this itself (Avalonia issue #19405).

using Berea.Core.Platform;
using AndroidSettings = Android.Provider.Settings;

namespace Berea.Android;

/// <summary>
/// Reads Android's animation setting.
/// </summary>
public sealed class AndroidReducedMotionSource : IReducedMotionSource
{
    /// <summary>
    /// Find out whether "Remove animations" is switched on.
    /// </summary>
    /// <returns>True when the animator duration scale is 0; false otherwise or when it cannot be read.</returns>
    public bool IsReducedMotionRequested()
    {
        global::Android.Content.ContentResolver? resolver = global::Android.App.Application.Context.ContentResolver;
        if (resolver is null)
        {
            return false;
        }

        // 1 is Android's normal speed; the default is used when the phone has never changed the setting.
        float scale = AndroidSettings.Global.GetFloat(resolver, AndroidSettings.Global.AnimatorDurationScale, 1f);
        return scale == 0f;
    }
}
