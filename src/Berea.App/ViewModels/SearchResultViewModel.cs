// SEARCH RESULT: one passage found by a search. Shows the snippet with the matched words marked; opens to show
// the whole answer and its English source.

using System.Globalization;
using System.Text;
using Berea.App.Resources;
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
    /// The words-file pattern for a result's heading, e.g. "Vraag {0} · {1}", read once.
    /// </summary>
    private static readonly CompositeFormat TitleFormat = CompositeFormat.Parse(Strings.Search_ResultTitle);

    /// <summary>
    /// Gets or sets a value indicating whether the whole answer is shown.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ExpandLabel))]
    private bool _isExpanded;

    /// <summary>
    /// Create the result for one hit.
    /// </summary>
    /// <param name="hit">What the search found.</param>
    public SearchResultViewModel(SearchHit hit)
    {
        ArgumentNullException.ThrowIfNull(hit);
        Title = string.Format(CultureInfo.CurrentCulture, TitleFormat, hit.Passage.Number, hit.PackTitle);
        Question = hit.MarkedQuestion;
        Snippet = hit.Snippet;
        FoundInEnglish = hit.Language == SearchLanguage.English;
        Answer = hit.Passage.AnswerAf;
        AnswerEn = hit.Passage.AnswerEn;
    }

    /// <summary>Gets the result's heading, e.g. "Vraag 1 · Die Heidelbergse Kategismus (1563)".</summary>
    public string Title { get; }

    /// <summary>Gets the question in the language of the match, with the matched words marked.</summary>
    public string Question { get; }

    /// <summary>Gets the snippet around the match, with the matched words marked.</summary>
    public string Snippet { get; }

    /// <summary>Gets a value indicating whether the match was in the English source.</summary>
    public bool FoundInEnglish { get; }

    /// <summary>Gets the whole answer in Afrikaans.</summary>
    public string Answer { get; }

    /// <summary>Gets the whole answer in the English source.</summary>
    public string AnswerEn { get; }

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
