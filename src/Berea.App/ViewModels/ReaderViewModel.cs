// READER: one work section by section (the Catechism Sondag by Sondag, the Dordtse Leerreëls chapter by chapter),
// with the English source, the Scripture references and the notes. A page is one passage (ReaderViewModel.Pages.cs).
// Berea remembers the section and the page that were open last in every work, so each reader carries on where the
// user left off, and asks on opening whether to go on there or start at the beginning.

using System.Globalization;
using System.Text;
using Berea.App.Feed;
using Berea.App.Resources;
using Berea.App.Services;
using Berea.Core.Packs;
using Berea.Core.Settings;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Berea.App.ViewModels;

/// <summary>
/// The reader of one work.
/// </summary>
public sealed partial class ReaderViewModel : ViewModelBase
{
    /// <summary>The marked passages.</summary>
    private readonly Bookmarks _bookmarks;

    /// <summary>"{0} van {1}", prepared once.</summary>
    private static readonly CompositeFormat PositionFormat = CompositeFormat.Parse(Strings.Feed_Position);

    /// <summary>The work's passages, grouped by section in order.</summary>
    private readonly List<IGrouping<string, Passage>> _sections;

    /// <summary>The work's title.</summary>
    private readonly string _title;

    /// <summary>The pack the work comes from, which also names its reading place in the settings.</summary>
    private readonly string _packId;

    /// <summary>Where the reading position is kept.</summary>
    private readonly SettingsStore _settings;

    /// <summary>Every passage in order, for the scroll; null until first asked for.</summary>
    private List<PassageViewModel>? _allPassages;

    /// <summary>Gets or sets the index of the section being read.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Section), nameof(Position), nameof(SectionStart))]
    [NotifyCanExecuteChangedFor(nameof(PreviousCommand), nameof(NextCommand))]
    private int _index;

    /// <summary>
    /// Create the reader at the section read last.
    /// </summary>
    /// <param name="work">The work to read.</param>
    /// <param name="settings">Where the reading position is kept.</param>
    /// <param name="bookmarks">The marked passages.</param>
    public ReaderViewModel(WorkSource work, SettingsStore settings, Bookmarks bookmarks)
    {
        ArgumentNullException.ThrowIfNull(work);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(bookmarks);
        _bookmarks = bookmarks;
        _title = work.Title;
        _packId = work.PackId;
        Description = work.Description;
        _settings = settings;
        _sections = work.Passages.GroupBy(passage => passage.Section).ToList();
        AppSettings saved = settings.Load();
        _index = Math.Max(0, IndexOf(PlaceIn(saved)));
        _passages = MakePassages();
        _place = Math.Clamp(saved.ReadingPassages?.GetValueOrDefault(_packId) ?? 0, 0, Math.Max(0, _passages.Count - 1));
    }

    /// <summary>Gets the pack the work comes from, e.g. <c>dordt</c>.</summary>
    public string PackId => _packId;

    /// <summary>Gets the work's title.</summary>
    public string Title => _title;

    /// <summary>Gets one line about the work, for its tile in the library; empty when there is none.</summary>
    public string Description { get; }

    /// <summary>Gets the section being read, e.g. "Sondag 3"; empty if the work has no passages.</summary>
    public string Section => _sections.Count == 0 ? string.Empty : _sections[Index].Key;

    /// <summary>Gets every section's name in order, for the list beside the text on wide windows.</summary>
    public IReadOnlyList<string> Sections => _sections.Select(section => section.Key).ToList();

    /// <summary>Gets the position, e.g. "3 van 6".</summary>
    public string Position => string.Format(CultureInfo.CurrentCulture, PositionFormat, Index + 1, _sections.Count);

    /// <summary>
    /// Gets the section's passages. Made once per section (when the section changes), so the screen and anything
    /// else asking get the same passages, and nothing is rebuilt each time the list is read.
    /// </summary>
    [ObservableProperty]
    private List<PassageViewModel> _passages = [];

    /// <summary>
    /// Gets a value indicating whether the work is read as a scroll (the 95 Theses): every passage on one long page
    /// between the scroll's rolls, rather than section by section on cards.
    /// </summary>
    public bool IsScroll { get; init; }

    /// <summary>Gets what the letters shared from the scroll say about the work; null if the shelf file has none.</summary>
    public LetterSource? LetterLook { get; init; }

    /// <summary>Gets where the whole book can be downloaded as a PDF; null for a work without one.</summary>
    public Uri? PdfAddress { get; init; }

    /// <summary>Gets what opens a web address, for the PDF; null where there is nothing to open.</summary>
    public ILinkOpener? Links { get; init; }

    /// <summary>Gets a value indicating whether the work has a PDF to download.</summary>
    public bool HasPdf => PdfAddress is not null && Links is not null;

    /// <summary>
    /// Download the whole book as a PDF: the address opens in the device's browser, which saves it.
    /// </summary>
    /// <returns>A task that completes once the browser has been asked.</returns>
    [RelayCommand]
    private async Task OpenPdfAsync()
    {
        if (PdfAddress is not null && Links is not null)
        {
            _ = await Links.OpenAsync(PdfAddress).ConfigureAwait(true);
        }
    }

    /// <summary>
    /// Gets every passage of the work in order, for the scroll; made once, the first time it is asked for.
    /// </summary>
    public IReadOnlyList<PassageViewModel> AllPassages => _allPassages ??= MakeAllPassages();

    /// <summary>
    /// Gets the parts of the scroll whose verses are shared together through the verse picker, e.g. the Athanasian
    /// Creed; empty for a work without such parts.
    /// </summary>
    public IReadOnlyList<string> ShareTogether { get; init; } = [];

    /// <summary>
    /// Make every passage of the work for the scroll. A passage has its own Deel button, except in a part whose
    /// verses are shared together: there the part's first passage carries one Deel button that opens the picker.
    /// </summary>
    /// <returns>The passages, in order.</returns>
    private List<PassageViewModel> MakeAllPassages()
    {
        List<PassageViewModel> all = [];
        foreach (IGrouping<string, Passage> section in _sections)
        {
            bool together = ShareTogether.Contains(section.Key);
            int start = all.Count;
            foreach (Passage passage in section)
            {
                all.Add(new PassageViewModel(_packId, _title, passage, _bookmarks)
                {
                    IsFirst = all.Count == 0,
                    Letter = together
                        ? null
                        : new LetterViewModel(_title, PassageViewModel.LabelOf(passage), passage.AnswerAf, LetterLook),
                    ShareVersesCommand = together && all.Count == start
                        ? new RelayCommand(() => OpenVersePicker(section.Key))
                        : null,
                });
            }
        }

        return all;
    }

    /// <summary>
    /// Gets or sets the verse picker that is open over the scroll; null when none is.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsVersePickerOpen))]
    private VersePickerViewModel? _versePicker;

    /// <summary>Gets a value indicating whether the verse picker is open.</summary>
    public bool IsVersePickerOpen => VersePicker is not null;

    /// <summary>
    /// Open the verse picker for one part of the scroll.
    /// </summary>
    /// <param name="section">The part, e.g. "Geloofsbelydenis van Athanasius".</param>
    public void OpenVersePicker(string section)
    {
        VersePicker = new VersePickerViewModel(
            section,
            _title,
            AllPassages.Where(passage => passage.Section == section),
            LetterLook,
            () => VersePicker = null);
    }

    /// <summary>Gets where in <see cref="AllPassages"/> the open section starts, so the scroll can go there.</summary>
    public int SectionStart => _sections.Take(Index).Sum(section => section.Count());

    /// <summary>
    /// Open a section by name; an unknown name leaves the reader where it is.
    /// </summary>
    /// <param name="section">The section, e.g. "Sondag 3".</param>
    public void OpenSection(string section)
    {
        int found = IndexOf(section);
        if (found >= 0)
        {
            Index = found;
        }
    }

    /// <summary>
    /// A new section: make its passages, open its first page, and remember the place, so the reader opens there next
    /// time. (Going back a section opens its last page instead: the page turn sets that afterwards.)
    /// </summary>
    /// <param name="value">The new index.</param>
    partial void OnIndexChanged(int value)
    {
        Passages = MakePassages();
        if (Place == 0)
        {
            // The page stays the first, so only the passage shown changes.
            OnPropertyChanged(nameof(Page));
            OnPropertyChanged(nameof(PageNumber));
            OnPropertyChanged(nameof(PagePosition));
            SavePlace();
        }
        else
        {
            Place = 0;
        }

        NextPageCommand.NotifyCanExecuteChanged();
        PreviousPageCommand.NotifyCanExecuteChanged();
    }

    /// <summary>
    /// A new page: remember it, so the reader opens there next time.
    /// </summary>
    /// <param name="value">The new page's place in the section.</param>
    partial void OnPlaceChanged(int value)
    {
        SavePlace();
        NextPageCommand.NotifyCanExecuteChanged();
        PreviousPageCommand.NotifyCanExecuteChanged();
    }

    /// <summary>
    /// Save the section and the page being read.
    /// </summary>
    private void SavePlace()
    {
        AppSettings settings = WithPlace(_settings.Load());
        Dictionary<string, int> pages = settings.ReadingPassages is null ? [] : new(settings.ReadingPassages);
        pages[_packId] = Place;
        _settings.Save(settings with { ReadingPassages = pages });
    }

    /// <summary>
    /// Find where this work was being read.
    /// </summary>
    /// <param name="settings">The saved settings.</param>
    /// <returns>The section read last, or null before any reading.</returns>
    /// <remarks>
    /// The Catechism keeps the setting it has had since the first trial, so nobody loses their place; every other
    /// work has its place in <see cref="AppSettings.ReadingPlaces"/>, under its pack id.
    /// </remarks>
    private string? PlaceIn(AppSettings settings)
    {
        return _packId == CatechismSource.PackId
            ? settings.CatechismSection
            : settings.ReadingPlaces?.GetValueOrDefault(_packId);
    }

    /// <summary>
    /// Copy the settings with this work's place changed to the section being read; nothing else changes.
    /// </summary>
    /// <param name="settings">The settings as they are in the file now.</param>
    /// <returns>The settings with the new place.</returns>
    private AppSettings WithPlace(AppSettings settings)
    {
        if (_packId == CatechismSource.PackId)
        {
            return settings with { CatechismSection = Section };
        }

        Dictionary<string, string> places = settings.ReadingPlaces is null ? [] : new(settings.ReadingPlaces);
        places[_packId] = Section;
        return settings with { ReadingPlaces = places };
    }

    /// <summary>
    /// Make the view models for the current section's passages.
    /// </summary>
    /// <returns>The passages; empty if the work has none.</returns>
    private List<PassageViewModel> MakePassages()
    {
        return _sections.Count == 0
            ? []
            : [.. _sections[Index].Select(passage => new PassageViewModel(_packId, _title, passage, _bookmarks))];
    }

    /// <summary>Go to the previous section.</summary>
    [RelayCommand(CanExecute = nameof(CanGoPrevious))]
    private void Previous()
    {
        // Also guarded here: a command can be run without asking CanExecute first.
        if (CanGoPrevious())
        {
            Index--;
        }
    }

    /// <summary>Go to the next section.</summary>
    [RelayCommand(CanExecute = nameof(CanGoNext))]
    private void Next()
    {
        // Also guarded here: a command can be run without asking CanExecute first.
        if (CanGoNext())
        {
            Index++;
        }
    }

    /// <summary>Whether there is a section before this one.</summary>
    /// <returns>True when this is not the first section.</returns>
    private bool CanGoPrevious()
    {
        return Index > 0;
    }

    /// <summary>Whether there is a section after this one.</summary>
    /// <returns>True when this is not the last section.</returns>
    private bool CanGoNext()
    {
        return Index < _sections.Count - 1;
    }

    /// <summary>
    /// Find a section's index.
    /// </summary>
    /// <param name="section">The section's name; null finds nothing.</param>
    /// <returns>Its index, or -1 if there is no such section.</returns>
    private int IndexOf(string? section)
    {
        for (int i = 0; i < _sections.Count; i++)
        {
            if (_sections[i].Key == section)
            {
                return i;
            }
        }

        return -1;
    }
}
