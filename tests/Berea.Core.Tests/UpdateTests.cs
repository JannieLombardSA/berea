// UPDATE TESTS: the check compares versions correctly and fails quietly; a download is only kept when its
// checksum matches.

using System.Security.Cryptography;
using System.Text;
using Berea.Core.Updates;

namespace Berea.Core.Tests;

/// <summary>
/// Tests for <see cref="UpdateChecker"/>, <see cref="UpdateDownloader"/> and <see cref="FileChecksum"/>.
/// </summary>
public sealed class UpdateTests : IDisposable
{
    /// <summary>The test channel's version.json.</summary>
    private static readonly Uri Channel = new("https://example.test/trial/version.json");

    /// <summary>The test channel's APK.</summary>
    private static readonly Uri ApkAddress = new("https://example.test/trial/Berea-trial.apk");

    /// <summary>Stand-in APK bytes.</summary>
    private static readonly byte[] ApkBytes = Encoding.UTF8.GetBytes("not really an APK, but the right bytes");

    /// <summary>The fake network the tests' client talks to.</summary>
    private readonly FakeHttpHandler _network = new();

    /// <summary>The client every test uses.</summary>
    private readonly HttpClient _http;

    /// <summary>A fresh folder for downloads.</summary>
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "berea-update-" + Guid.NewGuid().ToString("N"));

    /// <summary>
    /// Set up the fake network with an APK.
    /// </summary>
    public UpdateTests()
    {
        _http = new HttpClient(_network);
        _network.Serve(ApkAddress, ApkBytes);
    }

    /// <summary>
    /// Close the client and remove the test's folder.
    /// </summary>
    public void Dispose()
    {
        _http.Dispose();
        _network.Dispose();
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    /// <summary>
    /// A higher version code on the channel is an available update.
    /// </summary>
    /// <returns>A task that finishes when the test is done.</returns>
    [Fact]
    public async Task NewerVersionIsAvailableAsync()
    {
        ServeVersion(100012, Sha256Of(ApkBytes));
        UpdateCheckResult result = await new UpdateChecker(_http, Channel).CheckAsync(100007, TestContext.Current.CancellationToken);
        Assert.Equal(UpdateCheckStatus.UpdateAvailable, result.Status);
        Assert.Equal("0.1.0-proef.100012", result.Update!.Version);
    }

    /// <summary>
    /// The same or a lower version code means this device is up to date.
    /// </summary>
    /// <param name="installed">This device's version code.</param>
    /// <returns>A task that finishes when the test is done.</returns>
    [Theory]
    [InlineData(100012)]
    [InlineData(100020)]
    public async Task SameOrOlderIsUpToDateAsync(long installed)
    {
        ServeVersion(100012, Sha256Of(ApkBytes));
        UpdateCheckResult result = await new UpdateChecker(_http, Channel).CheckAsync(installed, TestContext.Current.CancellationToken);
        Assert.Equal(UpdateCheckStatus.UpToDate, result.Status);
        Assert.Null(result.Update);
    }

    /// <summary>
    /// No channel, a damaged answer or a missing checksum is a quiet failure, never an exception.
    /// </summary>
    /// <param name="body">What the channel answers with; null for no answer at all (404).</param>
    /// <returns>A task that finishes when the test is done.</returns>
    [Theory]
    [InlineData(null)]
    [InlineData("{ not json")]
    [InlineData("{ \"versionCode\": 100012, \"version\": \"x\", \"apkUrl\": \"https://example.test/a.apk\", \"sha256\": \"abc\", \"sizeBytes\": 1 }")]
    public async Task BadChannelFailsQuietlyAsync(string? body)
    {
        if (body is not null)
        {
            _network.Serve(Channel, Encoding.UTF8.GetBytes(body));
        }

        UpdateCheckResult result = await new UpdateChecker(_http, Channel).CheckAsync(100007, TestContext.Current.CancellationToken);
        Assert.Equal(UpdateCheckStatus.Failed, result.Status);
    }

    /// <summary>
    /// A download whose checksum matches is kept, and progress reaches the end.
    /// </summary>
    /// <returns>A task that finishes when the test is done.</returns>
    [Fact]
    public async Task MatchingDownloadIsKeptAsync()
    {
        string target = Path.Combine(_folder, "update.apk");
        UpdateInfo update = new(100012, "0.1.0-proef.12", ApkAddress, Sha256Of(ApkBytes), ApkBytes.Length);
        List<double> reported = [];

        bool ok = await new UpdateDownloader(_http).DownloadAndVerifyAsync(
            update, target, new SynchronousProgress(reported), TestContext.Current.CancellationToken);

        Assert.True(ok);
        Assert.Equal(ApkBytes, await File.ReadAllBytesAsync(target, TestContext.Current.CancellationToken));
        Assert.Equal(1.0, reported[^1]);
    }

    /// <summary>
    /// A download that does not match its checksum is thrown away and never installed.
    /// </summary>
    /// <returns>A task that finishes when the test is done.</returns>
    [Fact]
    public async Task WrongChecksumIsThrownAwayAsync()
    {
        string target = Path.Combine(_folder, "update.apk");
        UpdateInfo update = new(100012, "0.1.0-proef.12", ApkAddress, new string('0', 64), ApkBytes.Length);

        bool ok = await new UpdateDownloader(_http).DownloadAndVerifyAsync(
            update, target, null, TestContext.Current.CancellationToken);

        Assert.False(ok);
        Assert.False(File.Exists(target));
        Assert.False(File.Exists(target + ".part"));
    }

    /// <summary>
    /// Only 64 hexadecimal characters count as a SHA-256 checksum.
    /// </summary>
    /// <param name="value">The text to check.</param>
    /// <param name="valid">Whether it is a checksum.</param>
    [Theory]
    [InlineData("ab", false)]
    [InlineData(null, false)]
    [InlineData("zzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzz", false)]
    [InlineData("9F2C9F2C9F2C9F2C9F2C9F2C9F2C9F2C9F2C9F2C9F2C9F2C9F2C9F2C9F2C9F2C", true)]
    public void ChecksumFormIsChecked(string? value, bool valid)
    {
        Assert.Equal(valid, FileChecksum.IsValidSha256(value));
    }

    /// <summary>
    /// Put a version.json on the fake channel.
    /// </summary>
    /// <param name="versionCode">The newest version code.</param>
    /// <param name="sha256">The APK's checksum.</param>
    private void ServeVersion(long versionCode, string sha256)
    {
        string json = $$"""
            { "versionCode": {{versionCode}}, "version": "0.1.0-proef.{{versionCode}}",
              "apkUrl": "{{ApkAddress}}", "sha256": "{{sha256}}", "sizeBytes": {{ApkBytes.Length}} }
            """;
        _network.Serve(Channel, Encoding.UTF8.GetBytes(json));
    }

    /// <summary>
    /// The SHA-256 checksum of some bytes, as lower-case hexadecimal.
    /// </summary>
    /// <param name="bytes">The bytes.</param>
    /// <returns>The checksum.</returns>
    private static string Sha256Of(byte[] bytes)
    {
        return Convert.ToHexStringLower(SHA256.HashData(bytes));
    }

    /// <summary>
    /// Records progress straight away. (<see cref="Progress{T}"/> reports later, on another thread, which would
    /// make the last value uncertain when the test checks it.)
    /// </summary>
    /// <param name="reported">Where the reports go.</param>
    private sealed class SynchronousProgress(List<double> reported) : IProgress<double>
    {
        /// <inheritdoc />
        public void Report(double value)
        {
            reported.Add(value);
        }
    }
}
