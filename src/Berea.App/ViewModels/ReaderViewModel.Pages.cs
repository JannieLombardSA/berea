// READER, PAGES AND CONTENTS: the reader turns pages like an e-reader (Kindle): the arrows turn one screenful at a
// time, and at the end of a section go on to the next one; the label under the text says which page of the whole
// book is open ("Bladsy 37 van 412"). A contents pane ("Inhoud") lists the work's sections and, under the open one,
// its passages, so any section or passage is one tap away, and a slider goes to any page.
//
// What a page is depends on the screen and the text size, so the view measures it (ReaderView.axaml.cs) and tells
// this view model the page number and count. The book's total is exact for the open section and estimated for the
// others from their length in letters, the way e-readers estimate pages; it settles as the reader moves on.

using System.Globalization;
using System.Text;
using Berea.App.Resources;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Berea.App.ViewModels;

/// <summary>
/// The reader's pages and its contents pane.
/// </summary>
public sealed partial class ReaderViewModel
{
    /// <summary>
    /// What a passage's heading, references and buttons count for, in letters: about two lines of text.
    /// </summary>
    private const int PassageOverhead = 80;

    /// <summary>"Bladsy {0} van {1}", prepared once.</summary>
    private static readonly CompositeFormat PageFormat = CompositeFormat.Parse(Strings.Reader_Page);

    /// <summary>"Gaan na bladsy {0}", prepared once.</summary>
    private static readonly CompositeFormat JumpFormat = CompositeFormat.Parse(Strings.Reader_GoToPage);

    /// <summary>The letters per section, made once.</summary>
    private IReadOnlyList<int>? _sectionLengths;

    /// <summary>The letters per passage, made once.</summary>
    private IReadOnlyList<IReadOnlyList<int>>? _passageLengths;

    /// <summary>The contents, made the first time the pane opens.</summary>
    private List<ContentsSectionViewModel>? _contents;

    /// <summary>Gets or sets the open page of the whole book, counted from 1; 0 until the view has measured it.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PagePosition))]
    private int _pageNumber;

    /// <summary>Gets or sets how many pages the whole book has, as the view measures and estimates them.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PagePosition))]
    private int _pageCount;

    /// <summary>Gets or sets a value indicating whether the contents pane is open.</summary>
    [ObservableProperty]
    private bool _isContentsOpen;

    /// <summary>Gets or sets the page chosen on the contents pane's slider, before going there.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(JumpLabel))]
    private double _jumpPage = 1;

    /// <summary>
    /// Raised when the reader must show a passage of the open section at the top of the screen (from the contents
    /// pane); the number is the passage's place in <see cref="Passages"/>.
    /// </summary>
    public event EventHandler<int>? PassageRequested;

    /// <summary>Raised when the reader must go to a page of the whole book (from the slider), counted from 1.</summary>
    public event EventHandler<int>? PageRequested;

    /// <summary>
    /// Gets the page label under the text, e.g. "Bladsy 3 van 41"; until the view has measured the pages, the
    /// section's place, e.g. "3 van 6".
    /// </summary>
    public string PagePosition => PageNumber > 0 && PageCount > 0
        ? string.Format(CultureInfo.CurrentCulture, PageFormat, PageNumber, PageCount)
        : Position;

    /// <summary>Gets the slider's label, e.g. "Gaan na bladsy 37".</summary>
    public string JumpLabel => string.Format(CultureInfo.CurrentCulture, JumpFormat, (int)Math.Round(JumpPage));

    /// <summary>
    /// Gets how long every section is, in letters (questions and Afrikaans answers), so the view can estimate the
    /// pages of the sections that are not open.
    /// </summary>
    public IReadOnlyList<int> SectionLengths => _sectionLengths ??= [.. PassageLengths.Select(section => section.Sum())];

    /// <summary>
    /// Gets how long every passage is, in letters, section by section: its question and its Afrikaans answer, and a
    /// little for its heading and buttons. The view counts pages in letters, as e-readers do, so the page numbers do
    /// not jump about while the list is still working out the height of passages not yet on screen.
    /// </summary>
    public IReadOnlyList<IReadOnlyList<int>> PassageLengths => _passageLengths ??=
        [.. _sections.Select(section => (IReadOnlyList<int>)[.. section.Select(passage =>
            passage.QuestionAf.Length + passage.AnswerAf.Length + PassageOverhead)])];

    /// <summary>Gets the contents: every section, with the open one's passages under it.</summary>
    public IReadOnlyList<ContentsSectionViewModel> Contents => _contents ??= MakeContents();

    /// <summary>
    /// Go to a section from the contents pane, at its beginning.
    /// </summary>
    /// <param name="section">The section's index.</param>
    public void GoToSection(int section)
    {
        IsContentsOpen = false;
        if (section >= 0 && section < _sections.Count)
        {
            Index = section;
        }
    }

    /// <summary>
    /// Go to a passage from the contents pane: its section opens, and the passage is shown at the top.
    /// </summary>
    /// <param name="section">The section's index.</param>
    /// <param name="passage">The passage's place in its section.</param>
    public void GoToPassage(int section, int passage)
    {
        GoToSection(section);
        PassageRequested?.Invoke(this, passage);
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
        PageRequested?.Invoke(this, (int)Math.Round(JumpPage));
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
