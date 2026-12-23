// ANDROID DOWNLOAD SERVICE: hands the new APK to Android's DownloadManager rather than the browser, and opens the
// installer itself when the download is done.
//
// Why both steps: opening the download in the browser was unreliable (a browser may open the link in its own small
// window inside the app, where the APK never finished). The DownloadManager downloads in the background and shows
// its progress in the notification bar, but tapping its finished notification asks which installer to use, and on
// many phones the installer then does nothing, because the downloader is not an app allowed to install apps. So
// when the download completes, Waterpoort passes the APK to Android's PackageInstaller itself (InstallSession.cs).
// Android then shows its own "Do you want to update this app?" page; the first time, it first asks the person to
// allow Waterpoort to install apps. Only the GitHub copy does this; the Google Play copy has none of this code.

#if !BEREA_PLAY
using Android.App;
using Android.Content;
using Android.OS;
using Berea.Core.Platform;
using AndroidApp = Android.App.Application;
using AndroidUri = Android.Net.Uri;

namespace Berea.Android;

/// <summary>
/// Downloads files through Android's DownloadManager and installs a downloaded APK when it is done.
/// </summary>
public sealed class AndroidDownloadService : IDownloadService
{
    /// <summary>The type of an APK, so the downloader and the installer know what it is.</summary>
    private const string ApkMimeType = "application/vnd.android.package-archive";

    /// <summary>The first Android version (10, API 29) that lets an app save to Downloads without a permission.</summary>
    private const int FirstWithFreeDownloads = 29;

    /// <inheritdoc />
    public Task<bool> DownloadAsync(Uri address, string fileName, string title)
    {
        ArgumentNullException.ThrowIfNull(address);
        Context context = AndroidApp.Context;
        if (context.GetSystemService(Context.DownloadService) is not DownloadManager downloads)
        {
            return Task.FromResult(false);
        }

        DownloadManager.Request request = new(AndroidUri.Parse(address.AbsoluteUri));
        request.SetTitle(title);
        request.SetMimeType(ApkMimeType);
        request.SetNotificationVisibility(DownloadVisibility.VisibleNotifyCompleted);

        // Downloads, where the person can find it again; on Android 9 and older that needs a permission Waterpoort
        // does not ask for, so there it goes to the app's own download folder.
        if ((int)Build.VERSION.SdkInt >= FirstWithFreeDownloads)
        {
            request.SetDestinationInExternalPublicDir(global::Android.OS.Environment.DirectoryDownloads, fileName);
        }
        else
        {
            request.SetDestinationInExternalFilesDir(
                context, global::Android.OS.Environment.DirectoryDownloads, fileName);
        }

        try
        {
            long id = downloads.Enqueue(request);
            DownloadDoneReceiver.Watch(context, id);
            return Task.FromResult(true);
        }
        catch (Java.Lang.Exception)
        {
            // The downloader refused (for example, it is switched off): the browser is tried instead.
            return Task.FromResult(false);
        }
    }

    /// <summary>
    /// Waits for one download to finish, then hands the APK to the installer.
    /// </summary>
    private sealed class DownloadDoneReceiver : BroadcastReceiver
    {
        /// <summary>The download this receiver waits for.</summary>
        private readonly long _id;

        /// <summary>
        /// Create a receiver for one download.
        /// </summary>
        /// <param name="id">The DownloadManager's number for the download.</param>
        private DownloadDoneReceiver(long id)
        {
            _id = id;
        }

        /// <summary>
        /// Start waiting for a download to finish.
        /// </summary>
        /// <param name="context">The application context.</param>
        /// <param name="id">The DownloadManager's number for the download.</param>
        public static void Watch(Context context, long id)
        {
            DownloadDoneReceiver receiver = new(id);
            IntentFilter filter = new(DownloadManager.ActionDownloadComplete);

            // The finished-download message comes from the system's downloader, another app, so from Android 13 the
            // receiver must say it accepts messages from outside Waterpoort.
            if (OperatingSystem.IsAndroidVersionAtLeast(33))
            {
                context.RegisterReceiver(receiver, filter, ReceiverFlags.Exported);
            }
            else
            {
                context.RegisterReceiver(receiver, filter);
            }
        }

        /// <inheritdoc />
        public override void OnReceive(Context? context, Intent? intent)
        {
            if (context is null || intent is null)
            {
                return;
            }

            long finished = intent.GetLongExtra(DownloadManager.ExtraDownloadId, -1);
            if (finished != _id)
            {
                return;
            }

            context.UnregisterReceiver(this);
            if (context.GetSystemService(Context.DownloadService) is DownloadManager downloads
                && Succeeded(downloads, _id)
                && downloads.GetUriForDownloadedFile(_id) is { } apk)
            {
                // Copying the APK into the installer takes a moment: done off the main thread.
                Context app = context.ApplicationContext ?? context;
                _ = Task.Run(() => InstallSession.Start(app, apk));
            }
        }

        /// <summary>
        /// Whether a download finished without an error.
        /// </summary>
        /// <param name="downloads">The DownloadManager.</param>
        /// <param name="id">The download's number.</param>
        /// <returns>True when its status is successful.</returns>
        private static bool Succeeded(DownloadManager downloads, long id)
        {
            DownloadManager.Query query = new();
            query.SetFilterById(id);
            using global::Android.Database.ICursor? row = downloads.InvokeQuery(query);
            if (row is null || !row.MoveToFirst())
            {
                return false;
            }

            int column = row.GetColumnIndex(DownloadManager.ColumnStatus);
            return column >= 0 && row.GetInt(column) == (int)DownloadStatus.Successful;
        }
    }
}
#endif
