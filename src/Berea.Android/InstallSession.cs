// INSTALL SESSION: gives a downloaded APK to Android's PackageInstaller, the way app stores do. Android checks that
// the APK is signed with the same key as the installed copy, then shows its own page asking the person to update;
// nothing is installed without that tap. The first time, Android asks the person to allow Waterpoort to install
// apps (Settings, "Install unknown apps"); that is why the GitHub copy holds the REQUEST_INSTALL_PACKAGES
// permission below. The Google Play copy is built without this file, so it neither holds the permission nor has
// this code (Play keeps that copy up to date itself).

#if !BEREA_PLAY
using Android.App;
using Android.Content;
using Android.Content.PM;
using AndroidUri = Android.Net.Uri;

[assembly: UsesPermission("android.permission.REQUEST_INSTALL_PACKAGES")]

namespace Berea.Android;

/// <summary>
/// Installs a downloaded APK through Android's PackageInstaller.
/// </summary>
internal static class InstallSession
{
    /// <summary>The message the installer sends back when it needs the person or has finished.</summary>
    internal const string ResultAction = "io.github.jannielombardsa.berea.INSTALL_RESULT";

    /// <summary>
    /// Copy the APK into an install session and commit it. Android answers through <see cref="InstallResultReceiver"/>.
    /// </summary>
    /// <param name="context">The application context.</param>
    /// <param name="apk">The downloaded APK, as the DownloadManager's content address.</param>
    public static void Start(Context context, AndroidUri apk)
    {
        PackageInstaller installer = context.PackageManager!.PackageInstaller;
        PackageInstaller.SessionParams settings = new(PackageInstallMode.FullInstall);
        int sessionId = installer.CreateSession(settings);
        try
        {
            using PackageInstaller.Session session = installer.OpenSession(sessionId);
            using (Stream source = context.ContentResolver!.OpenInputStream(apk)
                ?? throw new IOException("The downloaded APK could not be opened."))
            using (Stream target = session.OpenWrite("waterpoort.apk", 0, -1))
            {
                source.CopyTo(target);
                session.Fsync(target);
            }

            Intent result = new(context, typeof(InstallResultReceiver));
            result.SetAction(ResultAction);

            // The installer adds its answer to this message, so from Android 12 it must be marked as changeable.
            PendingIntentFlags flags = OperatingSystem.IsAndroidVersionAtLeast(31)
                ? PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Mutable
                : PendingIntentFlags.UpdateCurrent;
            PendingIntent answer = PendingIntent.GetBroadcast(context, sessionId, result, flags)!;
            session.Commit(answer.IntentSender);
        }
        catch (IOException)
        {
            // The APK could not be read: the download stays in Downloads and its notification, where the person can
            // still open it.
            installer.AbandonSession(sessionId);
        }
        catch (Java.Lang.Exception)
        {
            // Android refused the session: as above, the download is still in Downloads.
            installer.AbandonSession(sessionId);
        }
    }
}

/// <summary>
/// Receives the installer's answer and, when it needs the person, opens Android's confirmation page.
/// </summary>
[BroadcastReceiver(Exported = false)]
[IntentFilter(new[] { InstallSession.ResultAction })]
public sealed class InstallResultReceiver : BroadcastReceiver
{
    /// <summary>The status the installer gives when the person must confirm.</summary>
    private const int PendingUserAction = -1;

    /// <inheritdoc />
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is null || intent is null)
        {
            return;
        }

        int status = intent.GetIntExtra(PackageInstaller.ExtraStatus, int.MinValue);
        if (status != PendingUserAction)
        {
            // Installed, cancelled by the person, or refused by Android (for example a different signing key):
            // nothing more to do here; Android has already said so on its own page.
            return;
        }

        Intent? confirm = OperatingSystem.IsAndroidVersionAtLeast(33)
            ? intent.GetParcelableExtra(Intent.ExtraIntent, Java.Lang.Class.FromType(typeof(Intent))) as Intent
            : GetConfirmOld(intent);
        if (confirm is not null)
        {
            confirm.AddFlags(ActivityFlags.NewTask);
            context.StartActivity(confirm);
        }
    }

    /// <summary>
    /// Read the confirmation page's message on Android 12 and older.
    /// </summary>
    /// <param name="intent">The installer's answer.</param>
    /// <returns>The message that opens the confirmation page.</returns>
    private static Intent? GetConfirmOld(Intent intent)
    {
#pragma warning disable CA1422, CS0618 // The older call, used only below Android 13 where it is the only one.
        return intent.GetParcelableExtra(Intent.ExtraIntent) as Intent;
#pragma warning restore CA1422, CS0618
    }
}
#endif
