// ANDROID DOWNLOAD SERVICE: hands the new APK to Android's DownloadManager rather than the browser. Opening the
// download in the browser was unreliable: a browser may open the link in its own small window inside Berea, and
// the APK then never finished in a place where it could be installed. The DownloadManager downloads in the
// background, shows its progress in the notification bar, saves the APK in Downloads, and tapping the finished
// notification opens Android's installer. Berea itself installs nothing (and needs no permission to install apps).

using Android.App;
using Android.OS;
using Berea.Core.Platform;
using AndroidApp = Android.App.Application;
using AndroidUri = Android.Net.Uri;

namespace Berea.Android;

/// <summary>
/// Downloads files through Android's DownloadManager.
/// </summary>
public sealed class AndroidDownloadService : IDownloadService
{
    /// <summary>The type of an APK, so tapping the finished download opens the installer.</summary>
    private const string ApkMimeType = "application/vnd.android.package-archive";

    /// <summary>The first Android version (10, API 29) that lets an app save to Downloads without a permission.</summary>
    private const int FirstWithFreeDownloads = 29;

    /// <inheritdoc />
    public Task<bool> DownloadAsync(Uri address, string fileName, string title)
    {
        ArgumentNullException.ThrowIfNull(address);
        if (AndroidApp.Context.GetSystemService(global::Android.Content.Context.DownloadService)
            is not DownloadManager downloads)
        {
            return Task.FromResult(false);
        }

        DownloadManager.Request request = new(AndroidUri.Parse(address.AbsoluteUri));
        request.SetTitle(title);
        request.SetMimeType(ApkMimeType);
        request.SetNotificationVisibility(DownloadVisibility.VisibleNotifyCompleted);

        // Downloads, where the person can find it again; on Android 9 and older that needs a permission Berea does
        // not ask for, so there it goes to Berea's own download folder, which the notification still opens.
        if ((int)Build.VERSION.SdkInt >= FirstWithFreeDownloads)
        {
            request.SetDestinationInExternalPublicDir(global::Android.OS.Environment.DirectoryDownloads, fileName);
        }
        else
        {
            request.SetDestinationInExternalFilesDir(
                AndroidApp.Context, global::Android.OS.Environment.DirectoryDownloads, fileName);
        }

        try
        {
            downloads.Enqueue(request);
            return Task.FromResult(true);
        }
        catch (Java.Lang.Exception)
        {
            // The downloader refused (for example, it is switched off): the browser is tried instead.
            return Task.FromResult(false);
        }
    }
}
