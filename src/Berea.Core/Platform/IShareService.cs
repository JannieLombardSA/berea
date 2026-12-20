// PLATFORM SERVICE: hands a picture of a card, with its text, to the platform's own share menu (WhatsApp, Facebook,
// e-mail and so on). On Android that is the share sheet; the desktop has none, so there the picture is copied to
// the clipboard instead (see Berea.App's ShareButton).

namespace Berea.Core.Platform;

/// <summary>
/// Shares a card through the platform's own share menu.
/// </summary>
public interface IShareService
{
    /// <summary>Gets the folder where pictures are written before they are shared; private to Berea.</summary>
    string PictureFolder { get; }

    /// <summary>
    /// Open the platform's share menu with a picture and its text.
    /// </summary>
    /// <param name="text">The card's text, formatted for WhatsApp (*bold*, _italic_); sent as the caption.</param>
    /// <param name="picturePath">A PNG file inside <see cref="PictureFolder"/>.</param>
    /// <returns>True if the share menu opened; false if this platform has no share menu.</returns>
    Task<bool> ShareAsync(string text, string picturePath);
}
