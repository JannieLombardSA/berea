// LIBRARY TESTS: the reader moves Sondag by Sondag and remembers where the user was; every work has its own tile
// and reader, and each remembers its own place; bookmarks reach across works; the Persone profiles are complete;
// shared text carries the question, the references and Berea's name.

using Avalonia.Headless.XUnit;
using Berea.App.Feed;
using Berea.App.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace Berea.App.Tests;

/// <summary>
/// Tests for the Biblioteek: <see cref="ReaderViewModel"/>, <see cref="PeopleViewModel"/> and sharing.
/// </summary>
public sealed class LibraryTests
{
    /// <summary>
    /// The reader covers six Sondae and remembers the one open last, even after Berea is opened again.
    /// </summary>
    [AvaloniaFact]
    public void ReaderRemembersTheSondag()
    {
        using (ServiceProvider first = FeedTests.Build(FixedTime.MapDay))
        {
            ReaderViewModel reader = first.GetRequiredService<LibraryViewModel>().Reader;
            reader.OpenSection("Sondag 1");
            Assert.Equal("1 van 52", reader.Position);
            Assert.False(reader.PreviousCommand.CanExecute(null));

            reader.NextCommand.Execute(null);
            Assert.Equal("Sondag 2", reader.Section);
            Assert.Equal([3, 4, 5], reader.Passages.Select(p => int.Parse(p.Label[6..], System.Globalization.CultureInfo.InvariantCulture)));
        }

        using ServiceProvider second = FeedTests.Build(FixedTime.MapDay);
        Assert.Equal("Sondag 2", second.GetRequiredService<LibraryViewModel>().Reader.Section);
    }

    /// <summary>
    /// The library shows a tile for each work, the Heidelberg Catechism first and then the others in their order,
    /// and each tile's reader opens on that work's own first section with its own labels.
    /// </summary>
    [AvaloniaFact]
    public void EveryWorkHasItsOwnTileAndReader()
    {
        using ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        IReadOnlyList<WorkTileViewModel> works = services.GetRequiredService<LibraryViewModel>().Works;

        Assert.Equal(["heidelberg", "dordt", "calvyn-institusie"], works.Select(work => work.Reader.PackId));
        Assert.All(works, work => Assert.NotEmpty(work.Reader.Passages));

        // The tests share one settings file, so open each work at its start rather than where an earlier test left it.
        foreach (WorkTileViewModel work in works)
        {
            work.Reader.OpenSection(work.Reader.Sections[0]);
        }

        Assert.Equal("Artikel 1", works[1].Reader.Passages[0].Label);
        Assert.Equal("Oorsig", works[2].Reader.Passages[0].Label);
        Assert.True(works[1].HasDescription);
    }

    /// <summary>
    /// Each work remembers its own place: moving on in Dordt leaves the Catechism where it was, even after Berea is
    /// opened again.
    /// </summary>
    [AvaloniaFact]
    public void EachWorkRemembersItsOwnPlace()
    {
        string dordtSection;
        using (ServiceProvider first = FeedTests.Build(FixedTime.MapDay))
        {
            LibraryViewModel library = first.GetRequiredService<LibraryViewModel>();
            library.Reader.OpenSection("Sondag 3");
            ReaderViewModel dordt = library.Works[1].Reader;
            dordt.NextCommand.Execute(null);
            dordtSection = dordt.Section;
        }

        using ServiceProvider second = FeedTests.Build(FixedTime.MapDay);
        LibraryViewModel again = second.GetRequiredService<LibraryViewModel>();
        Assert.Equal("Sondag 3", again.Reader.Section);
        Assert.Equal(dordtSection, again.Works[1].Reader.Section);
    }

    /// <summary>
    /// A passage marked in one work shows among the bookmarks next to one marked in another work.
    /// </summary>
    [AvaloniaFact]
    public void BookmarksReachAcrossWorks()
    {
        using ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        LibraryViewModel library = services.GetRequiredService<LibraryViewModel>();
        ReaderViewModel dordt = library.Works[1].Reader;
        dordt.OpenSection(dordt.Sections[0]);
        PassageViewModel catechism = library.Reader.Passages[0];
        PassageViewModel article = dordt.Passages[0];

        // The tests share one settings file: start with both unmarked, and leave them unmarked at the end.
        foreach (PassageViewModel passage in new[] { catechism, article }.Where(passage => passage.IsMarked))
        {
            passage.ToggleMarkCommand.Execute(null);
        }

        library.Bookmarks.Refresh();
        int before = library.Bookmarks.Passages.Count;
        catechism.ToggleMarkCommand.Execute(null);
        article.ToggleMarkCommand.Execute(null);
        library.Bookmarks.Refresh();

        Assert.Equal(before + 2, library.Bookmarks.Passages.Count);
        Assert.Contains(library.Bookmarks.Passages, passage => passage.Label == "Artikel 1");
        catechism.ToggleMarkCommand.Execute(null);
        article.ToggleMarkCommand.Execute(null);
    }

    /// <summary>
    /// Every person has a name, years, birth, death, a summary and key years.
    /// </summary>
    [AvaloniaFact]
    public void EveryProfileIsComplete()
    {
        using ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        PeopleFile people = services.GetRequiredService<PeopleFile>();

        Assert.InRange(people.People.Count, 10, 20);
        Assert.All(people.People, person =>
        {
            Assert.False(string.IsNullOrWhiteSpace(person.FullName));
            Assert.False(string.IsNullOrWhiteSpace(person.Dates));
            Assert.False(string.IsNullOrWhiteSpace(person.Born));
            Assert.False(string.IsNullOrWhiteSpace(person.Died));
            Assert.False(string.IsNullOrWhiteSpace(person.Summary));
            Assert.NotEmpty(person.Highlights);
        });
        Assert.Equal(people.People.Count, people.People.Select(person => person.Id).Distinct().Count());
    }

    /// <summary>
    /// Every fact has a source.
    /// </summary>
    [AvaloniaFact]
    public void EveryFactHasASource()
    {
        using ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        Assert.All(services.GetRequiredService<FeedContent>().Facts,
            fact => Assert.False(string.IsNullOrWhiteSpace(fact.Source)));
    }

    /// <summary>
    /// Shared text has the question in bold, the references to look up, and Berea's name; never Bible text.
    /// </summary>
    [AvaloniaFact]
    public void SharedTextCarriesQuestionReferencesAndName()
    {
        using ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        ReaderViewModel reader = services.GetRequiredService<LibraryViewModel>().Reader;
        reader.OpenSection("Sondag 2");
        PassageViewModel third = reader.Passages[0];

        Assert.StartsWith("*Vraag 3: Waaruit ken jy jou ellende?*", third.ShareText, StringComparison.Ordinal);
        Assert.Contains("_Slaan na: Rom. 3:20_", third.ShareText, StringComparison.Ordinal);
        Assert.EndsWith("— Berea, Bybelstudiegids", third.ShareText, StringComparison.Ordinal);
    }
}
