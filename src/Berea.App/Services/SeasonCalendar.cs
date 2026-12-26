// SEASON CALENDAR: which seasons of the church year a date falls in, worked out for any year, so the feed can put a
// season's cards first (Feed/seasons.json says which cards belong to which season). Easter is found by the
// Gregorian computus (the anonymous algorithm published by Meeus, "Astronomical Algorithms", ch. 8); the other
// moving feasts are counted from it, and Advent from Christmas.
namespace Berea.App.Services;

/// <summary>
/// The seasons of the church year, by date.
/// </summary>
public static class SeasonCalendar
{
    /// <summary>The four Sundays before Christmas, up to Christmas Eve.</summary>
    public const string Advent = "advent";

    /// <summary>Christmas Day up to Epiphany (6 January).</summary>
    public const string Christmas = "kersfees";

    /// <summary>Lent: Ash Wednesday up to the Saturday before Easter.</summary>
    public const string Lent = "lydenstyd";

    /// <summary>Easter Sunday and the week after it.</summary>
    public const string Easter = "paasfees";

    /// <summary>Ascension Day (forty days after Easter, counting Easter) up to the day before Pentecost.</summary>
    public const string Ascension = "hemelvaart";

    /// <summary>Pentecost Sunday and the week after it.</summary>
    public const string Pentecost = "pinkster";

    /// <summary>The week up to Reformation Day, 31 October, the date of Luther's 95 Theses.</summary>
    public const string ReformationDay = "hervormingsdag";

    /// <summary>
    /// The seasons a date falls in; usually none or one.
    /// </summary>
    /// <param name="day">The date.</param>
    /// <returns>The seasons' names, as Feed/seasons.json uses them.</returns>
    public static IReadOnlyList<string> SeasonsOn(DateOnly day)
    {
        List<string> seasons = [];
        DateOnly easter = EasterSunday(day.Year);

        if (Within(day, FirstSundayOfAdvent(day.Year), new DateOnly(day.Year, 12, 24)))
        {
            seasons.Add(Advent);
        }

        // Christmas runs over the turn of the year: 25 December to 6 January.
        if ((day.Month == 12 && day.Day >= 25) || (day.Month == 1 && day.Day <= 6))
        {
            seasons.Add(Christmas);
        }

        if (Within(day, easter.AddDays(-46), easter.AddDays(-1)))
        {
            seasons.Add(Lent);
        }

        if (Within(day, easter, easter.AddDays(6)))
        {
            seasons.Add(Easter);
        }

        if (Within(day, easter.AddDays(39), easter.AddDays(48)))
        {
            seasons.Add(Ascension);
        }

        if (Within(day, easter.AddDays(49), easter.AddDays(55)))
        {
            seasons.Add(Pentecost);
        }

        if (Within(day, new DateOnly(day.Year, 10, 25), new DateOnly(day.Year, 10, 31)))
        {
            seasons.Add(ReformationDay);
        }

        return seasons;
    }

    /// <summary>
    /// Easter Sunday in the Gregorian calendar.
    /// </summary>
    /// <param name="year">The year.</param>
    /// <returns>The date of Easter Sunday, e.g. 28 March 2027.</returns>
    public static DateOnly EasterSunday(int year)
    {
        // The anonymous Gregorian algorithm: a is the year's place in the 19-year cycle of the moon, b and c split the
        // year into centuries, and the rest corrects for leap years and the moon until l gives the days from 22 March.
        int a = year % 19;
        int b = year / 100;
        int c = year % 100;
        int d = b / 4;
        int e = b % 4;
        int f = (b + 8) / 25;
        int g = (b - f + 1) / 3;
        int h = ((19 * a) + b - d - g + 15) % 30;
        int i = c / 4;
        int k = c % 4;
        int l = (32 + (2 * e) + (2 * i) - h - k) % 7;
        int m = (a + (11 * h) + (22 * l)) / 451;
        int month = (h + l - (7 * m) + 114) / 31;
        int dayOfMonth = ((h + l - (7 * m) + 114) % 31) + 1;
        return new DateOnly(year, month, dayOfMonth);
    }

    /// <summary>
    /// The first Sunday of Advent: the fourth Sunday before Christmas Day.
    /// </summary>
    /// <param name="year">The year.</param>
    /// <returns>The date, e.g. 29 November 2026.</returns>
    public static DateOnly FirstSundayOfAdvent(int year)
    {
        // The last Sunday on or before Christmas Eve is the fourth Sunday of Advent; the first is three weeks earlier.
        DateOnly christmasEve = new(year, 12, 24);
        DateOnly fourthSunday = christmasEve.AddDays(-(int)christmasEve.DayOfWeek);
        return fourthSunday.AddDays(-21);
    }

    /// <summary>
    /// Whether a date lies between two others, both included.
    /// </summary>
    /// <param name="day">The date.</param>
    /// <param name="first">The first date.</param>
    /// <param name="last">The last date.</param>
    /// <returns>True when first ≤ day ≤ last.</returns>
    private static bool Within(DateOnly day, DateOnly first, DateOnly last)
    {
        return day >= first && day <= last;
    }
}
