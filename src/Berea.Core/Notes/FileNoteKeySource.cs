// FILE NOTE KEY: the notes key kept in a file of its own, readable only by the user's own account (Linux file
// mode 600). Used on the desktop, which has no phone-style secure hardware Berea can rely on; the notes there are as
// safe as the computer's login. On Android the key is locked by the Android Keystore instead
// (Berea.Android/AndroidNoteKeySource). The key file sits apart from the notes file, and is never written into an
// export: an export has its own passphrase.

using Berea.Core.Platform;

namespace Berea.Core.Notes;

/// <summary>
/// Keeps the notes key in a private file.
/// </summary>
/// <param name="folder">Berea's own data folder.</param>
public sealed class FileNoteKeySource(string folder) : INoteKeySource
{
    /// <summary>The key file's name.</summary>
    public const string FileName = "notes.key";

    /// <summary>Gets the key file's full path.</summary>
    public string FilePath { get; } = Path.Combine(folder, FileName);

    /// <inheritdoc />
    public byte[] GetOrCreateKey()
    {
        if (File.Exists(FilePath))
        {
            byte[] key = File.ReadAllBytes(FilePath);
            if (key.Length != NoteCipher.KeySize)
            {
                throw new NoteKeyUnavailableException("The notes key file is damaged.");
            }

            return key;
        }

        byte[] fresh = NoteCipher.NewKey();
        Directory.CreateDirectory(folder);
        string part = FilePath + ".part";

        // Made private before the key is written into it, so it is never readable by others, even for a moment.
        using (FileStream stream = OperatingSystem.IsWindows()
                   ? new FileStream(part, FileMode.Create, FileAccess.Write)
                   : new FileStream(part, new FileStreamOptions
                   {
                       Mode = FileMode.Create,
                       Access = FileAccess.Write,
                       UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite,
                   }))
        {
            stream.Write(fresh);
        }

        File.Move(part, FilePath, overwrite: false);
        return fresh;
    }
}
