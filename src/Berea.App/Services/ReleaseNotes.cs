// RELEASE NOTES: "Wat het verander of bygekom", shown once after an update (Assets/Notes/notes.json). A new
// installation does not get them: the guide introduces Berea instead, and the notes so far count as seen.

using System.Text;
using Berea.App.Feed;
using Berea.App.Resources;
using Berea.Core.Settings;

namespace Berea.App.Services;

/// <summary>
/// What changed since the last time Waterpoort was opened.
/// </summary>
/// <param name="Text">The notes, newest first, a line per change.</param>
/// <param name="SeenBefore">The newest note seen before this update; guide steps newer than it show what is new.</param>
public sealed record UnseenNotes(string Text, int SeenBefore);

/// <summary>
/// The notes on what changed, and which of them this person has seen.
/// </summary>
/// <param name="file">The notes.</param>
/// <param name="store">Where the newest seen note's number is kept.</param>
public sealed class ReleaseNotes(NotesFile file, SettingsStore store)
{
    /// <summary>
    /// Get the notes this person has not seen yet, newest first, as one text with a line per change, and mark them
    /// seen.
    /// </summary>
    /// <returns>The text and the newest note seen before; null when there is nothing new, or on a new installation.</returns>
    public UnseenNotes? TakeUnseen()
    {
        AppSettings settings = store.Load();
        int newest = file.Notes.Count == 0 ? 0 : file.Notes.Max(n => n.Id);
        if (settings.NotesSeen >= newest)
        {
            return null;
        }

        store.Save(settings with { NotesSeen = newest });
        if (!settings.GuideSeen)
        {
            // A new installation: the guide shows instead.
            return null;
        }

        bool english = Strings.Culture?.TwoLetterISOLanguageName == "en";
        StringBuilder text = new();
        foreach (NoteSource note in file.Notes.Where(n => n.Id > settings.NotesSeen).OrderByDescending(n => n.Id))
        {
            foreach (string line in english ? note.En : note.Af)
            {
                text.Append(text.Length == 0 ? string.Empty : "\n\n").Append("• ").Append(line);
            }
        }

        return new UnseenNotes(text.ToString(), settings.NotesSeen);
    }
}
