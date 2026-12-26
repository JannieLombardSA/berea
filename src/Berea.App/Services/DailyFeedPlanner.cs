// DAILY FEED PLANNER: decides what today's cards are. The date decides the Sondag of the Catechism (read in order,
// one a day) and the nearest day in the faith history ("Op hierdie dag"). The person, the three facts, the timeline
// and the passage from the shelf are drawn from the CardDeck: shuffled each time the app opens, with no card shown
// again until all of its kind have been, and a season's cards first while that season is on. Without a deck (some
// tests) they follow the date in turn instead, so the same day gives the same feed.

using System.Globalization;
using Berea.App.Feed;
using Berea.Core.Packs;

namespace Berea.App.Services;

/// <summary>
/// One day's feed, before it becomes cards.
/// </summary>
/// <param name="Section">The Sondag of the day, e.g. <c>Sondag 3</c>.</param>
/// <param name="Questions">That Sondag's questions and answers.</param>
/// <param name="Person">The person of the day.</param>
/// <param name="Facts">The day's three facts.</param>
/// <param name="Timeline">The day's timeline.</param>
/// <param name="IncludeMap">Whether the map card is shown today (every third day, so it stays special).</param>
/// <param name="HistoryDay">The entry for today, or else the next one in the calendar; null if there are none.</param>
/// <param name="IsToday">Whether <paramref name="HistoryDay"/> fell on today's date.</param>
/// <param name="FromLibrary">The day's passage from another work on the shelf; null when there are no other works.</param>
public sealed record DailyPlan(
    string Section,
    IReadOnlyList<Passage> Questions,
    PersonSource Person,
    IReadOnlyList<FactSource> Facts,
    CardSource Timeline,
    bool IncludeMap,
    DaySource? HistoryDay,
    bool IsToday,
    LibraryPick? FromLibrary = null);

/// <summary>
/// One passage from a work on the shelf, for the feed.
/// </summary>
/// <param name="PackId">The work's pack.</param>
/// <param name="WorkTitle">The work's title.</param>
/// <param name="Passage">The passage.</param>
public sealed record LibraryPick(string PackId, string WorkTitle, Passage Passage);

/// <summary>
/// Plans each day's feed.
/// </summary>
public sealed class DailyFeedPlanner
{
    /// <summary>How many facts each day shows.</summary>
    private const int FactsPerDay = 3;

    /// <summary>The map is shown on one day in this many.</summary>
    private const int MapEveryNthDay = 3;

    /// <summary>The Catechism's passages grouped by Sondag, in order.</summary>
    private readonly List<IGrouping<string, Passage>> _sections;

    /// <summary>The feed content.</summary>
    private readonly FeedContent _content;

    /// <summary>The Persone profiles.</summary>
    private readonly IReadOnlyList<PersonSource> _people;

    /// <summary>The other works on the shelf, each with its passages that have words, for the library card.</summary>
    private readonly List<WorkSource> _library;

    /// <summary>Shuffles the person, facts, timeline and passage; null to follow the date instead.</summary>
    private readonly CardDeck? _deck;

    /// <summary>
    /// Create the planner.
    /// </summary>
    /// <param name="catechism">The Catechism's passages in reading order.</param>
    /// <param name="content">The feed content.</param>
    /// <param name="people">The Persone profiles.</param>
    /// <param name="library">The other works on the shelf, in shelf order; one passage a day comes from them in turn.</param>
    /// <param name="deck">Shuffles the person, facts, timeline and passage; null to follow the date instead.</param>
    public DailyFeedPlanner(
        IReadOnlyList<Passage> catechism,
        FeedContent content,
        IReadOnlyList<PersonSource> people,
        IReadOnlyList<WorkSource>? library = null,
        CardDeck? deck = null)
    {
        _deck = deck;
        ArgumentNullException.ThrowIfNull(catechism);
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(people);
        _sections = catechism.GroupBy(passage => passage.Section).ToList();
        _content = content;
        _people = people;
        _library = (library ?? [])
            .Select(work => work with { Passages = [.. work.Passages.Where(passage => passage.AnswerAf.Length > 0)] })
            .Where(work => work.Passages.Count > 0)
            .ToList();
    }

    /// <summary>Gets everyone in the Persone gallery, for a feed that wants someone not yet shown.</summary>
    public IReadOnlyList<PersonSource> People => _people;

    /// <summary>Gets the feed content: facts, timelines, history days and the map.</summary>
    public FeedContent Content => _content;

    /// <summary>
    /// Plan one day's feed.
    /// </summary>
    /// <param name="day">The day.</param>
    /// <returns>The plan: a different Sondag from the day before, and freshly shuffled cards when there is a
    /// deck.</returns>
    public DailyPlan Plan(DateOnly day)
    {
        int n = day.DayNumber;
        IGrouping<string, Passage> section = _sections[n % _sections.Count];
        return new DailyPlan(
            section.Key,
            section.ToList(),
            PersonFor(day),
            FactsFor(day),
            TimelineFor(day),
            n % MapEveryNthDay == 0,
            NextHistoryDay(day),
            _content.Days.Any(d => d.Month == day.Month && d.Day == day.Day),
            FromLibrary(day));
    }

    /// <summary>
    /// The day's person: drawn from the deck, or else everyone in turn by date.
    /// </summary>
    /// <param name="day">The day.</param>
    /// <returns>The person.</returns>
    private PersonSource PersonFor(DateOnly day)
    {
        return _deck is null
            ? _people[day.DayNumber % _people.Count]
            : _deck.Draw(new CardKind<PersonSource>("person", _people, PersonName), 1, day)[0];
    }

    /// <summary>
    /// The day's facts: drawn from the deck, or else in turn by date.
    /// </summary>
    /// <param name="day">The day.</param>
    /// <returns>The facts.</returns>
    private IReadOnlyList<FactSource> FactsFor(DateOnly day)
    {
        if (_deck is not null)
        {
            return _deck.Draw(new CardKind<FactSource>("fact", _content.Facts, FactName), FactsPerDay, day);
        }

        int first = day.DayNumber * FactsPerDay;
        return [.. Enumerable.Range(first, FactsPerDay).Select(i => _content.Facts[i % _content.Facts.Count])];
    }

    /// <summary>
    /// The day's timeline: drawn from the deck, or else in turn by date.
    /// </summary>
    /// <param name="day">The day.</param>
    /// <returns>The timeline.</returns>
    private CardSource TimelineFor(DateOnly day)
    {
        return _deck is null
            ? _content.Timelines[day.DayNumber % _content.Timelines.Count]
            : _deck.Draw(new CardKind<CardSource>("timeline", _content.Timelines, TimelineName), 1, day)[0];
    }

    /// <summary>
    /// Choose the day's passage from the library: the works take turns, a day each, so every work comes round. Within
    /// a work the passage is drawn from the deck, or else its passages go in order.
    /// </summary>
    /// <param name="day">The day.</param>
    /// <returns>The work and passage; null when there are no other works.</returns>
    private LibraryPick? FromLibrary(DateOnly day)
    {
        if (_library.Count == 0)
        {
            return null;
        }

        int n = day.DayNumber;
        WorkSource work = _library[n % _library.Count];
        Passage passage = _deck is null
            ? work.Passages[(n / _library.Count) % work.Passages.Count]
            : _deck.Draw(new CardKind<Passage>("passage-" + work.PackId, work.Passages, PassageName), 1, day)[0];
        return new LibraryPick(work.PackId, work.Title, passage);
    }

    /// <summary>A person's lasting name for the deck: the profile's id.</summary>
    /// <param name="person">The person.</param>
    /// <returns>The id, e.g. <c>luther</c>.</returns>
    private static string PersonName(PersonSource person) => person.Id;

    /// <summary>A fact's lasting name for the deck: its id, or its text if it has none.</summary>
    /// <param name="fact">The fact.</param>
    /// <returns>The id, e.g. <c>luther-reis-worms</c>.</returns>
    private static string FactName(FactSource fact) => fact.Id ?? fact.Text;

    /// <summary>A timeline's lasting name for the deck: its heading.</summary>
    /// <param name="timeline">The timeline.</param>
    /// <returns>The heading, e.g. <c>Sleuteljare van die Hervorming</c>.</returns>
    private static string TimelineName(CardSource timeline) => timeline.Heading ?? string.Empty;

    /// <summary>A passage's lasting name for the deck: its number in the work's pack.</summary>
    /// <param name="passage">The passage.</param>
    /// <returns>The passage's id as text.</returns>
    private static string PassageName(Passage passage) => passage.Id.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// Find the history entry for a date: the one on that date, or else the next one in the calendar, going round
    /// to January after December, so every day shows one even while there are few entries.
    /// </summary>
    /// <param name="day">The date.</param>
    /// <returns>The entry; null if there are no entries at all.</returns>
    private DaySource? NextHistoryDay(DateOnly day)
    {
        int today = (day.Month * 100) + day.Day;
        return _content.Days.FirstOrDefault(d => (d.Month * 100) + d.Day >= today) ?? (_content.Days.Count > 0 ? _content.Days[0] : null);
    }
}
