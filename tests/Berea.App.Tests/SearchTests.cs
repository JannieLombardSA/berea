// SEARCH TESTS: the questions people often ask, on the empty search screen. Each must lead to the Catechism
// question that answers it, opened and first in the list, so no question points at the wrong answer.

using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Berea.App.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace Berea.App.Tests;

/// <summary>
/// Tests for <see cref="SearchViewModel"/>.
/// </summary>
public sealed class SearchTests
{
    /// <summary>
    /// The questions show while nothing is typed, and each one opens its own answer at the top of the results.
    /// </summary>
    /// <returns>A task that finishes when the test is done.</returns>
    [AvaloniaFact]
    public async Task EveryQuestionOpensItsAnswerAsync()
    {
        using ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        SearchViewModel search = services.GetRequiredService<SearchViewModel>();
        Assert.True(search.IsEmpty);
        Assert.NotEmpty(search.Questions);

        foreach (CommonQuestionViewModel question in search.Questions)
        {
            Assert.False(question.Text.StartsWith("Faq_", StringComparison.Ordinal), question.Text);
            search.AskCommand.Execute(question);
            Assert.False(search.IsEmpty);
            await WaitForResultsAsync(search);

            SearchResultViewModel first = Assert.IsType<SearchResultViewModel>(search.Results.FirstOrDefault());
            Assert.Equal(question.Source.Number, first.Number);
            Assert.True(first.IsExpanded);
            search.Query = string.Empty;
            await WaitForResultsAsync(search);
        }
    }

    /// <summary>
    /// Wait for the search's typing pause and the search itself to finish.
    /// </summary>
    /// <param name="search">The search screen.</param>
    /// <returns>A task that finishes when the results are on screen.</returns>
    private static async Task WaitForResultsAsync(SearchViewModel search)
    {
        for (int i = 0; i < 100; i++)
        {
            await Task.Delay(20);
            Dispatcher.UIThread.RunJobs();
        }

        Assert.NotNull(search.Status);
    }
}
