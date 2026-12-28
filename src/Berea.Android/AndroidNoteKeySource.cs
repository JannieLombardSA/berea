// ANDROID NOTES KEY: the key that locks the study notes, itself locked by a key in the phone's secure hardware (the
// Android Keystore). The Keystore key never leaves that hardware and cannot be copied off the phone, so a copy of
// Waterpoort's files (a backup, a computer reading the phone's storage) holds nothing that opens the notes. Moving
// notes to another phone goes through an export with a password of the person's own (Instellings, My aantekeninge).
//
// The notes key itself is 32 random bytes, kept in notes.key.wrapped as: IV length (1 byte) | IV | the key encrypted
// with AES-GCM by the Keystore key. If the Keystore key is gone (the phone's secure storage was reset), the notes
// cannot be opened, and they are left untouched rather than replaced (Berea.Core/Notes/NoteBook).

using Android.Security.Keystore;
using Berea.Core.Notes;
using Berea.Core.Platform;
using Java.Security;
using Javax.Crypto;
using Javax.Crypto.Spec;

namespace Berea.Android;

/// <summary>
/// The notes key, locked by the Android Keystore.
/// </summary>
/// <param name="folder">Waterpoort's own private data folder.</param>
public sealed class AndroidNoteKeySource(string folder) : INoteKeySource
{
    /// <summary>The Keystore key's name.</summary>
    private const string Alias = "waterpoort-notes";

    /// <summary>The Android Keystore's provider name.</summary>
    private const string Provider = "AndroidKeyStore";

    /// <summary>AES-GCM as Android's Cipher names it.</summary>
    private const string Transformation = "AES/GCM/NoPadding";

    /// <summary>The GCM tag length in bits.</summary>
    private const int TagBits = 128;

    /// <summary>Guards the key while it is first made.</summary>
    private readonly Lock _gate = new();

    /// <summary>The notes key once unlocked, kept in memory while Waterpoort runs, so the Keystore is asked once.</summary>
    private byte[]? _key;

    /// <summary>Gets the wrapped key file's full path.</summary>
    private string FilePath { get; } = Path.Combine(folder, "notes.key.wrapped");

    /// <inheritdoc />
    public byte[] GetOrCreateKey()
    {
        lock (_gate)
        {
            _key ??= File.Exists(FilePath) ? Unwrap() : CreateAndWrap();

            // A copy: the note book wipes what it is given once it is done with it.
            return (byte[])_key.Clone();
        }
    }

    /// <summary>
    /// Read and unlock the notes key.
    /// </summary>
    /// <returns>The key.</returns>
    private byte[] Unwrap()
    {
        try
        {
            byte[] stored = File.ReadAllBytes(FilePath);
            int ivLength = stored[0];
            byte[] iv = stored.AsSpan(1, ivLength).ToArray();
            byte[] sealedKey = stored.AsSpan(1 + ivLength).ToArray();
            IKey keystoreKey = KeystoreKey(create: false)
                               ?? throw new NoteKeyUnavailableException("The Keystore key is gone.");
            Cipher cipher = Cipher.GetInstance(Transformation)!;
            cipher.Init(CipherMode.DecryptMode, keystoreKey, new GCMParameterSpec(TagBits, iv));
            byte[] key = cipher.DoFinal(sealedKey)!;
            return key.Length == NoteCipher.KeySize ? key : throw new NoteKeyUnavailableException("The notes key is damaged.");
        }
        catch (Exception error) when (error is GeneralSecurityException or Java.Lang.Exception or IOException
                                          or IndexOutOfRangeException or ArgumentOutOfRangeException)
        {
            throw new NoteKeyUnavailableException("The notes key cannot be unlocked.", error);
        }
    }

    /// <summary>
    /// Make a new notes key, lock it with the Keystore key and save it.
    /// </summary>
    /// <returns>The new key.</returns>
    private byte[] CreateAndWrap()
    {
        try
        {
            byte[] key = NoteCipher.NewKey();
            IKey keystoreKey = KeystoreKey(create: true)!;
            Cipher cipher = Cipher.GetInstance(Transformation)!;
            cipher.Init(CipherMode.EncryptMode, keystoreKey);
            byte[] iv = cipher.GetIV()!;
            byte[] sealedKey = cipher.DoFinal(key)!;

            byte[] stored = new byte[1 + iv.Length + sealedKey.Length];
            stored[0] = (byte)iv.Length;
            iv.CopyTo(stored, 1);
            sealedKey.CopyTo(stored, 1 + iv.Length);
            Directory.CreateDirectory(folder);
            string part = FilePath + ".part";
            File.WriteAllBytes(part, stored);
            File.Move(part, FilePath, overwrite: false);
            return key;
        }
        catch (Exception error) when (error is GeneralSecurityException or Java.Lang.Exception or IOException)
        {
            throw new NoteKeyUnavailableException("The notes key cannot be made.", error);
        }
    }

    /// <summary>
    /// The Keystore key, made the first time when asked to.
    /// </summary>
    /// <param name="create">Whether to make it if it is not there.</param>
    /// <returns>The key, or null when it is not there and was not to be made.</returns>
    private static IKey? KeystoreKey(bool create)
    {
        KeyStore store = KeyStore.GetInstance(Provider)!;
        store.Load(null);
        if (store.GetKey(Alias, null) is { } existing)
        {
            return existing;
        }

        if (!create)
        {
            return null;
        }

        KeyGenerator generator = KeyGenerator.GetInstance(KeyProperties.KeyAlgorithmAes, Provider)!;
        generator.Init(new KeyGenParameterSpec.Builder(Alias, KeyStorePurpose.Encrypt | KeyStorePurpose.Decrypt)
            .SetBlockModes(KeyProperties.BlockModeGcm)!
            .SetEncryptionPaddings(KeyProperties.EncryptionPaddingNone)!
            .SetKeySize(256)!
            .Build());
        return generator.GenerateKey();
    }
}
