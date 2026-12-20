// CHECKSUMS: makes sure a downloaded update is exactly the file the build produced, before it is installed.

using System.Security.Cryptography;

namespace Berea.Core.Updates;

/// <summary>
/// SHA-256 checksums of files.
/// </summary>
public static class FileChecksum
{
    /// <summary>The length of a SHA-256 checksum written as hexadecimal characters.</summary>
    private const int Sha256HexLength = 64;

    /// <summary>
    /// Check that a text is a SHA-256 checksum: 64 hexadecimal characters, in either case.
    /// </summary>
    /// <param name="value">The text to check; null counts as invalid.</param>
    /// <returns>True if it is a well-formed checksum.</returns>
    public static bool IsValidSha256(string? value)
    {
        return value is { Length: Sha256HexLength } && value.All(Uri.IsHexDigit);
    }

    /// <summary>
    /// Compare a file's SHA-256 checksum with the expected one.
    /// </summary>
    /// <param name="path">The file to check.</param>
    /// <param name="expectedSha256">The expected checksum, 64 hexadecimal characters in either case.</param>
    /// <returns>True only if the file exists and its checksum matches exactly.</returns>
    public static bool Matches(string path, string expectedSha256)
    {
        if (!File.Exists(path) || !IsValidSha256(expectedSha256))
        {
            return false;
        }

        using FileStream stream = File.OpenRead(path);
        string actual = Convert.ToHexString(SHA256.HashData(stream));
        return string.Equals(actual, expectedSha256, StringComparison.OrdinalIgnoreCase);
    }
}
