// CARD DECK AND SEASON TESTS: the feed's shuffle shows every card once before any comes round again, remembers what
// was shown from one opening to the next, puts a season's cards first while the season is on, and the church
// year's dates come out right.
using Berea.App.Feed;
using Berea.App.Services;
using Berea.Core.Settings;

namespace Berea.App.Tests;

/// <summary>
/// Tests for <see cref="CardDeck"/> and <see cref="SeasonCalendar"/>.
/// </summary>
public sealed class CardDeckTests : IDisposable
{
    /// <summary>A settings folder of its own, removed afterwards.</summary>
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "berea-deck-" + Guid.NewGuid().ToString("N"));

    /// <summary>Ten cards named "a" to "j".</summary>
    private static readonly CardKind<string> Letters = new("letter", [.. "abcdefghij".Select(c => c.ToString())], c => c);

    /// <summary>A day in no season: 20 August 2027.</summary>
    private static readonly DateOnly Ordinary = new(2027, 8, 20);

    /// <summary>
    /// Remove the settings folder.
    /// </summary>
    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    /// <summary>
    /// Drawing three at a time, every card is shown once before any is shown again, also across openings of the app
    /// (a new deck reading the same settings).
    /// </summary>
    [Fact]
    public void EveryCardComesOnceBeforeAnyRepeats()
    {
        List<string> shown = [];
        for (int opening = 0; opening < 3; opening++)
        {
            CardDeck deck = NewDeck(new Random(opening));
            shown.AddRange(deck.Draw(Letters, 3, Ordinary));
        }

        shown.AddRange(NewDeck(new Random(9)).Draw(Letters, 1, Ordinary));

        Assert.Equal(10, shown.Count);
        Assert.Equal(10, shown.Distinct().Count());
    }

    /// <summary>
    /// When a round runs out partway through a draw, the rest comes from a new round without repeating within the draw.
    /// </summary>
    [Fact]
    public void ANewRoundStartsWhenTheCardsRunOut()
    {
        CardDeck deck = NewDeck(new Random(1));
        deck.Draw(Letters, 9, Ordinary);

        IReadOnlyList<string> next = deck.Draw(Letters, 3, Ordinary);

        Assert.Equal(3, next.Count);
        Assert.Equal(3, next.Distinct().Count());
    }

    /// <summary>
    /// Two decks with different shuffles give a different order: the feed is not the same every time it opens.
    /// </summary>
    [Fact]
    public void TheOrderChangesFromOneShuffleToTheNext()
    {
        IReadOnlyList<string> first = NewDeck(new Random(1)).Draw(Letters, 10, Ordinary);
        new SettingsStore(_folder).Save(new AppSettings());
        IReadOnlyList<string> second = NewDeck(new Random(2)).Draw(Letters, 10, Ordinary);

        Assert.NotEqual(first, second);
    }

    /// <summary>
    /// In Advent, the cards listed under Advent come first; outside it they take their turn like any other.
    /// </summary>
    [Fact]
    public void ASeasonsCardsComeFirst()
    {
        SeasonsFile seasons = new(new Dictionary<string, IReadOnlyList<string>>
        {
            [SeasonCalendar.Advent] = ["letter:g", "letter:h"],
        });

        IReadOnlyList<string> inAdvent = new CardDeck(new SettingsStore(_folder), seasons, new Random(3))
            .Draw(Letters, 2, new DateOnly(2026, 12, 10));

        Assert.Equal(["g", "h"], inAdvent.Order());
    }

    /// <summary>
    /// Easter and Advent fall on the right dates, and a date gets the right season.
    /// </summary>
    [Fact]
    public void TheChurchYearsDatesAreRight()
    {
        Assert.Equal(new DateOnly(2027, 3, 28), SeasonCalendar.EasterSunday(2027));
        Assert.Equal(new DateOnly(2025, 4, 20), SeasonCalendar.EasterSunday(2025));
        Assert.Equal(new DateOnly(2038, 4, 25), SeasonCalendar.EasterSunday(2038));
        Assert.Equal(new DateOnly(2026, 11, 29), SeasonCalendar.FirstSundayOfAdvent(2026));
        Assert.Equal(new DateOnly(2027, 11, 28), SeasonCalendar.FirstSundayOfAdvent(2027));

        Assert.Contains(SeasonCalendar.Advent, SeasonCalendar.SeasonsOn(new DateOnly(2026, 12, 24)));
        Assert.Contains(SeasonCalendar.Christmas, SeasonCalendar.SeasonsOn(new DateOnly(2027, 1, 6)));
        Assert.Contains(SeasonCalendar.Lent, SeasonCalendar.SeasonsOn(new DateOnly(2027, 2, 10)));
        Assert.Contains(SeasonCalendar.Easter, SeasonCalendar.SeasonsOn(new DateOnly(2027, 3, 28)));
        Assert.Contains(SeasonCalendar.Pentecost, SeasonCalendar.SeasonsOn(new DateOnly(2027, 5, 16)));
        Assert.Contains(SeasonCalendar.ReformationDay, SeasonCalendar.SeasonsOn(new DateOnly(2027, 10, 31)));
        Assert.Empty(SeasonCalendar.SeasonsOn(Ordinary));
    }

    /// <summary>
    /// A deck on this test's settings folder with no seasons.
    /// </summary>
    /// <param name="random">The shuffle.</param>
    /// <returns>The deck.</returns>
    private CardDeck NewDeck(Random random)
    {
        return new CardDeck(new SettingsStore(_folder), new SeasonsFile(new Dictionary<string, IReadOnlyList<string>>()), random);
    }
}
