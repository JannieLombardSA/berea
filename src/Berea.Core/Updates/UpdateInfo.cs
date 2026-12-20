// UPDATE INFORMATION: what the update channel says about the newest version. It is published next to the APK as
// version.json, for example:
//   { "versionCode": 100012, "version": "0.1.0-proef.12", "apkUrl": "https://…/Berea-trial.apk",
//     "sha256": "9f2c…", "sizeBytes": 26447723 }

namespace Berea.Core.Updates;

/// <summary>
/// The newest version on the update channel.
/// </summary>
/// <param name="VersionCode">Android's version number; a higher number is newer.</param>
/// <param name="Version">The version as people read it, for example "0.1.0-proef.12".</param>
/// <param name="ApkUrl">Where the APK can be downloaded.</param>
/// <param name="Sha256">The APK's SHA-256 checksum as 64 hexadecimal characters, checked after downloading.</param>
/// <param name="SizeBytes">The APK's size in bytes, for showing download progress.</param>
public sealed record UpdateInfo(long VersionCode, string Version, Uri ApkUrl, string Sha256, long SizeBytes);
