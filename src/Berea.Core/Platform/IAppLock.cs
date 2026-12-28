// PLATFORM SERVICE: locking Waterpoort with the phone's own lock (Instellings, Sluit met die foon se slot). The
// person unlocks with the phone's PIN, pattern, password or fingerprint, through Android's own screen, so Waterpoort
// never sees or keeps a password. Platforms without such a lock (the desktop) say it is not available, and the
// setting is not shown there.

namespace Berea.Core.Platform;

/// <summary>
/// Asks the person to prove it is them with the device's own lock.
/// </summary>
public interface IAppLock
{
    /// <summary>
    /// Raised when Waterpoort comes back after being out of sight (another app, the home screen, the screen switched
    /// off) for long enough to lock again: not after a moment away for Waterpoort's own business, such as the phone's
    /// unlock screen or choosing a file.
    /// </summary>
    event EventHandler? ReturnedAfterAway;

    /// <summary>
    /// Gets a value indicating whether this device has a lock that can be asked for: a phone with a PIN, pattern,
    /// password or fingerprint set up. False on the desktop and on a phone without a screen lock.
    /// </summary>
    bool IsAvailable { get; }

    /// <summary>
    /// Show the device's own unlock screen.
    /// </summary>
    /// <returns>True when the person unlocked; false when they cancelled or it failed.</returns>
    Task<bool> UnlockAsync();
}
