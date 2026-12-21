// BIBLIOTEEK: the way deeper. The home page lists what can be read; from there the Catechism reader (Sondag by
// Sondag), the Persone gallery and the reader's bookmarks open inside the same tab, with a back button.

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
    /// <param name="catechism">The Catechism.</param>
    /// <param name="people">The Persone profiles.</param>
    /// <param name="settings">Where the reading position is kept.</param>
    /// <param name="bookmarks">The marked passages.</param>
    public LibraryViewModel(CatechismSource catechism, PeopleFile people, SettingsStore settings, Bookmarks bookmarks)
    {
        ArgumentNullException.ThrowIfNull(catechism);
        ArgumentNullException.ThrowIfNull(people);
        CatechismTitle = catechism.Title;
        Reader = new ReaderViewModel(catechism, settings, bookmarks);
        Bookmarks = new BookmarksViewModel(catechism, bookmarks);
        People = new PeopleViewModel(people, OpenPerson);
    }

    /// <summary>Gets the Catechism's title, shown on the home page.</summary>
    public string CatechismTitle { get; }

    /// <summary>Gets the Catechism reader.</summary>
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

    /// <summary>Open the reader where the user last was.</summary>
    [RelayCommand]
    private void OpenReader()
    {
        Page = Reader;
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
