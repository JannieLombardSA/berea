// BIBLIOTEEK: the way deeper. The home page is a bookshelf: one book per work (the Catechism, the Dordtse
// Leerreëls, Calvin) and, on the shelf below, the reader's bookmarks, the Persone gallery and the Erkennings page.
// Each opens inside the same tab, with a back button. A book opened from the shelf is remembered while its work is
// read, so the view can play the book opening and, on the way back, closing (Animating and IsClosing).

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
    [NotifyPropertyChangedFor(nameof(IsHome), nameof(IsScrollOpen), nameof(OpenBook), nameof(HasBookMenu))]
    private ViewModelBase? _page;

    /// <summary>Gets or sets the book whose opening or closing the view is playing; null when none is.</summary>
    [ObservableProperty]
    private WorkTileViewModel? _animating;

    /// <summary>Gets or sets a value indicating whether the book in <see cref="Animating"/> is closing, not opening.</summary>
    [ObservableProperty]
    private bool _isClosing;

    /// <summary>The book whose work is open, when it was opened from the shelf.</summary>
    private WorkTileViewModel? _openedFrom;

    /// <summary>
    /// Create the library.
    /// </summary>
    /// <param name="works">Every installed work.</param>
    /// <param name="people">The Persone profiles.</param>
    /// <param name="settings">Where the reading positions are kept.</param>
    /// <param name="bookmarks">The marked passages.</param>
    /// <param name="shelf">How each work looks as a book.</param>
    /// <param name="credits">The Erkennings page's content.</param>
    /// <param name="privacy">The privacy policy.</param>
    /// <param name="links">Opens a web address, for a book's PDF.</param>
    public LibraryViewModel(
        WorksFile works,
        PeopleFile people,
        SettingsStore settings,
        Bookmarks bookmarks,
        ShelfFile shelf,
        CreditsFile credits,
        PrivacyFile privacy,
        ILinkOpener links)
    {
        ArgumentNullException.ThrowIfNull(works);
        ArgumentNullException.ThrowIfNull(people);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(bookmarks);
        ArgumentNullException.ThrowIfNull(shelf);
        ArgumentNullException.ThrowIfNull(credits);
        ArgumentNullException.ThrowIfNull(privacy);
        ArgumentNullException.ThrowIfNull(links);
        Works = [.. works.All.Select((work, index) =>
        {
            ShelfBookSource look = LookOf(work, index, shelf);
            ReaderViewModel reader = new(work, settings, bookmarks)
            {
                IsScroll = look.Colour == WorkTileViewModel.ScrollColour,
                LetterLook = look.Letter,
                ShareTogether = look.ShareTogether ?? [],
                PdfAddress = Uri.TryCreate(look.Pdf, UriKind.Absolute, out Uri? pdf) ? pdf : null,
                Links = links,
            };
            return new WorkTileViewModel(reader, look, Open);
        })];

        // The Catechism's reader is the one the feed and the guide open; an empty one stands in if it is missing.
        WorkSource none = new(CatechismSource.PackId, string.Empty, string.Empty, []);
        Reader = Works.FirstOrDefault(tile => tile.Reader.PackId == CatechismSource.PackId)?.Reader
            ?? new ReaderViewModel(none, settings, bookmarks);
        Bookmarks = new BookmarksViewModel(works, bookmarks);
        People = new PeopleViewModel(people, OpenPerson);
        Privacy = new PrivacyViewModel(privacy, null);
        Credits = new CreditsViewModel(credits, () => Page = Privacy);
        PeoplePortrait = $"avares://Berea.App/Assets/People/Portraits/{shelf.PeoplePortrait}";
    }

    /// <summary>Gets one book per work for the shelf, the Catechism first.</summary>
    public IReadOnlyList<WorkTileViewModel> Works { get; }

    /// <summary>Gets the Catechism reader, which the feed opens at a Sondag.</summary>
    public ReaderViewModel Reader { get; }

    /// <summary>Gets the bookmarks page.</summary>
    public BookmarksViewModel Bookmarks { get; }

    /// <summary>Gets the Persone gallery.</summary>
    public PeopleViewModel People { get; }

    /// <summary>Gets the Erkennings page.</summary>
    public CreditsViewModel Credits { get; }

    /// <summary>Gets the privacy policy, opened from the Erkennings page under the library's back button.</summary>
    public PrivacyViewModel Privacy { get; }

    /// <summary>Gets the portrait in the frame that stands for Persone on the shelf.</summary>
    public string PeoplePortrait { get; }

    /// <summary>Gets a value indicating whether the library's home page is showing.</summary>
    public bool IsHome => Page is null;

    /// <summary>Gets a value indicating whether the open page is a scroll, which stands against the shelf's wall.</summary>
    public bool IsScrollOpen => Page is ReaderViewModel { IsScroll: true };

    /// <summary>
    /// Gets the book being read, when the open page is a book (not a scroll): its contents menu stands at the top
    /// right, on the same row as the way back (Views/LibraryView).
    /// </summary>
    public ReaderViewModel? OpenBook => Page is ReaderViewModel { IsScroll: false } reader ? reader : null;

    /// <summary>Gets a value indicating whether a book is open, so its menu shows.</summary>
    public bool HasBookMenu => OpenBook is not null;

    /// <summary>
    /// Another page opened: words chosen on the one left are let go, so the bar for them does not stay behind.
    /// </summary>
    /// <param name="value">The new page.</param>
    partial void OnPageChanged(ViewModelBase? value)
    {
        TextSelection.Current?.Clear();
    }

    /// <summary>
    /// Open the reader at a Sondag.
    /// </summary>
    /// <param name="section">The Sondag, e.g. "Sondag 3".</param>
    public void OpenReaderAt(string section)
    {
        Reader.OpenSection(section);
        _openedFrom = null;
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
    /// Choose how a work looks on the shelf: as the shelf file describes it, or else as a plain book in the next
    /// leather in turn.
    /// </summary>
    /// <param name="work">The work.</param>
    /// <param name="index">Its place on the shelf.</param>
    /// <param name="shelf">The shelf file.</param>
    /// <returns>The book's look.</returns>
    private static ShelfBookSource LookOf(WorkSource work, int index, ShelfFile shelf)
    {
        // A work with no entry of its own takes the leathers in turn; a scroll is never a pattern for a book.
        List<ShelfBookSource> leathers = shelf.Books.Where(book => book.Colour != WorkTileViewModel.ScrollColour).ToList();
        return shelf.Books.FirstOrDefault(book => book.PackId == work.PackId)
            ?? WorkTileViewModel.PlainLook(work.Title, work.PackId, leathers[index % leathers.Count]);
    }

    /// <summary>
    /// Open a work's reader where the user last was, and let the view play the book opening over it.
    /// </summary>
    /// <param name="book">The work's book on the shelf.</param>
    private void Open(WorkTileViewModel book)
    {
        _openedFrom = book;
        book.Reader.OfferResume();
        Page = book.Reader;
        IsClosing = false;
        Animating = book;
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

    /// <summary>Open the Erkennings page.</summary>
    [RelayCommand]
    private void OpenCredits()
    {
        Page = Credits;
    }

    /// <summary>
    /// Go back: from a profile to the gallery, from the privacy policy to the Erkennings page, from anything else to
    /// the library's home page. A work opened from the
    /// shelf goes back onto it: the view plays its book closing.
    /// </summary>
    [RelayCommand]
    private void Back()
    {
        if (Page is PersonViewModel)
        {
            Page = People;
            return;
        }

        if (Page == Privacy)
        {
            Page = Credits;
            return;
        }

        WorkTileViewModel? book = _openedFrom is { } opened && Page == opened.Reader ? opened : null;
        _openedFrom = null;
        Page = null;
        if (book is not null)
        {
            IsClosing = true;
            Animating = book;
        }
    }

    /// <summary>The view has finished (or skipped) the book's opening or closing.</summary>
    [RelayCommand]
    private void FinishAnimation()
    {
        Animating = null;
        IsClosing = false;
    }
}
