// PLATFORM SERVICE: keeps a screen out of screenshots, screen recordings and the recent-apps preview while it shows
// something private (the study pages, with the person's own notes). Android does this with the window's secure
// flag; elsewhere there is nothing to do.

namespace Berea.Core.Platform;

/// <summary>
/// Hides the screen from screenshots and previews while private things show.
/// </summary>
public interface IScreenPrivacy
{
    /// <summary>
    /// Switch the protection on or off.
    /// </summary>
    /// <param name="isPrivate">True while something private is on screen.</param>
    void SetPrivate(bool isPrivate);
}
