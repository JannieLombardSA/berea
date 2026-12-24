// PLATFORM SERVICE: hands a file to the system's own downloader. On Android that is the DownloadManager: it
// downloads the new APK in the background with its progress in the notification bar, saves it in Downloads, and
// the person taps the finished notification to install it. Berea installs nothing itself. The desktop has none, so
// there the download opens in the browser instead (SettingsViewModel).

namespace Berea.Core.Platform;

/// <summary>
/// Downloads a file through the system's downloader.
/// </summary>
public interface IDownloadService
{
    /// <summary>
    /// Hand a file to the system's downloader.
    /// </summary>
    /// <param name="address">Where the file is (https).</param>
    /// <param name="fileName">The name to save it under, e.g. <c>berea_p0.4.3_34.apk</c>.</param>
    /// <param name="title">What the download is called in the notification, e.g. "Waterpoort 0.4.3-proef.34".</param>
    /// <returns>True when the downloader took the file; false when this platform has none or it refused.</returns>
    Task<bool> DownloadAsync(Uri address, string fileName, string title);
}
