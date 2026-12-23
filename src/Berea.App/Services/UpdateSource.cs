// UPDATE SOURCE: where this copy of Berea gets its new versions. Berea no longer installs updates itself: Google
// Play's rules do not allow an app on Play to update itself, and Berea is being made ready for Play. So the copy
// from GitHub (Android and Linux) only checks whether a newer version is out and offers the download page, where
// the person downloads and installs it themselves; the copy from Google Play checks nothing, because Play keeps it
// up to date. Each head registers its own; the default is the GitHub copy.

namespace Berea.App.Services;

/// <summary>
/// Where new versions come from, and whether Berea looks for them itself.
/// </summary>
/// <param name="ChecksForUpdates">True when Berea looks for new versions itself (the GitHub copy).</param>
/// <param name="DownloadPage">The page where a new version can be downloaded; null when an app store updates Berea.</param>
public sealed record UpdateSource(bool ChecksForUpdates, Uri? DownloadPage)
{
    /// <summary>The trial release page on GitHub, where the newest APK and Linux archive are.</summary>
    public static readonly Uri TrialPage = new("https://github.com/JannieLombardSA/berea/releases/tag/trial");

    /// <summary>Berea's page on Google Play, which the Play copy shares when someone invites a friend.</summary>
    public static readonly Uri PlayPage = new("https://play.google.com/store/apps/details?id=io.github.jannielombardsa.berea");

    /// <summary>Gets the copy downloaded from GitHub: it checks, and sends people to the download page.</summary>
    public static UpdateSource GitHub { get; } = new(true, TrialPage);

    /// <summary>Gets the copy installed from Google Play, which Play keeps up to date.</summary>
    public static UpdateSource GooglePlay { get; } = new(false, null);
}
