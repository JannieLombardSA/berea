// BOEKMERKE: the passages the reader has marked, the most recently marked first, each shown as a card as in the
// reader. Built afresh each time the page opens, so it always matches what is marked.

using Berea.App.Services;
using Berea.Core.Packs;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Berea.App.ViewModels;

/// <summary>
/// The bookmarks page in the Biblioteek.
/// </summary>
/// <param name="works">Every installed work, whose passages can be marked.</param>
/// <param name="bookmarks">The marked passages.</param>
public sealed partial class BookmarksViewModel(WorksFile works, Bookmarks bookmarks) : ViewModelBase
{
    /// <summary>Gets the marked passages as cards, the most recently marked first.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    private IReadOnlyList<PassageViewModel> _passages = [];

    /// <summary>Gets a value indicating whether nothing is marked yet (shows how to mark something).</summary>
    public bool IsEmpty => Passages.Count == 0;

    /// <summary>
    /// Read the marked passages again, for when the page opens.
    /// </summary>
    /// <remarks>
    /// Every passage of every work is keyed once, so each bookmark is found with one look-up rather than a search
    /// through every work. A key whose passage no longer exists (a work removed) is simply left out.
    /// </remarks>
    public void Refresh()
    {
        Dictionary<string, Marked> byKey = [];
        foreach (WorkSource work in works.All)
        {
            foreach (Passage passage in work.Passages)
            {
                byKey[Bookmarks.KeyOf(work.PackId, passage)] = new Marked(work, passage);
            }
        }

        Passages = [.. bookmarks.Keys
            .Where(byKey.ContainsKey)
            .Select(key => byKey[key])
            .Select(found => new PassageViewModel(found.Work.PackId, found.Work.Title, found.Passage, bookmarks))];
    }

    /// <summary>
    /// A passage together with the work it belongs to.
    /// </summary>
    /// <param name="Work">The work.</param>
    /// <param name="Passage">The passage.</param>
    private sealed record Marked(WorkSource Work, Passage Passage);
}
