// SEARCH SCREEN: searches every installed pack while the user types, in Afrikaans and English. Before anything is
// typed it shows questions people often ask; tapping one searches for it and opens the Catechism's own answer.
// Search only finds and shows passages; it never writes an answer of its own.

using System.Collections.ObjectModel;
using Berea.App.Feed;
using Berea.App.Resources;
using Berea.App.Services;
using Berea.Core.Search;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Berea.App.ViewModels;

/// <summary>
/// The search screen.
/// </summary>
/// <param name="search">Searches the installed packs.</param>
/// <param name="bookmarks">The marked passages, for the results' bookmark buttons.</param>
/// <param name="questions">The questions people often ask.</param>
public sealed partial class SearchViewModel(SearchService search, Bookmarks bookmarks, QuestionsFile questions)
    : ViewModelBase
{
    /// <summary>
    /// How long to wait after the last key press before searching, in milliseconds, so the app does not search
    /// for every letter while someone is still typing.
    /// </summary>
    private const int TypingPauseMilliseconds = 250;

    /// <summary>
    /// Gets or sets what the user typed in the search box.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    private string _query = string.Empty;

    /// <summary>
    /// Gets or sets the line shown above the results: a hint before searching, or "nothing found".
    /// </summary>
    [ObservableProperty]
    private string _status = Strings.Search_Hint;

    /// <summary>
    /// Counts the searches started. Only the newest search may show its results, so a slow older search can
    /// never overwrite a newer one. (A counter needs no disposing, unlike a cancellation source.)
    /// </summary>
    private int _searchNumber;

    /// <summary>
    /// The Catechism question to open when the next results arrive, after a question was tapped; null otherwise.
    /// </summary>
    private int? _openNumber;

    /// <summary>Gets the questions people often ask, shown while the search box is empty.</summary>
    public IReadOnlyList<CommonQuestionViewModel> Questions { get; } =
        [.. questions.Questions.Select(q => new CommonQuestionViewModel(Words.Get(q.Words), q))];

    /// <summary>Gets a value indicating whether nothing has been typed, so the questions show.</summary>
    public bool IsEmpty => string.IsNullOrWhiteSpace(Query);

    /// <summary>Gets the results of the last search, best first.</summary>
    public ObservableCollection<SearchResultViewModel> Results { get; } = [];

    /// <summary>
    /// Search for a question people often ask, and open the passage that answers it.
    /// </summary>
    /// <param name="question">The tapped question.</param>
    [RelayCommand]
    private void Ask(CommonQuestionViewModel question)
    {
        _openNumber = question.Source.Number;
        Query = question.Source.Search;
    }

    /// <summary>
    /// Run the search once the user pauses typing.
    /// </summary>
    /// <param name="value">The new search text.</param>
    partial void OnQueryChanged(string value)
    {
        _searchNumber++;

        // Fire and forget is safe: SearchAfterPauseAsync stops by itself when a newer search starts.
        _ = SearchAfterPauseAsync(value, _searchNumber);
    }

    /// <summary>
    /// Wait for the typing pause, then search and show the results.
    /// </summary>
    /// <param name="text">The search text.</param>
    /// <param name="myNumber">This search's number; if a newer search has started, this one gives way.</param>
    /// <returns>A task that finishes when the results are shown or the search gave way.</returns>
    private async Task SearchAfterPauseAsync(string text, int myNumber)
    {
        await Task.Delay(TypingPauseMilliseconds).ConfigureAwait(true);
        if (myNumber != _searchNumber)
        {
            return;
        }

        // The search runs off the screen's thread so typing never stutters; the results come back to it.
        IReadOnlyList<SearchHit> hits = await Task.Run(() => search.Search(text)).ConfigureAwait(true);
        if (myNumber == _searchNumber)
        {
            ShowResults(text, hits);
        }
    }

    /// <summary>
    /// Replace the results on screen and set the status line.
    /// </summary>
    /// <param name="text">The text that was searched for.</param>
    /// <param name="hits">What the search found.</param>
    private void ShowResults(string text, IReadOnlyList<SearchHit> hits)
    {
        Results.Clear();
        foreach (SearchHit hit in hits)
        {
            Results.Add(new SearchResultViewModel(hit, bookmarks));
        }

        // After a tapped question: its answer goes first, already open.
        SearchResultViewModel? answer = Results.FirstOrDefault(
            r => r.PackId == CatechismSource.PackId && r.Number == _openNumber);
        _openNumber = null;
        if (answer is not null)
        {
            Results.Move(Results.IndexOf(answer), 0);
            answer.IsExpanded = true;
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            Status = Strings.Search_Hint;
        }
        else
        {
            Status = hits.Count == 0 ? Strings.Search_NoResults : string.Empty;
        }
    }
}
