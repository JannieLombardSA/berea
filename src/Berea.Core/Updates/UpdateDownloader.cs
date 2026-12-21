// UPDATE DOWNLOADER: fetches the new package (APK or Linux archive) to a private folder and checks it, before any platform code installs it.
// Shared by every platform, so the checking is tested once; only the installing itself is platform code.

namespace Berea.Core.Updates;

/// <summary>
/// Downloads and checks an update.
/// </summary>
/// <param name="http">The app's one HTTP client.</param>
public sealed class UpdateDownloader(HttpClient http)
{
    /// <summary>The size of each piece read from the network, in bytes.</summary>
    private const int BufferSize = 81920;

    /// <summary>
    /// Download the update to a file and check its checksum.
    /// </summary>
    /// <param name="update">The update to fetch.</param>
    /// <param name="destinationPath">Where the checked file is put; an older file there is replaced.</param>
    /// <param name="progress">Receives the share downloaded, from 0 to 1; may be null.</param>
    /// <param name="cancellationToken">Stops the download.</param>
    /// <returns>
    /// True if the file was downloaded and its checksum matches; false if the download failed or the file is not
    /// the one the build produced, in which case nothing is left at <paramref name="destinationPath"/>.
    /// </returns>
    public async Task<bool> DownloadAndVerifyAsync(
        UpdateInfo update, string destinationPath, IProgress<double>? progress, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(update);
        Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);
        string partPath = destinationPath + ".part";
        File.Delete(destinationPath);

        try
        {
            using HttpResponseMessage response = await http
                .GetAsync(update.PackageUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
                .ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            long total = response.Content.Headers.ContentLength ?? update.SizeBytes;

            Stream source = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            await using (source.ConfigureAwait(false))
            {
                FileStream target = File.Create(partPath);
                await using (target.ConfigureAwait(false))
                {
                    await CopyWithProgressAsync(source, target, total, progress, cancellationToken)
                        .ConfigureAwait(false);
                }
            }
        }
        catch (HttpRequestException)
        {
            File.Delete(partPath);
            return false;
        }
        catch (IOException)
        {
            File.Delete(partPath);
            return false;
        }

        if (!FileChecksum.Matches(partPath, update.Sha256))
        {
            // A damaged or different file is never installed.
            File.Delete(partPath);
            return false;
        }

        File.Move(partPath, destinationPath, overwrite: true);
        return true;
    }

    /// <summary>
    /// Copy a stream while reporting how much has been copied.
    /// </summary>
    /// <param name="source">The download.</param>
    /// <param name="target">The file being written.</param>
    /// <param name="total">The expected size in bytes; 0 or less when unknown (no progress is reported then).</param>
    /// <param name="progress">Receives the share copied, from 0 to 1; may be null.</param>
    /// <param name="cancellationToken">Stops the copy.</param>
    /// <returns>A task that finishes when everything is copied.</returns>
    private static async Task CopyWithProgressAsync(
        Stream source, Stream target, long total, IProgress<double>? progress, CancellationToken cancellationToken)
    {
        byte[] buffer = new byte[BufferSize];
        long copied = 0;
        int read;
        while ((read = await source.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) > 0)
        {
            await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
            copied += read;
            if (total > 0)
            {
                progress?.Report(Math.Min(1.0, (double)copied / total));
            }
        }
    }
}
