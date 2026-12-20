// FEED TESTS: the feed's order and natural end, paging, reduced motion and the way to search.

using Avalonia.Headless.XUnit;
using Berea.App.Services;
using Berea.App.ViewModels;
using Berea.Core.Platform;
using Microsoft.Extensions.DependencyInjection;

namespace Berea.App.Tests;

/// <summary>
/// Tests for the card feed and the shell.
/// </summary>
public sealed class FeedTests
{
    /// <summary>
    /// The trial feed has its four cards in order, and the last is the end card.
    /// </summary>
    [AvaloniaFact]
    public void FeedEndsWithTheEndCard()
    {
        using ServiceProvider services = AppServices.Build(null);
        FeedViewModel feed = services.GetRequiredService<FeedViewModel>();

        Assert.Equal(4, feed.Cards.Count);
        Assert.IsType<CatechismCardViewModel>(feed.Cards[0]);
        Assert.IsType<MapCardViewModel>(feed.Cards[1]);
        Assert.IsType<TimelineCardViewModel>(feed.Cards[2]);
        Assert.IsType<EndCardViewModel>(feed.Cards[^1]);
    }

    /// <summary>
    /// The first card starts on screen; paging moves one card at a time and stops at both ends.
    /// </summary>
    [AvaloniaFact]
    public void PagingStopsAtBothEnds()
    {
        using ServiceProvider services = AppServices.Build(null);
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
        Assert.Equal("4 van 4", feed.Position);
    }

    /// <summary>
    /// With animations off, every year on the timeline is shown at once.
    /// </summary>
    [AvaloniaFact]
    public void ReducedMotionShowsTheTimelineAtOnce()
    {
        using ServiceProvider services = AppServices.Build(
            s => s.AddSingleton<IReducedMotionSource, AlwaysReducedMotion>());
        FeedViewModel feed = services.GetRequiredService<FeedViewModel>();
        TimelineCardViewModel timeline = feed.Cards.OfType<TimelineCardViewModel>().Single();

        feed.SelectedIndex = feed.Cards.IndexOf(timeline);

        Assert.All(timeline.Entries, entry => Assert.True(entry.IsShown));
    }

    /// <summary>
    /// The end card's button opens the search screen.
    /// </summary>
    [AvaloniaFact]
    public void EndCardOpensSearch()
    {
        using ServiceProvider services = AppServices.Build(null);
        ShellViewModel shell = services.GetRequiredService<ShellViewModel>();
        EndCardViewModel end = shell.Feed.Cards.OfType<EndCardViewModel>().Single();

        end.OpenSearchCommand.Execute(null);

        Assert.True(shell.IsSearchShown);
    }

    /// <summary>
    /// A stand-in for a system with animations switched off.
    /// </summary>
    private sealed class AlwaysReducedMotion : IReducedMotionSource
    {
        /// <summary>
        /// Report the system setting.
        /// </summary>
        /// <returns>Always true.</returns>
        public bool IsReducedMotionRequested()
        {
            return true;
        }
    }
}
