// DEFAULT DOWNLOAD SERVICE: for platforms without a system downloader (the desktop). The new version's download
// then opens in the browser instead, which works well on a computer.

using Berea.Core.Platform;

namespace Berea.App.Services;

/// <summary>
/// A downloader that takes nothing, so the browser is used.
/// </summary>
public sealed class NoDownloadService : IDownloadService
{
    /// <summary>
    /// Take nothing.
    /// </summary>
    /// <param name="address">Not used.</param>
    /// <param name="fileName">Not used.</param>
    /// <param name="title">Not used.</param>
    /// <returns>Always false.</returns>
    public Task<bool> DownloadAsync(Uri address, string fileName, string title)
    {
        return Task.FromResult(false);
    }
}
