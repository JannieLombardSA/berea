// ANDROID SHARE SERVICE: opens Android's share sheet with a picture of a card and its text, so the user can send it
// to WhatsApp, Facebook, e-mail and so on. The picture lives in Berea's private cache; the receiving app gets
// permission to read only that one file, only for this share.

using Android.Content;
using AndroidX.Core.Content;
using Berea.App.Resources;
using Berea.Core.Platform;
using AndroidApp = Android.App.Application;
using AndroidUri = Android.Net.Uri;

namespace Berea.Android;

/// <summary>
/// Shares cards through Android's share sheet.
/// </summary>
public sealed class AndroidShareService : IShareService
{
    /// <summary>
    /// The file provider's name; must match android:authorities in AndroidManifest.xml.
    /// </summary>
    private const string ProviderAuthority = "io.github.jannielombardsa.berea.updates";

    /// <summary>The type of the shared picture.</summary>
    private const string PngMimeType = "image/png";

    /// <summary>The type of words shared without a picture.</summary>
    private const string TextMimeType = "text/plain";

    /// <inheritdoc />
    /// <remarks>The cache folder named "shares" in Resources/xml/update_paths.xml.</remarks>
    public string PictureFolder { get; } = Path.Combine(AndroidApp.Context.CacheDir!.AbsolutePath, "shares");

    /// <inheritdoc />
    public Task<bool> ShareAsync(string text, string picturePath)
    {
        Context context = AndroidApp.Context;
        AndroidUri picture = FileProvider.GetUriForFile(context, ProviderAuthority, new Java.IO.File(picturePath))!;

        Intent send = new(Intent.ActionSend);
        send.SetType(PngMimeType);
        send.PutExtra(Intent.ExtraStream, picture);
        send.PutExtra(Intent.ExtraText, text);
        // ClipData carries the read permission to the receiving app on newer Android versions.
        send.ClipData = ClipData.NewRawUri(string.Empty, picture);
        send.AddFlags(ActivityFlags.GrantReadUriPermission);

        Intent chooser = Intent.CreateChooser(send, Strings.Card_Share)!;
        chooser.AddFlags(ActivityFlags.NewTask | ActivityFlags.GrantReadUriPermission);
        context.StartActivity(chooser);
        return Task.FromResult(true);
    }

    /// <summary>
    /// Open the share sheet with words alone, e.g. the invitation to Berea with its download link.
    /// </summary>
    /// <param name="text">The words to share.</param>
    /// <returns>True: Android always has a share sheet.</returns>
    public Task<bool> ShareTextAsync(string text)
    {
        Context context = AndroidApp.Context;
        Intent send = new(Intent.ActionSend);
        send.SetType(TextMimeType);
        send.PutExtra(Intent.ExtraText, text);
        Intent chooser = Intent.CreateChooser(send, Strings.Card_Share)!;
        chooser.AddFlags(ActivityFlags.NewTask);
        context.StartActivity(chooser);
        return Task.FromResult(true);
    }
}
