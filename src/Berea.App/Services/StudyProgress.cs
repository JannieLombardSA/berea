// STUDY PROGRESS (Ondersoek): which studies are marked done, which Scripture references were ticked off as read, and
// the study opened last. Kept with the other settings on the device only. These are only marks, never the person's
// own words: the notes are kept apart and encrypted (Berea.Core/Notes/NoteBook).

using Berea.Core.Settings;

namespace Berea.App.Services;

/// <summary>
/// The marks made while studying.
/// </summary>
/// <param name="store">Where the settings are kept.</param>
public sealed class StudyProgress(SettingsStore store)
{
    /// <summary>Gets the study opened last, or null before any.</summary>
    public string? LastStudy => store.Load().LastStudy;

    /// <summary>
    /// Whether a study is marked done.
    /// </summary>
    /// <param name="key">The study's key.</param>
    /// <returns>True when done.</returns>
    public bool IsDone(string key)
    {
        return store.Load().StudiesDone?.Contains(key) == true;
    }

    /// <summary>
    /// Mark a study done or open again.
    /// </summary>
    /// <param name="key">The study's key.</param>
    /// <param name="done">True for done.</param>
    public void SetDone(string key, bool done)
    {
        AppSettings now = store.Load();
        List<string> keys = [.. now.StudiesDone ?? []];
        keys.Remove(key);
        if (done)
        {
            keys.Add(key);
        }

        store.Save(now with { StudiesDone = keys });
    }

    /// <summary>
    /// The references ticked off in a study.
    /// </summary>
    /// <param name="key">The study's key.</param>
    /// <returns>The references, e.g. "Rom. 3:20".</returns>
    public IReadOnlySet<string> ReferencesRead(string key)
    {
        return store.Load().ReferencesRead?.GetValueOrDefault(key) is { } read ? read.ToHashSet() : [];
    }

    /// <summary>
    /// Tick a reference off as read, or take the tick away.
    /// </summary>
    /// <param name="key">The study's key.</param>
    /// <param name="reference">The reference.</param>
    /// <param name="read">True for read.</param>
    public void SetReferenceRead(string key, string reference, bool read)
    {
        AppSettings now = store.Load();
        Dictionary<string, IReadOnlyList<string>> all = now.ReferencesRead is { } old ? new(old) : [];
        List<string> references = [.. all.GetValueOrDefault(key) ?? []];
        references.Remove(reference);
        if (read)
        {
            references.Add(reference);
        }

        if (references.Count == 0)
        {
            all.Remove(key);
        }
        else
        {
            all[key] = references;
        }

        store.Save(now with { ReferencesRead = all });
    }

    /// <summary>
    /// Remember the study opened last.
    /// </summary>
    /// <param name="key">The study's key.</param>
    public void SetLastStudy(string key)
    {
        AppSettings now = store.Load();
        if (now.LastStudy != key)
        {
            store.Save(now with { LastStudy = key });
        }
    }
}
