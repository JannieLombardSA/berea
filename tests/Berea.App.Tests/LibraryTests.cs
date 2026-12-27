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

        Assert.Equal(["heidelberg", "geloofsbelydenisse", "dordt", "calvyn-institusie", "burgon-hersiening", "luther-stellings", "zwingli-artikels", "gelofte", "luther-dolmetsch", "luther-skool", "luther-sakrament"], works.Select(work => work.Reader.PackId));
        Assert.All(works, work => Assert.NotEmpty(work.Reader.Passages));

        // The tests share one settings file, so open each work at its start rather than where an earlier test left it.
        foreach (WorkTileViewModel work in works)
        {
            work.Reader.OpenSection(work.Reader.Sections[0]);
        }

        Assert.Equal("Apostoliese Geloofsbelydenis", works[1].Reader.Passages[0].Label);
        Assert.Equal(
            ["Apostoliese Geloofsbelydenis", "Geloofsbelydenis van Nicea", "Geloofsbelydenis van Athanasius"],
            works[1].Reader.Sections);
        Assert.Equal("Artikel 1", works[2].Reader.Passages[0].Label);
        Assert.Equal("Oorsig", works[3].Reader.Passages[0].Label);
        Assert.Equal("Bladsy iv", works[4].Reader.Passages[0].Label);
        Assert.Equal(
            ["Vooraf: Scrivener se oordeel", "Opdrag", "Voorwoord", "Artikel I: Die nuwe Griekse teks"],
            works[4].Reader.Sections);
        Assert.Equal("Aanhef", works[5].Reader.Passages[0].Label);
        Assert.Equal(
            ["Aanhef", "Stellings 1 tot 25", "Stellings 26 tot 50", "Stellings 51 tot 75", "Stellings 76 tot 95"],
            works[5].Reader.Sections);
        Assert.NotEmpty(works[1].Description);
    }

    /// <summary>
    /// Each work stands on the shelf as its own book: its own pictures, its cover title and year in the picture's
    /// perspective, and its title page with the place and year of the first edition.
    /// </summary>
    [AvaloniaFact]
    public void EveryWorkIsABookOnTheShelf()
    {
        using ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        LibraryViewModel library = services.GetRequiredService<LibraryViewModel>();

        Assert.Equal(["brown", "scroll", "red", "black", "green", "scroll", "scroll", "scroll", "scroll", "scroll", "scroll"], library.Works.Select(work => work.Look.Colour));

        // The three creeds stand as one scroll next to the Catechism.
        Assert.True(library.Works[1].IsScroll);
        Assert.Equal("Die Drie Belydenisse", library.Works[1].CoverTitle);
        Assert.True(library.Works[6].IsScroll);
        Assert.Equal("MDXXIII", library.Works[6].Look.YearRoman);
        Assert.True(library.Works[7].IsScroll);
        Assert.Equal("MDCCCXXXVIII", library.Works[7].Look.YearRoman);

        // Luther's open letter on translating (1530) is a scroll too, as a letter.
        Assert.True(library.Works[8].IsScroll);
        Assert.Equal("MDXXX", library.Works[8].Look.YearRoman);

        // His sermon on keeping children at school (1530) follows it as a scroll.
        Assert.True(library.Works[9].IsScroll);
        Assert.Equal("Luther: Kinders en die skool", library.Works[9].CoverTitle);
        Assert.True(library.Works[10].IsScroll);
        Assert.Equal("Luther: Tot die sakrament", library.Works[10].CoverTitle);
        Assert.True(library.Works[5].IsScroll);
        Assert.False(library.Works[0].IsScroll);
        Assert.Equal("MDXVII", library.Works[5].Look.YearRoman);
        Assert.Equal("Dordtse Leerreëls", library.Works[2].CoverTitle);
        Assert.Equal("MDCXIX", library.Works[2].Look.YearRoman);
        Assert.Equal("avares://Berea.App/Assets/Library/shelf-red.webp", library.Works[2].ShelfPicture);

        // Burgon's book offers the whole English book as a PDF; the others have none.
        Assert.True(library.Works[4].Reader.HasPdf);
        Assert.EndsWith("burgon-revision-revised-1883.pdf", library.Works[4].Reader.PdfAddress!.AbsoluteUri, StringComparison.Ordinal);
        Assert.All(library.Works.Where(work => work != library.Works[4]), work => Assert.False(work.Reader.HasPdf));
        Assert.All(library.Works, work => Assert.Equal(8, work.TitleCorners.Count));
        Assert.EndsWith("calvyn.jpg", library.PeoplePortrait, StringComparison.Ordinal);
    }

    /// <summary>
    /// A work missing from the shelf file still gets a book: the next leather, its own title and its year.
    /// </summary>
    [Fact]
    public void AWorkWithoutAShelfEntryGetsAPlainBook()
    {
        ShelfBookSource pattern = new("dordt", "red", new CoverFrameSource(75, 370, 25, 45, 615, 598), "Dordtse Leerreëls", "1619",
            "Die Dordtse", "Leerreëls", "Dordrecht", "MDCXIX");
        ShelfBookSource look = WorkTileViewModel.PlainLook("Die Nederlandse Geloofsbelydenis (1561)", "nggb", pattern);

        Assert.Equal("nggb", look.PackId);
        Assert.Equal("red", look.Colour);
        Assert.Equal("Die Nederlandse Geloofsbelydenis", look.CoverTitle);
        Assert.Equal("1561", look.Year);
        Assert.Empty(look.Imprint);
    }

    /// <summary>
    /// Taking a book off the shelf opens its work and asks the view to play the opening; going back asks for the
    /// closing; when the view is done, nothing is left playing. A work opened from elsewhere (the feed) plays nothing.
    /// </summary>
    [AvaloniaFact]
    public void OpeningAndClosingABook()
    {
        using ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        LibraryViewModel library = services.GetRequiredService<LibraryViewModel>();
        WorkTileViewModel dordt = library.Works[2];

        dordt.OpenCommand.Execute(null);
        Assert.Same(dordt.Reader, library.Page);
        Assert.Same(dordt, library.Animating);
        Assert.False(library.IsClosing);
        library.FinishAnimationCommand.Execute(null);
        Assert.Null(library.Animating);

        library.BackCommand.Execute(null);
        Assert.True(library.IsHome);
        Assert.Same(dordt, library.Animating);
        Assert.True(library.IsClosing);
        library.FinishAnimationCommand.Execute(null);
        Assert.Null(library.Animating);
        Assert.False(library.IsClosing);

        library.OpenReaderAt("Sondag 3");
        library.BackCommand.Execute(null);
        Assert.Null(library.Animating);
    }

    /// <summary>
    /// The Erkennings page opens with the statement on ownership and copyright, thanks the contributors and marks
    /// the shelf's pictures as AI-generated; the thank-you stays hidden until it is written.
    /// </summary>
    [AvaloniaFact]
    public void TheCreditsNameEveryContributor()
    {
        using ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        LibraryViewModel library = services.GetRequiredService<LibraryViewModel>();
        library.OpenCreditsCommand.Execute(null);

        CreditsViewModel credits = Assert.IsType<CreditsViewModel>(library.Page);
        List<CreditEntryViewModel> entries = [.. credits.Sections.SelectMany(section => section.Entries)];
        Assert.Contains(entries, entry => entry.Name == "Johann Snyman");
        Assert.Contains(entries, entry => entry.Name == "Jan Louis Lombard");
        Assert.Contains(entries, entry => entry.Text.Contains("Grok", StringComparison.Ordinal) && entry.Text.Contains("KI-gegenereer", StringComparison.Ordinal));
        Assert.False(credits.HasThanks);
        Assert.Equal("Eienaarskap en kopiereg", credits.Sections[0].Heading);
        Assert.Contains(credits.Sections[0].Entries, entry => entry.Text.Contains("terugvoervorm", StringComparison.Ordinal));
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
            ReaderViewModel dordt = library.Works[2].Reader;
            dordt.GoToSection(0);
            dordt.NextCommand.Execute(null);
            dordtSection = dordt.Section;
        }

        using ServiceProvider second = FeedTests.Build(FixedTime.MapDay);
        LibraryViewModel again = second.GetRequiredService<LibraryViewModel>();
        Assert.Equal("Sondag 3", again.Reader.Section);
        Assert.Equal(dordtSection, again.Works[2].Reader.Section);
    }

    /// <summary>
    /// A passage marked in one work shows among the bookmarks next to one marked in another work.
    /// </summary>
    [AvaloniaFact]
    public void BookmarksReachAcrossWorks()
    {
        using ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        LibraryViewModel library = services.GetRequiredService<LibraryViewModel>();
        ReaderViewModel dordt = library.Works[2].Reader;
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
        Assert.EndsWith("— Waterpoort, Bybelstudiegids", third.ShareText, StringComparison.Ordinal);
    }
}
