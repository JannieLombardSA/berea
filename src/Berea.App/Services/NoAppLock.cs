// NO APP LOCK: the default where the device has no lock Waterpoort can ask for (the desktop, and tests). The lock
// setting is then not shown, and Waterpoort never locks.

using Berea.Core.Platform;

namespace Berea.App.Services;

/// <summary>
/// A lock that is never available.
/// </summary>
public sealed class NoAppLock : IAppLock
{
    /// <inheritdoc />
    public event EventHandler? ReturnedAfterAway
    {
        add { }
        remove { }
    }

    /// <inheritdoc />
    public bool IsAvailable => false;

    /// <inheritdoc />
    public Task<bool> UnlockAsync()
    {
        return Task.FromResult(true);
    }
}
