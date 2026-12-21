// DAILY FEED PLANNER: decides what today's cards are. Every day brings the next Sondag of the Catechism, the nearest
// day in the faith history ("Op hierdie dag"), a person, three facts and a timeline, in turn, so the feed is
// different each day and over the weeks covers everything. The
// plan depends only on the date: the same day always gives the same feed, with no tracking of what was read.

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
public sealed record DailyPlan(
    string Section,
    IReadOnlyList<Passage> Questions,
    PersonSource Person,
    IReadOnlyList<FactSource> Facts,
    CardSource Timeline,
    bool IncludeMap,
    DaySource? HistoryDay,
    bool IsToday);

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

    /// <summary>
    /// Create the planner.
    /// </summary>
    /// <param name="catechism">The Catechism's passages in reading order.</param>
    /// <param name="content">The feed content.</param>
    /// <param name="people">The Persone profiles.</param>
    public DailyFeedPlanner(IReadOnlyList<Passage> catechism, FeedContent content, IReadOnlyList<PersonSource> people)
    {
        ArgumentNullException.ThrowIfNull(catechism);
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(people);
        _sections = catechism.GroupBy(passage => passage.Section).ToList();
        _content = content;
        _people = people;
    }

    /// <summary>Gets everyone in the Persone gallery, for a feed that wants someone not yet shown.</summary>
    public IReadOnlyList<PersonSource> People => _people;

    /// <summary>Gets the feed content: facts, timelines, history days and the map.</summary>
    public FeedContent Content => _content;

    /// <summary>
    /// Plan one day's feed.
    /// </summary>
    /// <param name="day">The day.</param>
    /// <returns>The plan: the same for the same day, different from the day before.</returns>
    public DailyPlan Plan(DateOnly day)
    {
        int n = day.DayNumber;
        IGrouping<string, Passage> section = _sections[n % _sections.Count];
        List<FactSource> facts = Enumerable.Range(0, FactsPerDay)
            .Select(i => _content.Facts[((n * FactsPerDay) + i) % _content.Facts.Count])
            .ToList();

        return new DailyPlan(
            section.Key,
            section.ToList(),
            _people[n % _people.Count],
            facts,
            _content.Timelines[n % _content.Timelines.Count],
            n % MapEveryNthDay == 0,
            NextHistoryDay(day),
            _content.Days.Any(d => d.Month == day.Month && d.Day == day.Day));
    }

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
