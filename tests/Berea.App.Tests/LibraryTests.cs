// LIBRARY TESTS: the reader moves Sondag by Sondag and remembers where the user was; the Persone profiles are
// complete; shared text carries the question, the references and Berea's name.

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
