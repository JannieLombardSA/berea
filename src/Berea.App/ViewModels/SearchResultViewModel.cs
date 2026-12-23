// SEARCH RESULT: one passage found by a search. Closed, it shows the question and a snippet with the matched words
// marked; opened, the snippet makes way for the whole passage, exactly as a card shows it (PassageViewModel), with
// its references, note, English source and Deel.

using System.Globalization;
using System.Text;
using Berea.App.Resources;
using Berea.App.Services;
using Berea.Core.Search;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Berea.App.ViewModels;

/// <summary>
/// One search result.
/// </summary>
public sealed partial class SearchResultViewModel : ViewModelBase
{
    /// <summary>
    /// The words-file pattern for a result's heading, e.g. "{0} · {1}", read once.
    /// </summary>
    private static readonly CompositeFormat TitleFormat = CompositeFormat.Parse(Strings.Search_ResultTitle);

    /// <summary>
    /// Gets or sets a value indicating whether the whole answer is shown.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ExpandLabel), nameof(IsCollapsed))]
    private bool _isExpanded;

    /// <summary>
    /// Create the result for one hit.
    /// </summary>
    /// <param name="hit">What the search found.</param>
    /// <param name="bookmarks">The marked passages.</param>
    public SearchResultViewModel(SearchHit hit, Bookmarks bookmarks)
    {
        ArgumentNullException.ThrowIfNull(hit);
        Number = hit.Passage.Number;
        Section = hit.Passage.Section;
        PackId = hit.PackId;
        Title = string.Format(CultureInfo.CurrentCulture, TitleFormat, PassageViewModel.LabelOf(hit.Passage),
            hit.PackTitle);
        Question = hit.MarkedQuestion;
        Snippet = hit.Snippet;
        FoundInEnglish = hit.Language == SearchLanguage.English;
        Passage = new PassageViewModel(hit.PackId, hit.PackTitle, hit.Passage, bookmarks);
    }

    /// <summary>Gets the passage's number, e.g. 1 for the Catechism's first question.</summary>
    public int Number { get; }

    /// <summary>Gets the passage's section, e.g. "1. Die goddelike verkiesing".</summary>
    public string Section { get; }

    /// <summary>Gets the pack the passage comes from, e.g. <c>heidelberg</c>.</summary>
    public string PackId { get; }

    /// <summary>Gets the result's heading, e.g. "Vraag 1 · Die Heidelbergse Kategismus (1563)".</summary>
    public string Title { get; }

    /// <summary>Gets the question in the language of the match, with the matched words marked.</summary>
    public string Question { get; }

    /// <summary>Gets the snippet around the match, with the matched words marked.</summary>
    public string Snippet { get; }

    /// <summary>Gets a value indicating whether the match was in the English source.</summary>
    public bool FoundInEnglish { get; }

    /// <summary>Gets the whole passage, shown when the result is opened.</summary>
    public PassageViewModel Passage { get; }

    /// <summary>Gets a value indicating whether only the question and snippet are shown.</summary>
    public bool IsCollapsed => !IsExpanded;

    /// <summary>Gets the label of the open/close button.</summary>
    public string ExpandLabel => IsExpanded ? Strings.Search_ShowLess : Strings.Search_ShowAll;

    /// <summary>
    /// Show or hide the whole answer.
    /// </summary>
    [RelayCommand]
    private void ToggleExpanded()
    {
        IsExpanded = !IsExpanded;
    }
}
