// PLATFORM SERVICE: opens a web page in the person's own browser (the download page for a new version). A service,
// so view models stay free of Avalonia and tests can see what would have been opened without opening anything.

namespace Berea.App.Services;

/// <summary>
/// Opens web pages in the browser.
/// </summary>
public interface ILinkOpener
{
    /// <summary>
    /// Open a page in the browser.
    /// </summary>
    /// <param name="address">The page's address.</param>
    /// <returns>True when the browser was asked to open it.</returns>
    Task<bool> OpenAsync(Uri address);
}
