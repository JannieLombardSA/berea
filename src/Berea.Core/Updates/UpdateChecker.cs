// UPDATE CHECKER: asks the update channel which version is newest. The request carries no identifier, no settings
// and nothing about what was read: only a plain download of version.json (docs/STANDARD.md, section 10).

using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Berea.Core.Updates;

/// <summary>
/// Finds out whether a newer Berea is available.
/// </summary>
/// <param name="http">The app's one HTTP client.</param>
/// <param name="channelUrl">The address of the channel's version.json.</param>
public sealed class UpdateChecker(HttpClient http, Uri channelUrl)
{
    /// <summary>
    /// The trial channel: a pre-release on GitHub whose version.json and APK are replaced by every trial build.
    /// </summary>
    public static readonly Uri TrialChannel =
        new("https://github.com/JannieLombardSA/berea/releases/download/trial/version.json");

    /// <summary>
    /// The trial channel for Linux: the same pre-release, with the Linux archive and its own version file.
    /// </summary>
    public static readonly Uri TrialLinuxChannel =
        new("https://github.com/JannieLombardSA/berea/releases/download/trial/version-linux.json");

    /// <summary>
    /// Ask the channel for the newest version and compare it with this one.
    /// </summary>
    /// <param name="currentVersionCode">This installation's version number.</param>
    /// <param name="cancellationToken">Stops the check, for example when the screen closes.</param>
    /// <returns>Up to date, an available update, or failed. Never throws for network or format problems.</returns>
    public async Task<UpdateCheckResult> CheckAsync(long currentVersionCode, CancellationToken cancellationToken)
    {
        UpdateInfo? newest;
        try
        {
            newest = await http.GetFromJsonAsync(channelUrl, UpdateJsonContext.Default.UpdateInfo, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (HttpRequestException)
        {
            // No connection, or the channel is not there: an ordinary outcome, not an error.
            return new UpdateCheckResult(UpdateCheckStatus.Failed, null);
        }
        catch (JsonException)
        {
            return new UpdateCheckResult(UpdateCheckStatus.Failed, null);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // HttpClient reports its own time-out as a cancellation; only a real cancellation is passed on.
            return new UpdateCheckResult(UpdateCheckStatus.Failed, null);
        }

        if (newest is null || !FileChecksum.IsValidSha256(newest.Sha256))
        {
            return new UpdateCheckResult(UpdateCheckStatus.Failed, null);
        }

        return newest.VersionCode > currentVersionCode
            ? new UpdateCheckResult(UpdateCheckStatus.UpdateAvailable, newest)
            : new UpdateCheckResult(UpdateCheckStatus.UpToDate, null);
    }
}

/// <summary>
/// The shape of version.json, generated at build time so Android trimming keeps it working.
/// </summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(UpdateInfo))]
internal sealed partial class UpdateJsonContext : JsonSerializerContext
{
}
