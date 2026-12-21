// BOOKMARKS (Boekmerke): the passages the reader has marked, kept on the device only with the other settings.
// A passage is known by its pack id and its place in the original (e.g. "heidelberg|Lord's Day 1, Q. 1"), which
// stays the same when a newer pack corrects a translation, so bookmarks survive pack updates.

using Berea.Core.Packs;
using Berea.Core.Settings;
using CommunityToolkit.Mvvm.Messaging;

namespace Berea.App.Services;

/// <summary>
/// Sent when a bookmark is added or removed, so every view of that passage shows it at once. Sent through the
/// weak messenger, which never keeps a screen alive just because it listens.
/// </summary>
/// <param name="Key">The passage that changed.</param>
public sealed record BookmarkChanged(string Key);

/// <summary>
/// The marked passages.
/// </summary>
/// <param name="store">Where the settings, bookmarks included, are kept.</param>
public sealed class Bookmarks(SettingsStore store)
{
    /// <summary>
    /// Gets the marked passages' keys, the most recently marked first.
    /// </summary>
    public IReadOnlyList<string> Keys => store.Load().Bookmarks ?? [];

    /// <summary>
    /// Make a passage's key.
    /// </summary>
    /// <param name="packId">The pack the passage comes from, e.g. "heidelberg".</param>
    /// <param name="passage">The passage.</param>
    /// <returns>The key.</returns>
    public static string KeyOf(string packId, Passage passage)
    {
        ArgumentNullException.ThrowIfNull(passage);
        return packId + "|" + passage.SourceRef;
    }

    /// <summary>
    /// Whether a passage is marked.
    /// </summary>
    /// <param name="key">The passage's key.</param>
    /// <returns>True when marked.</returns>
    public bool Contains(string key)
    {
        return Keys.Contains(key);
    }

    /// <summary>
    /// Mark a passage, or remove its mark, save at once, and tell every view of it.
    /// </summary>
    /// <param name="key">The passage's key.</param>
    public void Toggle(string key)
    {
        AppSettings now = store.Load();
        List<string> keys = [.. now.Bookmarks ?? []];
        if (!keys.Remove(key))
        {
            keys.Insert(0, key);
        }

        store.Save(now with { Bookmarks = keys });
        WeakReferenceMessenger.Default.Send(new BookmarkChanged(key));
    }
}
