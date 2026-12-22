// BIBLIOTEEK: the way deeper. The home page lists what can be read: one tile per work (the Catechism, the
// Dordtse Leerreëls, Calvin), the reader's bookmarks and the Persone gallery. Each opens inside the same tab, with a
// back button.

using Berea.App.Feed;
using Berea.App.Services;
using Berea.Core.Settings;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Berea.App.ViewModels;

/// <summary>
/// The Biblioteek tab and what opens inside it.
/// </summary>
public sealed partial class LibraryViewModel : ViewModelBase
{
    /// <summary>Gets or sets the page open inside the library; null for the library's own home page.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsHome))]
    private ViewModelBase? _page;

    /// <summary>
    /// Create the library.
    /// </summary>
    /// <param name="works">Every installed work.</param>
    /// <param name="people">The Persone profiles.</param>
    /// <param name="settings">Where the reading positions are kept.</param>
    /// <param name="bookmarks">The marked passages.</param>
    public LibraryViewModel(WorksFile works, PeopleFile people, SettingsStore settings, Bookmarks bookmarks)
    {
        ArgumentNullException.ThrowIfNull(works);
        ArgumentNullException.ThrowIfNull(people);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(bookmarks);
        Works = [.. works.All.Select(work => new WorkTileViewModel(new ReaderViewModel(work, settings, bookmarks), Open))];

        // The Catechism's reader is the one the feed and the guide open; an empty one stands in if it is missing.
        WorkSource none = new(CatechismSource.PackId, string.Empty, string.Empty, []);
        Reader = Works.FirstOrDefault(tile => tile.Reader.PackId == CatechismSource.PackId)?.Reader
            ?? new ReaderViewModel(none, settings, bookmarks);
        Bookmarks = new BookmarksViewModel(works, bookmarks);
        People = new PeopleViewModel(people, OpenPerson);
    }

    /// <summary>Gets one tile per work for the home page, the Catechism first.</summary>
    public IReadOnlyList<WorkTileViewModel> Works { get; }

    /// <summary>Gets the Catechism reader, which the feed opens at a Sondag.</summary>
    public ReaderViewModel Reader { get; }

    /// <summary>Gets the bookmarks page.</summary>
    public BookmarksViewModel Bookmarks { get; }

    /// <summary>Gets the Persone gallery.</summary>
    public PeopleViewModel People { get; }

    /// <summary>Gets a value indicating whether the library's home page is showing.</summary>
    public bool IsHome => Page is null;

    /// <summary>
    /// Open the reader at a Sondag.
    /// </summary>
    /// <param name="section">The Sondag, e.g. "Sondag 3".</param>
    public void OpenReaderAt(string section)
    {
        Reader.OpenSection(section);
        Page = Reader;
    }

    /// <summary>
    /// Open one person's profile.
    /// </summary>
    /// <param name="id">The person's id.</param>
    public void OpenPerson(string id)
    {
        PersonSource? person = People.Find(id);
        Page = person is null ? People : new PersonViewModel(person);
    }

    /// <summary>
    /// Open a work's reader where the user last was.
    /// </summary>
    /// <param name="reader">The work's reader.</param>
    private void Open(ReaderViewModel reader)
    {
        Page = reader;
    }

    /// <summary>Open the bookmarks, read afresh.</summary>
    [RelayCommand]
    private void OpenBookmarks()
    {
        Bookmarks.Refresh();
        Page = Bookmarks;
    }

    /// <summary>Open the Persone gallery.</summary>
    [RelayCommand]
    private void OpenPeople()
    {
        Page = People;
    }

    /// <summary>Go back: from a profile to the gallery, from anything else to the library's home page.</summary>
    [RelayCommand]
    private void Back()
    {
        Page = Page is PersonViewModel ? People : null;
    }
}
