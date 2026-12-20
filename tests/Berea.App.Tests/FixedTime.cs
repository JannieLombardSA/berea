// FIXED CLOCK: makes "today" a chosen day, so a test always gets the same day's feed.

namespace Berea.App.Tests;

/// <summary>
/// A clock that always says it is midday on one day, in UTC.
/// </summary>
/// <param name="day">The day it always is.</param>
internal sealed class FixedTime(DateOnly day) : TimeProvider
{
    /// <summary>
    /// A day on which the map card is shown (the map comes every third day: DailyFeedPlanner).
    /// </summary>
    public static readonly DateOnly MapDay = FirstDayFrom(new DateOnly(2027, 1, 4), dayNumber => dayNumber % 3 == 0);

    /// <inheritdoc />
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    /// <inheritdoc />
    public override DateTimeOffset GetUtcNow()
    {
        return new DateTimeOffset(day.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero);
    }

    /// <summary>
    /// Find the first day, from a start day on, whose day number passes a test.
    /// </summary>
    /// <param name="start">The first day to try.</param>
    /// <param name="wanted">The test on the day number.</param>
    /// <returns>The day.</returns>
    private static DateOnly FirstDayFrom(DateOnly start, Func<int, bool> wanted)
    {
        DateOnly day = start;
        while (!wanted(day.DayNumber))
        {
            day = day.AddDays(1);
        }

        return day;
    }
}
