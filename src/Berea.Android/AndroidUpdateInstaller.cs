// ANDROID UPDATE INSTALLER: downloads the new APK into Berea's private cache, checks it, and opens the phone's own
// installer with it. Android always shows the user what is being installed and asks them to confirm; Berea can
// never install anything silently. Android also refuses an update that is not signed with the same key as the
// installed app, so only Berea's own builds can replace it.

using Android.Content;
using Android.Provider;
using AndroidX.Core.Content;
using Berea.Core.Updates;
using AndroidApp = Android.App.Application;
using AndroidUri = Android.Net.Uri;

namespace Berea.Android;

/// <summary>
/// Installs updates on Android.
/// </summary>
/// <param name="downloader">Downloads and checks the APK.</param>
public sealed class AndroidUpdateInstaller(UpdateDownloader downloader) : IUpdateInstaller
{
    /// <summary>
    /// The file provider's name; must match android:authorities in AndroidManifest.xml.
    /// </summary>
    private const string ProviderAuthority = "io.github.jannielombardsa.berea.updates";

    /// <summary>The type Android's installer opens.</summary>
    private const string ApkMimeType = "application/vnd.android.package-archive";

    /// <inheritdoc />
    public bool IsSupported => true;

    /// <inheritdoc />
    public async Task<UpdateInstallResult> InstallAsync(
        UpdateInfo update, IProgress<double>? progress, CancellationToken cancellationToken)
    {
        Context context = AndroidApp.Context;

        // From Android 8, each app needs the user's permission to install apps. Without it, open the setting for
        // Berea and let the user come back and try again.
        if (OperatingSystem.IsAndroidVersionAtLeast(26) && !context.PackageManager!.CanRequestPackageInstalls())
        {
            Intent allow = new(Settings.ActionManageUnknownAppSources,
                AndroidUri.Parse("package:" + context.PackageName));
            allow.AddFlags(ActivityFlags.NewTask);
            context.StartActivity(allow);
            return UpdateInstallResult.PermissionNeeded;
        }

        // The cache folder named in Resources/xml/update_paths.xml.
        string folder = Path.Combine(context.CacheDir!.AbsolutePath, "updates");
        string apkPath = Path.Combine(folder, "Berea-update.apk");
        bool ok = await downloader.DownloadAndVerifyAsync(update, apkPath, progress, cancellationToken)
            .ConfigureAwait(true);
        if (!ok)
        {
            return UpdateInstallResult.DownloadFailed;
        }

        AndroidUri apk = FileProvider.GetUriForFile(context, ProviderAuthority, new Java.IO.File(apkPath))!;
        Intent install = new(Intent.ActionView);
        install.SetDataAndType(apk, ApkMimeType);
        install.AddFlags(ActivityFlags.NewTask | ActivityFlags.GrantReadUriPermission);
        context.StartActivity(install);
        return UpdateInstallResult.InstallerOpened;
    }
}
