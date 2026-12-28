// NO SCREEN PRIVACY: the default where nothing can or need be done to keep a screen out of screenshots (the desktop,
// and tests).

using Berea.Core.Platform;

namespace Berea.App.Services;

/// <summary>
/// Screen privacy that does nothing.
/// </summary>
public sealed class NoScreenPrivacy : IScreenPrivacy
{
    /// <inheritdoc />
    public void SetPrivate(bool isPrivate)
    {
    }
}
