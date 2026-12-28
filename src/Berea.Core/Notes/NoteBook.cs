// NOTE BOOK: the person's own study notes (Ondersoek, My aantekeninge), one note per study, kept on the device only
// and always encrypted (Notes/NoteCipher) with the platform's key (Platform/INoteKeySource).
//
// Kept small and tidy on purpose, so the app never clogs up and nobody has to clear its storage:
// - one file, notes.bin, rewritten whole in one step on each save (a half-written file is never left behind);
// - an emptied note is removed, not kept as an empty entry;
// - a note is at most 20 000 characters, an import file at most 5 MB;
// - no cache, log or old copy is kept anywhere.
//
// If the notes cannot be opened (the key is gone, or the file is damaged), they are never overwritten: the book stays
// closed and says so, and the file is left exactly as it was.

using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using Berea.Core.Platform;

namespace Berea.Core.Notes;

/// <summary>
/// The study notes, encrypted on the device.
/// </summary>
public sealed class NoteBook
{
    /// <summary>The notes file's name.</summary>
    public const string FileName = "notes.bin";

    /// <summary>The longest note kept, in characters; anything longer is cut off at this length.</summary>
    public const int MaxNoteLength = 20_000;

    /// <summary>The largest export file accepted for import, in bytes.</summary>
    public const int MaxImportBytes = 5 * 1024 * 1024;

    /// <summary>Guards the notes, which the study page saves while an export may be reading them.</summary>
    private readonly Lock _gate = new();

    /// <summary>Supplies the key.</summary>
    private readonly INoteKeySource _keys;

    /// <summary>What the clock says, for each note's time of change.</summary>
    private readonly TimeProvider _time;

    /// <summary>The notes, once opened; null until then.</summary>
    private Dictionary<string, NoteEntry>? _notes;

    /// <summary>
    /// Create the note book; nothing is read until the notes are first needed.
    /// </summary>
    /// <param name="folder">Berea's own data folder.</param>
    /// <param name="keys">The platform's key source.</param>
    /// <param name="time">The clock.</param>
    public NoteBook(string folder, INoteKeySource keys, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(keys);
        ArgumentNullException.ThrowIfNull(time);
        FilePath = Path.Combine(folder, FileName);
        _keys = keys;
        _time = time;
    }

    /// <summary>Gets the notes file's full path.</summary>
    public string FilePath { get; }

    /// <summary>
    /// Gets a value indicating whether the notes could be opened. False when the key or the file cannot be read;
    /// the notes are then shown as unavailable and never written over.
    /// </summary>
    public bool IsAvailable
    {
        get
        {
            lock (_gate)
            {
                return TryOpen();
            }
        }
    }

    /// <summary>Gets how many notes there are.</summary>
    public int Count
    {
        get
        {
            lock (_gate)
            {
                return TryOpen() ? _notes!.Count : 0;
            }
        }
    }

    /// <summary>
    /// Read a note.
    /// </summary>
    /// <param name="key">The study's key, e.g. "heidelberg|Sondag 1".</param>
    /// <returns>The note, or an empty text when there is none (or the notes cannot be opened).</returns>
    public string Get(string key)
    {
        lock (_gate)
        {
            return TryOpen() && _notes!.TryGetValue(key, out NoteEntry? note) ? note.Text : string.Empty;
        }
    }

    /// <summary>
    /// Keep a note, or remove it when it is empty, and save at once.
    /// </summary>
    /// <param name="key">The study's key.</param>
    /// <param name="text">The note's text.</param>
    /// <returns>False when the notes cannot be opened and nothing was saved.</returns>
    public bool Set(string key, string text)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);
        ArgumentNullException.ThrowIfNull(text);
        lock (_gate)
        {
            if (!TryOpen())
            {
                return false;
            }

            string kept = text.Length > MaxNoteLength ? text[..MaxNoteLength] : text;
            bool changed;
            if (kept.Trim().Length == 0)
            {
                changed = _notes!.Remove(key);
            }
            else
            {
                changed = !_notes!.TryGetValue(key, out NoteEntry? old) || old.Text != kept;
                if (changed)
                {
                    _notes[key] = new NoteEntry(kept, _time.GetUtcNow());
                }
            }

            if (changed)
            {
                Write();
            }

            return true;
        }
    }

    /// <summary>
    /// Make an export file of every note, locked with a passphrase, to move them to another phone or keep a copy.
    /// </summary>
    /// <param name="passphrase">The person's passphrase.</param>
    /// <param name="iterations">PBKDF2 rounds; the default except in tests.</param>
    /// <returns>The file's bytes.</returns>
    /// <exception cref="InvalidOperationException">The notes cannot be opened.</exception>
    public byte[] Export(string passphrase, int iterations = NoteCipher.ExportIterations)
    {
        string json;
        lock (_gate)
        {
            if (!TryOpen())
            {
                throw new InvalidOperationException("The notes cannot be opened.");
            }

            json = JsonSerializer.Serialize(new NotesFile(_notes!), NotesJsonContext.Default.NotesFile);
        }

        return NoteCipher.EncryptForExport(json, passphrase, iterations);
    }

    /// <summary>
    /// Bring in the notes from an export file. A study that has a note on both sides keeps the one changed last, so
    /// importing the same file twice, or an older file, never loses newer writing.
    /// </summary>
    /// <param name="data">The export file's bytes.</param>
    /// <param name="passphrase">The passphrase it was made with.</param>
    /// <returns>How many notes were added or replaced.</returns>
    /// <exception cref="CryptographicException">Wrong passphrase, or not an export file.</exception>
    /// <exception cref="InvalidOperationException">The notes on this device cannot be opened.</exception>
    public int Import(byte[] data, string passphrase)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (data.Length > MaxImportBytes)
        {
            throw new CryptographicException("The file is too large to be a Waterpoort notes file.");
        }

        NotesFile incoming = Parse(NoteCipher.DecryptFromExport(data, passphrase));
        lock (_gate)
        {
            if (!TryOpen())
            {
                throw new InvalidOperationException("The notes cannot be opened.");
            }

            int taken = 0;
            foreach ((string key, NoteEntry note) in incoming.Notes)
            {
                if (key.Length == 0 || note.Text.Trim().Length == 0)
                {
                    continue;
                }

                NoteEntry kept = note.Text.Length > MaxNoteLength ? note with { Text = note.Text[..MaxNoteLength] } : note;
                if (!_notes!.TryGetValue(key, out NoteEntry? mine) || mine.Changed < kept.Changed)
                {
                    _notes[key] = kept;
                    taken++;
                }
            }

            if (taken > 0)
            {
                Write();
            }

            return taken;
        }
    }

    /// <summary>
    /// Open the notes the first time they are needed.
    /// </summary>
    /// <returns>True when they are open.</returns>
    private bool TryOpen()
    {
        if (_notes is not null)
        {
            return true;
        }

        try
        {
            if (!File.Exists(FilePath))
            {
                // No notes yet. The key is made now, so the first save does not wait for it.
                _ = _keys.GetOrCreateKey();
                _notes = [];
                return true;
            }

            byte[] key = _keys.GetOrCreateKey();
            try
            {
                _notes = new Dictionary<string, NoteEntry>(Parse(NoteCipher.DecryptFromDevice(File.ReadAllBytes(FilePath), key)).Notes);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(key);
            }

            return true;
        }
        catch (Exception error) when (error is NoteKeyUnavailableException or CryptographicException or IOException
                                          or JsonException or UnauthorizedAccessException)
        {
            // Left closed, and the file left as it is: see the file comment.
            return false;
        }
    }

    /// <summary>
    /// Save every note, encrypted, replacing the file in one step.
    /// </summary>
    private void Write()
    {
        string json = JsonSerializer.Serialize(new NotesFile(_notes!), NotesJsonContext.Default.NotesFile);
        byte[] key = _keys.GetOrCreateKey();
        byte[] data;
        try
        {
            data = NoteCipher.EncryptForDevice(json, key);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }

        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        string part = FilePath + ".part";
        File.WriteAllBytes(part, data);
        File.Move(part, FilePath, overwrite: true);
    }

    /// <summary>
    /// Read the notes' JSON.
    /// </summary>
    /// <param name="json">The decrypted text.</param>
    /// <returns>The notes.</returns>
    private static NotesFile Parse(string json)
    {
        return JsonSerializer.Deserialize(json, NotesJsonContext.Default.NotesFile)
               ?? throw new JsonException("Empty notes file.");
    }
}

/// <summary>
/// One note.
/// </summary>
/// <param name="Text">What the person wrote.</param>
/// <param name="Changed">When it was last changed (UTC), to keep the newer note when two meet on import.</param>
public sealed record NoteEntry(string Text, DateTimeOffset Changed);

/// <summary>
/// The notes as they are stored (encrypted) and exported.
/// </summary>
/// <param name="Notes">Each study's note, by the study's key.</param>
internal sealed record NotesFile(IReadOnlyDictionary<string, NoteEntry> Notes);

/// <summary>
/// The notes' JSON shape, generated at build time so Android trimming keeps it working.
/// </summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(NotesFile))]
internal sealed partial class NotesJsonContext : JsonSerializerContext
{
}
