// BOEKMERKE: the passages the reader has marked, the most recently marked first, each shown as a card as in the
// reader. Built afresh each time the page opens, so it always matches what is marked.

using Berea.App.Services;

namespace Berea.App.ViewModels;

/// <summary>
/// The bookmarks page in the Biblioteek.
/// </summary>
/// <param name="catechism">The Catechism, whose passages can be marked.</param>
/// <param name="bookmarks">The marked passages.</param>
public sealed class BookmarksViewModel(CatechismSource catechism, Bookmarks bookmarks) : ViewModelBase
{
    /// <summary>Gets the marked passages as cards, the most recently marked first.</summary>
    public IReadOnlyList<PassageViewModel> Passages { get; private set; } = [];

    /// <summary>Gets a value indicating whether nothing is marked yet (shows how to mark something).</summary>
    public bool IsEmpty => Passages.Count == 0;

    /// <summary>
    /// Read the marked passages again, for when the page opens.
    /// </summary>
    public void Refresh()
    {
        Passages = [.. bookmarks.Keys
            .Select(key => catechism.Passages.FirstOrDefault(
                passage => Bookmarks.KeyOf(CatechismSource.PackId, passage) == key))
            .OfType<Core.Packs.Passage>()
            .Select(passage => new PassageViewModel(CatechismSource.PackId, catechism.Title, passage, bookmarks))];
        OnPropertyChanged(nameof(Passages));
        OnPropertyChanged(nameof(IsEmpty));
    }
}
