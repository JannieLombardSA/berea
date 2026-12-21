// BOOKMARK TESTS: a passage marked on a feed card shows as marked in the reader at once, appears on the bookmarks
// page, and goes away again when unmarked.

using Avalonia.Headless.XUnit;
using Berea.App.Services;
using Berea.App.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace Berea.App.Tests;

/// <summary>
/// Tests for <see cref="Bookmarks"/> and the views that use it.
/// </summary>
public sealed class BookmarkTests
{
    /// <summary>
    /// Marking on the feed reaches the reader and the bookmarks page; unmarking clears both.
    /// </summary>
    [AvaloniaFact]
    public void MarkFromTheFeedShowsEverywhere()
    {
        using ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        ShellViewModel shell = services.GetRequiredService<ShellViewModel>();
        PassageViewModel onCard = shell.Feed.Cards.OfType<CatechismCardViewModel>().First().Passage;
        Assert.False(onCard.IsMarked);

        shell.Library.OpenReaderAt(onCard.Section);
        PassageViewModel inReader = shell.Library.Reader.Passages.Single(p => p.Label == onCard.Label);
        bool readerHeard = false;
        inReader.PropertyChanged += (_, e) => readerHeard |= e.PropertyName == nameof(PassageViewModel.IsMarked);

        onCard.ToggleMarkCommand.Execute(null);
        try
        {
            Assert.True(onCard.IsMarked);
            Assert.True(inReader.IsMarked);
            Assert.True(readerHeard);
            shell.Library.OpenBookmarksCommand.Execute(null);
            Assert.Equal(onCard.Question, Assert.Single(shell.Library.Bookmarks.Passages).Question);
        }
        finally
        {
            onCard.ToggleMarkCommand.Execute(null);
        }

        Assert.False(inReader.IsMarked);
        shell.Library.Bookmarks.Refresh();
        Assert.True(shell.Library.Bookmarks.IsEmpty);
    }
}
