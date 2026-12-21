// HISTORY DAY CARD ("Op hierdie dag"): one day in the faith history of the Christian Afrikaner, with its date,
// what happened, a few words from the original where there are some, and the source.

using System.Globalization;
using System.Text;
using Berea.App.Feed;
using Berea.App.Resources;

namespace Berea.App.ViewModels;

/// <summary>
/// A card for one dated entry.
/// </summary>
public sealed class HistoryDayCardViewModel : CardViewModel
{
    /// <summary>
    /// Create the card.
    /// </summary>
    /// <param name="entry">The entry.</param>
    /// <param name="isToday">Whether it happened on today's date (the heading then says so).</param>
    public HistoryDayCardViewModel(DaySource entry, bool isToday)
    {
        ArgumentNullException.ThrowIfNull(entry);
        Entry = entry;
        Heading = isToday ? Strings.Day_Today : Strings.Day_Other;

        // Dates are written in the language the buttons are in, e.g. "21 April 1838".
        DateText = entry.Date.ToString("d MMMM yyyy", CultureInfo.GetCultureInfo(Strings.Day_Culture));
        StringBuilder share = new StringBuilder()
            .Append('*').Append(Heading).Append(": ").Append(DateText).Append("*\n\n")
            .Append('*').Append(entry.Title).Append("*\n").Append(entry.Text).Append("\n\n");
        if (HasQuote)
        {
            share.Append('_').Append(entry.Quote).Append("_\n\n");
        }

        ShareText = share.Append('_').Append(entry.Source).Append("_\n\n").Append(Strings.Share_Attribution).ToString();
    }

    /// <summary>Gets the entry shown.</summary>
    public DaySource Entry { get; }

    /// <summary>Gets "Op hierdie dag", or "Uit ons geloofsgeskiedenis" when the date is not today.</summary>
    public string Heading { get; }

    /// <summary>Gets the date it happened, written out.</summary>
    public string DateText { get; }

    /// <summary>Gets a value indicating whether there are words from the original to show.</summary>
    public bool HasQuote => !string.IsNullOrEmpty(Entry.Quote);

    /// <summary>Gets the text that goes with a shared picture, formatted for WhatsApp.</summary>
    public string ShareText { get; }

    /// <inheritdoc />
    protected override void OnActivated()
    {
    }

    /// <inheritdoc />
    protected override void OnDeactivated()
    {
    }
}
