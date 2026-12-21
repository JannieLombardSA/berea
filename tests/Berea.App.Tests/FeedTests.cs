// FEED TESTS: each day's cards, their order and natural end, paging, reduced motion, and the ways from the feed
// into the Biblioteek and search.

using Avalonia.Headless.XUnit;
using Berea.App.Feed;
using Berea.App.Services;
using Berea.App.ViewModels;
using Berea.Core.Platform;
using Microsoft.Extensions.DependencyInjection;

namespace Berea.App.Tests;

/// <summary>
/// Tests for <see cref="FeedViewModel"/> and <see cref="DailyFeedPlanner"/>.
/// </summary>
public sealed class FeedTests
{
    /// <summary>
    /// A day's feed starts with the day's Sondag, then a day from the faith history, a person, facts, a timeline and
    /// the map, and ends with the end card: about ten cards, not four.
    /// </summary>
    [AvaloniaFact]
    public void DayHasItsSondagThenTheOtherKinds()
    {
        using ServiceProvider services = Build(FixedTime.MapDay);
        FeedViewModel feed = services.GetRequiredService<FeedViewModel>();
        int questions = feed.Cards.OfType<CatechismCardViewModel>().Count();

        Assert.InRange(questions, 2, 4);
        Assert.All(feed.Cards.Take(questions), card => Assert.IsType<CatechismCardViewModel>(card));
        Assert.IsType<HistoryDayCardViewModel>(feed.Cards[questions]);
        Assert.IsType<PersonCardViewModel>(feed.Cards[questions + 1]);
        Assert.Equal(3, feed.Cards.OfType<FactCardViewModel>().Count());
        Assert.Single(feed.Cards.OfType<TimelineCardViewModel>());
        Assert.Single(feed.Cards.OfType<MapCardViewModel>());
        Assert.IsType<EndCardViewModel>(feed.Cards[^1]);
        Assert.InRange(feed.Cards.Count, 10, 13);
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
    /// Paging stops at the first and last card, and the position counts every card.
    /// </summary>
    [AvaloniaFact]
    public void PagingStopsAtBothEnds()
    {
        using ServiceProvider services = Build(FixedTime.MapDay);
        FeedViewModel feed = services.GetRequiredService<FeedViewModel>();

        Assert.True(feed.Cards[0].IsActive);
        Assert.False(feed.PreviousCommand.CanExecute(null));

        for (int i = 0; i < feed.Cards.Count - 1; i++)
        {
            feed.NextCommand.Execute(null);
        }

        Assert.Equal(feed.Cards.Count - 1, feed.SelectedIndex);
        Assert.False(feed.NextCommand.CanExecute(null));
        Assert.False(feed.Cards[0].IsActive);
        Assert.Equal($"{feed.Cards.Count} van {feed.Cards.Count}", feed.Position);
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

        DailyPlan between = planner.Plan(new DateOnly(2027, 5, 28));
        Assert.False(between.IsToday);
        Assert.Equal((7, 13), (between.HistoryDay!.Month, between.HistoryDay.Day));

        DailyPlan yearEnd = planner.Plan(new DateOnly(2027, 12, 31));
        Assert.Equal((1, 27), (yearEnd.HistoryDay!.Month, yearEnd.HistoryDay.Day));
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
