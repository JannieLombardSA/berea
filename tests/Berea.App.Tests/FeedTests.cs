// FEED TESTS: each day's cards, their order and natural end, paging, reduced motion, and the ways from the feed
// into the Biblioteek and search.

using Avalonia.Headless.XUnit;
using Berea.App.Feed;
using Berea.App.Services;
using Berea.App.ViewModels;
using Berea.Core.Platform;
using Berea.Core.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace Berea.App.Tests;

/// <summary>
/// Tests for <see cref="FeedViewModel"/> and <see cref="DailyFeedPlanner"/>.
/// </summary>
public sealed class FeedTests
{
    /// <summary>
    /// A day's feed holds the day's Sondag, a day from the faith history, a person, a passage from another work on
    /// the shelf, facts, a timeline and the map, and ends with the end card: about a dozen cards, not four. The order
    /// is shuffled, but the Sondag's questions stay together and in their order.
    /// </summary>
    [AvaloniaFact]
    public void DayHasItsSondagAndTheOtherKinds()
    {
        using ServiceProvider services = Build(FixedTime.MapDay);
        FeedViewModel feed = services.GetRequiredService<FeedViewModel>();
        List<int> at = [.. feed.Cards.Select((card, index) => (card, index))
            .Where(pair => pair.card is CatechismCardViewModel).Select(pair => pair.index)];

        Assert.InRange(at.Count, 2, 4);
        Assert.Equal(at.Count - 1, at[^1] - at[0]);
        List<string> labels = [.. feed.Cards.OfType<CatechismCardViewModel>().Select(card => card.Passage.Label)];
        Assert.Equal(labels.OrderBy(Number), labels);
        Assert.Single(feed.Cards.OfType<HistoryDayCardViewModel>());
        Assert.Single(feed.Cards.OfType<PersonCardViewModel>());
        Assert.Single(feed.Cards.OfType<LibraryCardViewModel>());
        Assert.Equal(3, feed.Cards.OfType<FactCardViewModel>().Count());
        Assert.Single(feed.Cards.OfType<TimelineCardViewModel>());
        Assert.Single(feed.Cards.OfType<MapCardViewModel>());
        Assert.IsType<EndCardViewModel>(feed.Cards[^1]);
        Assert.InRange(feed.Cards.Count, 11, 14);
    }

    /// <summary>
    /// The day's cards come in another order from one dealing to the next, but stay the day's: the same Sondag.
    /// </summary>
    [AvaloniaFact]
    public void TheDaysCardsComeInAnotherOrder()
    {
        using ServiceProvider services = Build(FixedTime.MapDay);
        FeedViewModel feed = services.GetRequiredService<FeedViewModel>();
        string section = feed.Section;
        HashSet<string> orders = [];
        for (int dealing = 0; dealing < 6; dealing++)
        {
            feed.Deal();
            Assert.Equal(section, feed.Section);
            orders.Add(string.Join(",", feed.Cards.Select(card => card.GetType().Name)));
        }

        Assert.True(orders.Count > 1, "Six dealings all came in the same order.");
    }

    /// <summary>
    /// The number in a question's label, e.g. 8 in "Vraag 8".
    /// </summary>
    /// <param name="label">The label.</param>
    /// <returns>The number.</returns>
    private static int Number(string label)
    {
        return int.Parse(new string([.. label.Where(char.IsDigit)]), System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Opening the app again deals the cards afresh: other facts than the first time, from the first card. On Android
    /// the app stayed in memory after its screen was closed, and the same cards came back on reopening (Jan's report,
    /// 26 December 2026).
    /// </summary>
    [AvaloniaFact]
    public void ReopeningDealsTheCardsAfresh()
    {
        using ServiceProvider services = Build(FixedTime.MapDay);
        ShellViewModel shell = services.GetRequiredService<ShellViewModel>();
        FeedViewModel feed = shell.Feed;
        List<string> first = [.. feed.Cards.OfType<FactCardViewModel>().Select(card => card.Fact.Text)];
        feed.NextCommand.Execute(null);
        shell.ShowLibraryCommand.Execute(null);

        shell.Reopen();

        List<string> again = [.. feed.Cards.OfType<FactCardViewModel>().Select(card => card.Fact.Text)];
        Assert.Equal(0, feed.SelectedIndex);
        Assert.True(shell.IsFeedShown);
        Assert.Equal(first.Count, again.Count);
        // The facts are dealt afresh. (Not all new: when every fact has been shown, a new round may bring one back.)
        Assert.NotEqual(first, again);
        Assert.IsType<EndCardViewModel>(feed.Cards[^1]);
    }

    /// <summary>
    /// The next day brings the next Sondag and another person; the same day always brings the same.
    /// </summary>
    [AvaloniaFact]
    public void EachDayBringsTheNextSondag()
    {
        using ServiceProvider services = Build(FixedTime.MapDay);
        DailyFeedPlanner planner = services.GetRequiredService<DailyFeedPlanner>();

        DailyPlan today = planner.Plan(FixedTime.MapDay);
        DailyPlan tomorrow = planner.Plan(FixedTime.MapDay.AddDays(1));

        Assert.NotEqual(today.Section, tomorrow.Section);
        Assert.NotEqual(today.Person.Id, tomorrow.Person.Id);
        Assert.Equal(today.Section, planner.Plan(FixedTime.MapDay).Section);
    }

    /// <summary>
    /// Paging stops at the first card but never at the last: the next days' cards keep being added, the Catechism
    /// moves on Sondag by Sondag, and every fact and person is shown once before any of them is shown again.
    /// </summary>
    [AvaloniaFact]
    public void FeedKeepsGoingWithoutRepeats()
    {
        using ServiceProvider services = Build(FixedTime.MapDay);

        // A fresh round of the shuffle, so the count below starts at the beginning of one.
        SettingsStore store = services.GetRequiredService<SettingsStore>();
        store.Save(store.Load() with { CardsSeen = null });
        FeedViewModel feed = services.GetRequiredService<FeedViewModel>();

        Assert.True(feed.Cards[0].IsActive);
        Assert.False(feed.PreviousCommand.CanExecute(null));

        // Well past today's cards: two hundred pages on, there is still a next card.
        for (int i = 0; i < 200; i++)
        {
            Assert.True(feed.NextCommand.CanExecute(null));
            feed.NextCommand.Execute(null);
        }

        Assert.Equal(200, feed.SelectedIndex);
        Assert.True(feed.Cards.Count > 200);
        Assert.False(feed.Cards[0].IsActive);
        Assert.Equal("Kaart 201", feed.Position);

        // The Catechism moves on: several different Sondae appear, and no question is shown twice.
        List<string> questions = feed.Cards.OfType<CatechismCardViewModel>().Select(card => card.Passage.Label).ToList();
        Assert.Equal(questions.Count, questions.Distinct().Count());
        Assert.True(feed.Cards.OfType<CatechismCardViewModel>().Select(card => card.Passage.Section).Distinct().Count() > 5);

        // Every fact and every person is shown once before any of them comes round again.
        FeedContent content = services.GetRequiredService<FeedContent>();
        List<string> facts = feed.Cards.OfType<FactCardViewModel>().Select(card => card.Fact.Text).ToList();
        // A day's cards come in a shuffled order, so where one round ends and the next begins, a day's first fact
        // can be from the new round: every fact is shown within the first round's length plus one day's facts.
        Assert.True(facts.Count >= content.Facts.Count + 3);
        Assert.Equal(content.Facts.Count, facts.Take(content.Facts.Count + 3).Distinct().Count());
        int everyone = services.GetRequiredService<DailyFeedPlanner>().People.Count;
        List<string> people = feed.Cards.OfType<PersonCardViewModel>().Select(card => card.Person.Name).ToList();
        Assert.Equal(Math.Min(everyone, people.Count), people.Take(everyone).Distinct().Count());
    }

    /// <summary>
    /// With animations off, the timeline shows every year at once.
    /// </summary>
    [AvaloniaFact]
    public void ReducedMotionShowsTheTimelineAtOnce()
    {
        using ServiceProvider services = AppServices.Build(s =>
        {
            s.AddSingleton<TimeProvider>(new FixedTime(FixedTime.MapDay));
            s.AddSingleton<IReducedMotionSource, AlwaysReducedMotion>();
        });
        FeedViewModel feed = services.GetRequiredService<FeedViewModel>();
        TimelineCardViewModel timeline = feed.Cards.OfType<TimelineCardViewModel>().Single();

        feed.SelectedIndex = feed.Cards.IndexOf(timeline);

        Assert.All(timeline.Entries, entry => Assert.True(entry.IsShown));
    }

    /// <summary>
    /// The end card's first button opens the day's Sondag in the reader.
    /// </summary>
    [AvaloniaFact]
    public void EndCardOpensTheDaysSondagInTheReader()
    {
        using ServiceProvider services = Build(FixedTime.MapDay);
        ShellViewModel shell = services.GetRequiredService<ShellViewModel>();

        shell.Feed.Cards.OfType<EndCardViewModel>().Single().OpenReaderCommand.Execute(null);

        Assert.True(shell.IsLibraryShown);
        Assert.Same(shell.Library.Reader, shell.Library.Page);
        Assert.Equal(shell.Feed.Section, shell.Library.Reader.Section);
    }

    /// <summary>
    /// The end card's other buttons open the Persone gallery and search.
    /// </summary>
    [AvaloniaFact]
    public void EndCardOpensPeopleAndSearch()
    {
        using ServiceProvider services = Build(FixedTime.MapDay);
        ShellViewModel shell = services.GetRequiredService<ShellViewModel>();
        EndCardViewModel end = shell.Feed.Cards.OfType<EndCardViewModel>().Single();

        end.OpenPeopleCommand.Execute(null);
        Assert.Same(shell.Library.People, shell.Library.Page);

        end.OpenSearchCommand.Execute(null);
        Assert.True(shell.IsSearchShown);
    }

    /// <summary>
    /// "Lees meer" on the person card opens that person's profile, and back leads to the gallery.
    /// </summary>
    [AvaloniaFact]
    public void PersonCardOpensTheProfile()
    {
        using ServiceProvider services = Build(FixedTime.MapDay);
        ShellViewModel shell = services.GetRequiredService<ShellViewModel>();
        PersonCardViewModel card = shell.Feed.Cards.OfType<PersonCardViewModel>().Single();

        card.OpenProfileCommand.Execute(null);

        PersonViewModel profile = Assert.IsType<PersonViewModel>(shell.Library.Page);
        Assert.Equal(card.Person.Id, profile.Person.Id);
        shell.Library.BackCommand.Execute(null);
        Assert.Same(shell.Library.People, shell.Library.Page);
    }

    /// <summary>
    /// Build the app's services for one fixed day.
    /// </summary>
    /// <param name="day">The day it is.</param>
    /// <returns>The services.</returns>
    internal static ServiceProvider Build(DateOnly day)
    {
        return AppServices.Build(s => s.AddSingleton<TimeProvider>(new FixedTime(day)));
    }

    /// <summary>
    /// The day's passage from the library comes from every other work on the shelf in turn, Burgon included, and never
    /// from the Catechism, which has its own cards.
    /// </summary>
    [AvaloniaFact]
    public void LibraryCardTakesEveryWorkInTurn()
    {
        using ServiceProvider services = Build(FixedTime.MapDay);
        DailyFeedPlanner planner = services.GetRequiredService<DailyFeedPlanner>();
        int others = services.GetRequiredService<WorksFile>().All.Count(work => work.PackId != CatechismSource.PackId);

        List<string> works = Enumerable.Range(0, others)
            .Select(day => planner.Plan(new DateOnly(2027, 3, 1).AddDays(day)).FromLibrary!.PackId)
            .ToList();

        Assert.Equal(others, works.Distinct().Count());
        Assert.Contains("burgon-hersiening", works);
        Assert.DoesNotContain(CatechismSource.PackId, works);
    }

    /// <summary>
    /// A system setting that always asks for reduced motion.
    /// </summary>
    private sealed class AlwaysReducedMotion : IReducedMotionSource
    {
        /// <inheritdoc />
        public bool IsReducedMotionRequested()
        {
            return true;
        }
    }

    /// <summary>
    /// The history card shows the entry on today's date with "Op hierdie dag"; on other dates the next entry in the
    /// calendar, going round to January after December.
    /// </summary>
    [AvaloniaFact]
    public void HistoryCardFindsTodayOrTheNextDay()
    {
        using ServiceProvider services = Build(FixedTime.MapDay);
        DailyFeedPlanner planner = services.GetRequiredService<DailyFeedPlanner>();

        DailyPlan onTheDay = planner.Plan(new DateOnly(2027, 5, 27));
        Assert.True(onTheDay.IsToday);
        Assert.Equal(1853, onTheDay.HistoryDay!.Year);

        DailyPlan between = planner.Plan(new DateOnly(2027, 5, 29));
        Assert.False(between.IsToday);
        Assert.Equal((5, 31), (between.HistoryDay!.Month, between.HistoryDay.Day));

        DailyPlan yearEnd = planner.Plan(new DateOnly(2027, 12, 31));
        Assert.Equal((1, 9), (yearEnd.HistoryDay!.Month, yearEnd.HistoryDay.Day));
    }

    /// <summary>
    /// Every history entry has a title, text and source, and a date that exists.
    /// </summary>
    [AvaloniaFact]
    public void EveryHistoryDayIsComplete()
    {
        using ServiceProvider services = Build(FixedTime.MapDay);
        FeedContent content = services.GetRequiredService<FeedContent>();
        Assert.NotEmpty(content.Days);
        Assert.All(content.Days, day =>
        {
            Assert.False(string.IsNullOrWhiteSpace(day.Title));
            Assert.False(string.IsNullOrWhiteSpace(day.Text));
            Assert.False(string.IsNullOrWhiteSpace(day.Source));
            _ = day.Date;
        });
    }
}
