// NOTE CIPHER: encrypts and decrypts the study notes with AES-256 in GCM mode, which both hides the text and shows
// at once if a single byte was changed or the wrong key is used (the tag check fails and nothing is returned).
//
// Two layouts, each starting with its own four-letter mark so the wrong kind of file is refused at once:
//   on the device:   "WPN1" | nonce (12) | tag (16) | ciphertext             key from the platform (INoteKeySource)
//   an export file:  "WPX1" | iterations (4) | salt (16) | nonce (12) | tag (16) | ciphertext
//                    key made from the person's passphrase with PBKDF2-SHA256, so the file can be opened on another
//                    phone with the same passphrase and nowhere without it.

using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace Berea.Core.Notes;

/// <summary>
/// AES-GCM encryption for the notes, on the device and in export files.
/// </summary>
public static class NoteCipher
{
    /// <summary>The key length: 256 bits.</summary>
    public const int KeySize = 32;

    /// <summary>
    /// PBKDF2-SHA256 rounds for an export passphrase: OWASP's figure for 2023 and later. A guess at the passphrase
    /// then costs about a second on a phone, which makes trying many guesses slow.
    /// </summary>
    public const int ExportIterations = 600_000;

    /// <summary>The mark at the start of the notes file on the device.</summary>
    private static readonly byte[] DeviceMark = "WPN1"u8.ToArray();

    /// <summary>The mark at the start of an export file.</summary>
    private static readonly byte[] ExportMark = "WPX1"u8.ToArray();

    /// <summary>The GCM nonce length.</summary>
    private const int NonceSize = 12;

    /// <summary>The GCM tag length: the full 128 bits.</summary>
    private const int TagSize = 16;

    /// <summary>The salt length for the passphrase.</summary>
    private const int SaltSize = 16;

    /// <summary>
    /// Encrypt text with the device key.
    /// </summary>
    /// <param name="plain">The text (the notes as JSON).</param>
    /// <param name="key">The 32-byte key from the platform.</param>
    /// <returns>The encrypted bytes, mark first.</returns>
    public static byte[] EncryptForDevice(string plain, byte[] key)
    {
        ArgumentNullException.ThrowIfNull(plain);
        return Seal(DeviceMark, [], Encoding.UTF8.GetBytes(plain), key);
    }

    /// <summary>
    /// Decrypt the notes file with the device key.
    /// </summary>
    /// <param name="data">The file's bytes.</param>
    /// <param name="key">The 32-byte key from the platform.</param>
    /// <returns>The text.</returns>
    /// <exception cref="CryptographicException">Wrong key, wrong kind of file, or the file was changed.</exception>
    public static string DecryptFromDevice(byte[] data, byte[] key)
    {
        return Encoding.UTF8.GetString(Open(data, DeviceMark, 0, key));
    }

    /// <summary>
    /// Encrypt text for an export file with a passphrase.
    /// </summary>
    /// <param name="plain">The text (the notes as JSON).</param>
    /// <param name="passphrase">The person's passphrase.</param>
    /// <param name="iterations">PBKDF2 rounds; the default except in tests, which use fewer to run quickly.</param>
    /// <returns>The export file's bytes.</returns>
    public static byte[] EncryptForExport(string plain, string passphrase, int iterations = ExportIterations)
    {
        ArgumentNullException.ThrowIfNull(plain);
        ArgumentException.ThrowIfNullOrEmpty(passphrase);
        byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
        byte[] header = new byte[4 + SaltSize];
        BinaryPrimitives.WriteInt32LittleEndian(header, iterations);
        salt.CopyTo(header, 4);
        byte[] key = KeyFromPassphrase(passphrase, salt, iterations);
        try
        {
            return Seal(ExportMark, header, Encoding.UTF8.GetBytes(plain), key);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
    }

    /// <summary>
    /// Decrypt an export file with its passphrase.
    /// </summary>
    /// <param name="data">The file's bytes.</param>
    /// <param name="passphrase">The passphrase it was made with.</param>
    /// <returns>The text.</returns>
    /// <exception cref="CryptographicException">Wrong passphrase, not an export file, or the file was changed.</exception>
    public static string DecryptFromExport(byte[] data, string passphrase)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentException.ThrowIfNullOrEmpty(passphrase);
        if (data.Length < ExportMark.Length + 4 + SaltSize + NonceSize + TagSize
            || !data.AsSpan(0, ExportMark.Length).SequenceEqual(ExportMark))
        {
            throw new CryptographicException("Not a Waterpoort notes file.");
        }

        int iterations = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(ExportMark.Length, 4));

        // A sane range only, so a damaged or hostile file cannot make the phone work for hours.
        if (iterations is < 1 or > 10_000_000)
        {
            throw new CryptographicException("Not a Waterpoort notes file.");
        }

        byte[] salt = data.AsSpan(ExportMark.Length + 4, SaltSize).ToArray();
        byte[] key = KeyFromPassphrase(passphrase, salt, iterations);
        try
        {
            return Encoding.UTF8.GetString(Open(data, ExportMark, 4 + SaltSize, key));
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
    }

    /// <summary>
    /// Make a new random key.
    /// </summary>
    /// <returns>32 random bytes.</returns>
    public static byte[] NewKey()
    {
        return RandomNumberGenerator.GetBytes(KeySize);
    }

    /// <summary>
    /// Turn a passphrase into a key.
    /// </summary>
    /// <param name="passphrase">The passphrase.</param>
    /// <param name="salt">The file's random salt.</param>
    /// <param name="iterations">PBKDF2 rounds.</param>
    /// <returns>The 32-byte key.</returns>
    private static byte[] KeyFromPassphrase(string passphrase, byte[] salt, int iterations)
    {
        return Rfc2898DeriveBytes.Pbkdf2(passphrase, salt, iterations, HashAlgorithmName.SHA256, KeySize);
    }

    /// <summary>
    /// Encrypt: mark, header, nonce, tag, ciphertext. The mark and header are bound into the tag, so changing them
    /// (for example lowering the rounds) makes the file fail to open.
    /// </summary>
    /// <param name="mark">The file kind's mark.</param>
    /// <param name="header">Extra plain bytes after the mark (the export's rounds and salt; empty on the device).</param>
    /// <param name="plain">The bytes to hide.</param>
    /// <param name="key">The key.</param>
    /// <returns>The sealed bytes.</returns>
    private static byte[] Seal(byte[] mark, byte[] header, byte[] plain, byte[] key)
    {
        CheckKey(key);
        byte[] result = new byte[mark.Length + header.Length + NonceSize + TagSize + plain.Length];
        mark.CopyTo(result, 0);
        header.CopyTo(result, mark.Length);
        int at = mark.Length + header.Length;
        Span<byte> nonce = result.AsSpan(at, NonceSize);
        RandomNumberGenerator.Fill(nonce);
        Span<byte> tag = result.AsSpan(at + NonceSize, TagSize);
        Span<byte> cipher = result.AsSpan(at + NonceSize + TagSize);
        using AesGcm aes = new(key, TagSize);
        aes.Encrypt(nonce, plain, cipher, tag, result.AsSpan(0, at));
        CryptographicOperations.ZeroMemory(plain);
        return result;
    }

    /// <summary>
    /// Decrypt what Seal made.
    /// </summary>
    /// <param name="data">The sealed bytes.</param>
    /// <param name="mark">The expected mark.</param>
    /// <param name="headerSize">How many header bytes follow the mark.</param>
    /// <param name="key">The key.</param>
    /// <returns>The plain bytes.</returns>
    private static byte[] Open(byte[] data, byte[] mark, int headerSize, byte[] key)
    {
        ArgumentNullException.ThrowIfNull(data);
        CheckKey(key);
        int at = mark.Length + headerSize;
        if (data.Length < at + NonceSize + TagSize || !data.AsSpan(0, mark.Length).SequenceEqual(mark))
        {
            throw new CryptographicException("Not a Waterpoort notes file.");
        }

        ReadOnlySpan<byte> nonce = data.AsSpan(at, NonceSize);
        ReadOnlySpan<byte> tag = data.AsSpan(at + NonceSize, TagSize);
        ReadOnlySpan<byte> cipher = data.AsSpan(at + NonceSize + TagSize);
        byte[] plain = new byte[cipher.Length];
        using AesGcm aes = new(key, TagSize);
        aes.Decrypt(nonce, cipher, tag, plain, data.AsSpan(0, at));
        return plain;
    }

    /// <summary>
    /// Refuse a key of the wrong length.
    /// </summary>
    /// <param name="key">The key.</param>
    private static void CheckKey(byte[] key)
    {
        ArgumentNullException.ThrowIfNull(key);
        if (key.Length != KeySize)
        {
            throw new ArgumentException("The notes key must be 32 bytes.", nameof(key));
        }
    }
}
