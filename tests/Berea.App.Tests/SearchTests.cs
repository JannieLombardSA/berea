// SEARCH TESTS: the questions people often ask, on the empty search screen, gathered from every work's pack. Each
// must lead to the passage of its own work that answers it, opened and first in the list, so no question points at
// the wrong answer; and the way back to the questions must work.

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
    /// The questions show while nothing is typed, every work brings its own, and each one opens its own answer at
    /// the top of the results; the button above the results leads back to the questions.
    /// </summary>
    /// <returns>A task that finishes when the test is done.</returns>
    [AvaloniaFact]
    public async Task EveryQuestionOpensItsAnswerAsync()
    {
        using ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        SearchViewModel search = services.GetRequiredService<SearchViewModel>();
        Assert.True(search.IsEmpty);
        Assert.NotEmpty(search.Questions);
        Assert.Equal(
            ["heidelberg", "geloofsbelydenisse", "dordt", "calvyn-institusie", "burgon-hersiening", "luther-stellings", "zwingli-artikels", "gelofte", "luther-dolmetsch", "luther-skool", "luther-sakrament"],
            search.Questions.Select(question => question.PackId).Distinct());

        foreach (CommonQuestionViewModel question in search.Questions)
        {
            Assert.False(string.IsNullOrWhiteSpace(question.Text));
            search.AskCommand.Execute(question);
            Assert.False(search.IsEmpty);
            await WaitForResultsAsync(search);

            SearchResultViewModel first = Assert.IsType<SearchResultViewModel>(search.Results.FirstOrDefault());
            Assert.Equal(question.PackId, first.PackId);
            Assert.Equal(question.Source.Number, first.Number);
            if (question.Source.Section.Length > 0)
            {
                Assert.Equal(question.Source.Section, first.Section);
            }

            Assert.True(first.IsExpanded);
            search.BackToQuestionsCommand.Execute(null);
            Assert.True(search.IsEmpty);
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
