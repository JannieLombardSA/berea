// UPDATE TESTS: the check compares versions correctly, reads the download's size and fails quietly. Berea no longer
// downloads or installs updates itself (the person does, from the download page), so only the check is tested.

using System.Security.Cryptography;
using System.Text;
using Berea.Core.Updates;

namespace Berea.Core.Tests;

/// <summary>
/// Tests for <see cref="UpdateChecker"/> and <see cref="FileChecksum"/>.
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

    /// <summary>
    /// Set up the fake network with an APK.
    /// </summary>
    public UpdateTests()
    {
        _http = new HttpClient(_network);
        _network.Serve(ApkAddress, ApkBytes);
    }

    /// <summary>
    /// Close the client.
    /// </summary>
    public void Dispose()
    {
        _http.Dispose();
        _network.Dispose();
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
        Assert.Equal(ApkBytes.Length, result.Update.SizeBytes);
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
}
