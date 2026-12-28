// NOTE BOOK TESTS: the study notes are encrypted on disk, survive a restart, move to another "phone" only with the
// right passphrase, keep the newer note when two meet, stay small however often they are saved, and are never
// written over when they cannot be opened.

using System.Security.Cryptography;
using System.Text;
using Berea.Core.Notes;
using Berea.Core.Platform;

namespace Berea.Core.Tests;

/// <summary>
/// Tests for <see cref="NoteBook"/> and <see cref="NoteCipher"/>.
/// </summary>
public sealed class NoteBookTests : IDisposable
{
    /// <summary>Few PBKDF2 rounds, so the tests run quickly; the app uses the full number.</summary>
    private const int TestIterations = 1_000;

    /// <summary>A fresh folder for each test, as one phone.</summary>
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "berea-notes-" + Guid.NewGuid().ToString("N"));

    /// <summary>A second folder, as another phone.</summary>
    private readonly string _otherFolder = Path.Combine(Path.GetTempPath(), "berea-notes-" + Guid.NewGuid().ToString("N"));

    /// <summary>
    /// Remove the test's folders.
    /// </summary>
    public void Dispose()
    {
        foreach (string folder in new[] { _folder, _otherFolder })
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }
    }

    /// <summary>
    /// A note comes back after a restart, and the file on disk does not contain its words.
    /// </summary>
    [Fact]
    public void NoteIsKeptEncrypted()
    {
        NoteBook book = Open(_folder);
        Assert.True(book.Set("heidelberg|Sondag 1", "My enigste troos is geheim."));

        NoteBook again = Open(_folder);
        Assert.Equal("My enigste troos is geheim.", again.Get("heidelberg|Sondag 1"));

        byte[] onDisk = File.ReadAllBytes(again.FilePath);
        Assert.DoesNotContain("troos", Encoding.UTF8.GetString(onDisk), StringComparison.Ordinal);
    }

    /// <summary>
    /// On Linux and Android the key file is readable by the user's own account only.
    /// </summary>
    [Fact]
    public void KeyFileIsPrivate()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        FileNoteKeySource keys = new(_folder);
        _ = keys.GetOrCreateKey();
        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(keys.FilePath));
    }

    /// <summary>
    /// An emptied note is removed, not kept as an empty entry.
    /// </summary>
    [Fact]
    public void EmptiedNoteIsRemoved()
    {
        NoteBook book = Open(_folder);
        book.Set("dordt|1", "Iets");
        book.Set("dordt|1", "   ");
        Assert.Equal(0, Open(_folder).Count);
    }

    /// <summary>
    /// A very long note is cut at the limit.
    /// </summary>
    [Fact]
    public void LongNoteIsCut()
    {
        NoteBook book = Open(_folder);
        book.Set("k", new string('a', NoteBook.MaxNoteLength + 500));
        Assert.Equal(NoteBook.MaxNoteLength, Open(_folder).Get("k").Length);
    }

    /// <summary>
    /// Thousands of saves leave one small file and nothing else behind: no growth, no leftovers.
    /// </summary>
    [Fact]
    public void ManySavesDoNotGrowTheFolder()
    {
        NoteBook book = Open(_folder);
        for (int i = 0; i < 2_000; i++)
        {
            book.Set("heidelberg|Sondag " + (i % 5), "Aantekening nommer " + i);
        }

        string[] files = Directory.GetFiles(_folder);
        Assert.Equal(2, files.Length); // the notes and the key, nothing more
        Assert.True(new FileInfo(book.FilePath).Length < 2_000, "five short notes must stay well under 2 kB");
    }

    /// <summary>
    /// Notes move to another phone with the passphrase, and only with it.
    /// </summary>
    [Fact]
    public void ExportMovesNotesWithThePassphrase()
    {
        NoteBook mine = Open(_folder);
        mine.Set("heidelberg|Sondag 1", "Troos");
        mine.Set("heidelberg|Sondag 2", "Ellende");
        byte[] file = mine.Export("korrek perd battery", TestIterations);

        NoteBook other = Open(_otherFolder);
        Assert.Throws<AuthenticationTagMismatchException>(() => other.Import(file, "verkeerd"));
        Assert.Equal(0, other.Count);

        Assert.Equal(2, other.Import(file, "korrek perd battery"));
        Assert.Equal("Troos", other.Get("heidelberg|Sondag 1"));
        Assert.Equal("Ellende", Open(_otherFolder).Get("heidelberg|Sondag 2"));
    }

    /// <summary>
    /// Importing again, or an older file, never replaces a note written since.
    /// </summary>
    [Fact]
    public void ImportKeepsTheNewerNote()
    {
        ManualClock clock = new(new DateTimeOffset(2027, 1, 1, 8, 0, 0, TimeSpan.Zero));
        NoteBook mine = new(_folder, new FileNoteKeySource(_folder), clock);
        mine.Set("k", "Oud");
        byte[] file = mine.Export("wagwoord", TestIterations);

        clock.Now = clock.Now.AddDays(1);
        mine.Set("k", "Nuut");
        Assert.Equal(0, mine.Import(file, "wagwoord"));
        Assert.Equal("Nuut", mine.Get("k"));
    }

    /// <summary>
    /// A file that was changed, or is not an export at all, is refused.
    /// </summary>
    [Fact]
    public void ChangedOrForeignFileIsRefused()
    {
        NoteBook mine = Open(_folder);
        mine.Set("k", "Teks");
        byte[] file = mine.Export("wagwoord", TestIterations);
        file[^1] ^= 1;

        NoteBook other = Open(_otherFolder);
        Assert.ThrowsAny<CryptographicException>(() => other.Import(file, "wagwoord"));
        Assert.ThrowsAny<CryptographicException>(() => other.Import("nie 'n lêer nie"u8.ToArray(), "wagwoord"));
    }

    /// <summary>
    /// With the key gone, the notes stay closed and their file is left exactly as it was.
    /// </summary>
    [Fact]
    public void LostKeyNeverOverwritesTheNotes()
    {
        NoteBook mine = Open(_folder);
        mine.Set("k", "Kosbaar");
        byte[] before = File.ReadAllBytes(mine.FilePath);
        File.Delete(Path.Combine(_folder, FileNoteKeySource.FileName));

        NoteBook after = Open(_folder);
        Assert.False(after.IsAvailable);
        Assert.False(after.Set("k", "Oorskryf"));
        Assert.Equal(before, File.ReadAllBytes(mine.FilePath));
    }

    /// <summary>
    /// Open a note book in a folder, with a key file there.
    /// </summary>
    /// <param name="folder">The folder.</param>
    /// <returns>The note book.</returns>
    private static NoteBook Open(string folder)
    {
        return new NoteBook(folder, new FileNoteKeySource(folder), TimeProvider.System);
    }

    /// <summary>
    /// A clock the test sets by hand.
    /// </summary>
    /// <param name="now">The starting time.</param>
    private sealed class ManualClock(DateTimeOffset now) : TimeProvider
    {
        /// <summary>Gets or sets the time.</summary>
        public DateTimeOffset Now { get; set; } = now;

        /// <inheritdoc />
        public override DateTimeOffset GetUtcNow()
        {
            return Now;
        }
    }
}
