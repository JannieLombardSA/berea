// UPDATE INFORMATION: what the update channel says about the newest version. Each platform has its own file next
// to its package on the trial release: version.json for Android (the APK) and version-linux.json for Linux (the
// .tar.gz). Both have the same shape, for example:
//   { "versionCode": 100012, "version": "0.1.0-proef.12", "apkUrl": "https://…/berea_p0.1.0_12.apk",
//     "sha256": "9f2c…", "sizeBytes": 26447723 }
// The address field keeps the name "apkUrl" in both files, so phones that already have Berea keep reading theirs.

using System.Text.Json.Serialization;

namespace Berea.Core.Updates;

/// <summary>
/// The newest version on the update channel.
/// </summary>
/// <param name="VersionCode">The version number; a higher number is newer (Android's versionCode).</param>
/// <param name="Version">The version as people read it, for example "0.1.0-proef.12".</param>
/// <param name="PackageUrl">Where the package can be downloaded: the APK on Android, the archive on Linux.</param>
/// <param name="Sha256">The package's SHA-256 checksum as 64 hexadecimal characters, checked after downloading.</param>
/// <param name="SizeBytes">The package's size in bytes, for showing download progress.</param>
public sealed record UpdateInfo(
    long VersionCode,
    string Version,
    [property: JsonPropertyName("apkUrl")] Uri PackageUrl,
    string Sha256,
    long SizeBytes);
