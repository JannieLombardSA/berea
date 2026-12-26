// READER, PAGES AND CONTENTS: the reader turns pages like an e-reader (Kindle), and a page is one passage: one
// question and answer, one article, one section of a book. A long passage scrolls on its page; the arrows turn to the
// next or previous passage, and at the end of a section go on to the next one. The label under the text says which
// page of the whole book is open ("Bladsy 37 van 412"); the count is the number of passages, so it is the same on
// every screen and at every text size. A contents pane ("Inhoud") lists the work's sections and, under the open one,
// its passages, so any section or passage is one tap away, and a slider goes to any page.
//
// On opening a book that was read before, the reader asks whether to go on where the reader stopped or to start at
// the beginning (Jan, 26 December 2026).

using System.Globalization;
using System.Text;
using Berea.App.Resources;
using Berea.Core.Packs;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Berea.App.ViewModels;

/// <summary>
/// The reader's pages, its question on opening, and its contents pane.
/// </summary>
public sealed partial class ReaderViewModel
{
    /// <summary>"Bladsy {0} van {1}", prepared once.</summary>
    private static readonly CompositeFormat PageFormat = CompositeFormat.Parse(Strings.Reader_Page);

    /// <summary>"Gaan na bladsy {0}", prepared once.</summary>
    private static readonly CompositeFormat JumpFormat = CompositeFormat.Parse(Strings.Reader_GoToPage);

    /// <summary>"Jy het laas by {0} gelees …", prepared once.</summary>
    private static readonly CompositeFormat ResumeFormat = CompositeFormat.Parse(Strings.Reader_ResumeText);

    /// <summary>The contents, made the first time the pane opens.</summary>
    private List<ContentsSectionViewModel>? _contents;

    /// <summary>Where each section starts among all the book's pages, made once.</summary>
    private IReadOnlyList<int>? _sectionStarts;

    /// <summary>Gets or sets the open page's place in the open section: which passage is shown, from 0.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Page), nameof(PageNumber), nameof(PagePosition))]
    private int _place;

    /// <summary>Gets or sets a value indicating whether the contents pane is open.</summary>
    [ObservableProperty]
    private bool _isContentsOpen;

    /// <summary>Gets or sets a value indicating whether the reader is asking whether to go on where it stopped.</summary>
    [ObservableProperty]
    private bool _isResumeOfferOpen;

    /// <summary>Gets or sets the page chosen on the contents pane's slider, before going there.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(JumpLabel))]
    private double _jumpPage = 1;

    /// <summary>Gets the passage on the open page; null for a work with no passages.</summary>
    public PassageViewModel? Page => Passages.Count == 0 ? null : Passages[Math.Clamp(Place, 0, Passages.Count - 1)];

    /// <summary>Gets the open page of the whole book, counted from 1.</summary>
    public int PageNumber =>
        _sections.Count == 0 ? 0 : SectionStarts[Index] + Math.Clamp(Place, 0, Passages.Count - 1) + 1;

    /// <summary>Gets how many pages the whole book has: one per passage.</summary>
    public int PageCount => _sections.Sum(section => section.Count());

    /// <summary>Gets the page label under the text, e.g. "Bladsy 3 van 41".</summary>
    public string PagePosition => string.Format(CultureInfo.CurrentCulture, PageFormat, PageNumber, PageCount);

    /// <summary>Gets the slider's label, e.g. "Gaan na bladsy 37".</summary>
    public string JumpLabel => string.Format(CultureInfo.CurrentCulture, JumpFormat, (int)Math.Round(JumpPage));

    /// <summary>
    /// Gets where the reader stopped, for the question on opening, e.g. "Jy het laas by Sondag 3, Vraag 8 gelees".
    /// </summary>
    public string ResumeText => string.Format(
        CultureInfo.CurrentCulture,
        ResumeFormat,
        Page is null ? Section : Section + ", " + Page.Label);

    /// <summary>Gets the contents: every section, with the open one's passages under it.</summary>
    public IReadOnlyList<ContentsSectionViewModel> Contents => _contents ??= MakeContents();

    /// <summary>Gets where each section starts among all the book's pages (0 for the first).</summary>
    private IReadOnlyList<int> SectionStarts => _sectionStarts ??= MakeSectionStarts();

    /// <summary>
    /// On opening the book: if it was read before (not at its first page), ask whether to go on there.
    /// </summary>
    public void OfferResume()
    {
        IsResumeOfferOpen = PageNumber > 1;
        if (IsResumeOfferOpen)
        {
            OnPropertyChanged(nameof(ResumeText));
        }
    }

    /// <summary>
    /// Go to a section from the contents pane, at its first page.
    /// </summary>
    /// <param name="section">The section's index.</param>
    public void GoToSection(int section)
    {
        IsContentsOpen = false;
        if (section >= 0 && section < _sections.Count)
        {
            Index = section;
            Place = 0;
        }
    }

    /// <summary>
    /// Go to a passage from the contents pane: its section opens at that passage's page.
    /// </summary>
    /// <param name="section">The section's index.</param>
    /// <param name="passage">The passage's place in its section.</param>
    public void GoToPassage(int section, int passage)
    {
        GoToSection(section);
        Place = Math.Clamp(passage, 0, Math.Max(0, Passages.Count - 1));
    }

    /// <summary>
    /// Go to a page of the whole book, counted from 1.
    /// </summary>
    /// <param name="page">The page; out of range goes to the first or last.</param>
    public void GoToPage(int page)
    {
        if (_sections.Count == 0)
        {
            return;
        }

        int wanted = Math.Clamp(page, 1, PageCount) - 1;
        int section = _sections.Count - 1;
        while (section > 0 && SectionStarts[section] > wanted)
        {
            section--;
        }

        GoToPassage(section, wanted - SectionStarts[section]);
    }

    /// <summary>Turn to the next page; at a section's last page, the next section's first.</summary>
    [RelayCommand(CanExecute = nameof(CanTurnOn))]
    private void NextPage()
    {
        if (Place < Passages.Count - 1)
        {
            Place++;
        }
        else if (Index < _sections.Count - 1)
        {
            Index++;
            Place = 0;
        }
    }

    /// <summary>Turn to the previous page; at a section's first page, the previous section's last.</summary>
    [RelayCommand(CanExecute = nameof(CanTurnBack))]
    private void PreviousPage()
    {
        if (Place > 0)
        {
            Place--;
        }
        else if (Index > 0)
        {
            Index--;
            Place = Math.Max(0, Passages.Count - 1);
        }
    }

    /// <summary>Whether there is a page after this one.</summary>
    /// <returns>True unless this is the book's last page.</returns>
    private bool CanTurnOn()
    {
        return Place < Passages.Count - 1 || Index < _sections.Count - 1;
    }

    /// <summary>Whether there is a page before this one.</summary>
    /// <returns>True unless this is the book's first page.</returns>
    private bool CanTurnBack()
    {
        return Place > 0 || Index > 0;
    }

    /// <summary>Go on reading where the reader stopped.</summary>
    [RelayCommand]
    private void ContinueReading()
    {
        IsResumeOfferOpen = false;
    }

    /// <summary>Start the book at its first page.</summary>
    [RelayCommand]
    private void StartAtBeginning()
    {
        IsResumeOfferOpen = false;
        GoToSection(0);
    }

    /// <summary>Open or close the contents pane; on opening, the slider stands at the open page.</summary>
    [RelayCommand]
    private void ToggleContents()
    {
        if (!IsContentsOpen)
        {
            JumpPage = Math.Max(1, PageNumber);
            foreach (ContentsSectionViewModel entry in Contents)
            {
                entry.IsCurrent = entry.Index == Index;
            }
        }

        IsContentsOpen = !IsContentsOpen;
    }

    /// <summary>Go to the page chosen on the slider.</summary>
    [RelayCommand]
    private void GoToChosenPage()
    {
        IsContentsOpen = false;
        GoToPage((int)Math.Round(JumpPage));
    }

    /// <summary>
    /// Work out where each section starts among all the book's pages.
    /// </summary>
    /// <returns>The first page of each section, counted from 0.</returns>
    private List<int> MakeSectionStarts()
    {
        List<int> starts = [];
        int page = 0;
        foreach (IGrouping<string, Passage> section in _sections)
        {
            starts.Add(page);
            page += section.Count();
        }

        return starts;
    }

    /// <summary>
    /// Make the contents: one entry per section, each with its passages.
    /// </summary>
    /// <returns>The contents.</returns>
    private List<ContentsSectionViewModel> MakeContents()
    {
        List<ContentsSectionViewModel> contents = [];
        for (int section = 0; section < _sections.Count; section++)
        {
            int at = section;
            List<ContentsPassageViewModel> passages = [.. _sections[section].Select((passage, place) =>
                new ContentsPassageViewModel(PassageViewModel.LabelOf(passage), () => GoToPassage(at, place)))];
            contents.Add(new ContentsSectionViewModel(_sections[section].Key, section, passages, () => GoToSection(at))
            {
                IsCurrent = section == Index,
            });
        }

        return contents;
    }
}

/// <summary>
/// One section in the reader's contents pane.
/// </summary>
public sealed partial class ContentsSectionViewModel : ViewModelBase
{
    /// <summary>What happens when the section is chosen.</summary>
    private readonly Action _open;

    /// <summary>Gets or sets a value indicating whether this is the open section; its passages are listed under it.</summary>
    [ObservableProperty]
    private bool _isCurrent;

    /// <summary>
    /// Create the entry.
    /// </summary>
    /// <param name="title">The section's name.</param>
    /// <param name="index">The section's index.</param>
    /// <param name="passages">Its passages.</param>
    /// <param name="open">Goes to the section.</param>
    public ContentsSectionViewModel(string title, int index, IReadOnlyList<ContentsPassageViewModel> passages, Action open)
    {
        Title = title;
        Index = index;
        Passages = passages;
        _open = open;
    }

    /// <summary>Gets the section's name.</summary>
    public string Title { get; }

    /// <summary>Gets the section's index.</summary>
    public int Index { get; }

    /// <summary>Gets the section's passages.</summary>
    public IReadOnlyList<ContentsPassageViewModel> Passages { get; }

    /// <summary>Go to this section.</summary>
    [RelayCommand]
    private void Open()
    {
        _open();
    }
}

/// <summary>
/// One passage in the reader's contents pane, e.g. "Vraag 3" or "Bladsy 12".
/// </summary>
public sealed partial class ContentsPassageViewModel : ViewModelBase
{
    /// <summary>What happens when the passage is chosen.</summary>
    private readonly Action _open;

    /// <summary>
    /// Create the entry.
    /// </summary>
    /// <param name="label">The passage's label.</param>
    /// <param name="open">Goes to the passage.</param>
    public ContentsPassageViewModel(string label, Action open)
    {
        Label = label;
        _open = open;
    }

    /// <summary>Gets the passage's label.</summary>
    public string Label { get; }

    /// <summary>Go to this passage.</summary>
    [RelayCommand]
    private void Open()
    {
        _open();
    }
}
