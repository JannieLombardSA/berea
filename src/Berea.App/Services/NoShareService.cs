// DEFAULT SHARE SERVICE: for platforms without a share menu (the desktop). The share button then copies the
// card's picture to the clipboard instead, ready to paste into WhatsApp Web, Facebook or a document.

using Berea.Core.Platform;

namespace Berea.App.Services;

/// <summary>
/// Says that this platform has no share menu.
/// </summary>
public sealed class NoShareService : IShareService
{
    /// <inheritdoc />
    public string PictureFolder { get; } = Path.Combine(Path.GetTempPath(), "berea-shares");

    /// <inheritdoc />
    public Task<bool> ShareAsync(string text, string picturePath)
    {
        return Task.FromResult(false);
    }

    /// <summary>
    /// There is no share menu here; the share button copies the words instead.
    /// </summary>
    /// <param name="text">The words.</param>
    /// <returns>Always false.</returns>
    public Task<bool> ShareTextAsync(string text)
    {
        return Task.FromResult(false);
    }
}
