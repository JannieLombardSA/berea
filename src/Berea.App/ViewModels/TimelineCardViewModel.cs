// TIMELINE CARD: key years that appear one after another down a line.

using System.Text;
using Berea.App.Feed;
using Berea.App.Resources;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Berea.App.ViewModels;

/// <summary>
/// A feed card showing key years in order.
/// </summary>
public sealed partial class TimelineCardViewModel : CardViewModel
{
    /// <summary>
    /// The pause between one year appearing and the next, in milliseconds.
    /// </summary>
    private const int StepDelayMilliseconds = 280;

    /// <summary>
    /// Counts the reveals started. A running reveal stops as soon as this changes, so swiping away or replaying
    /// always wins over a reveal that is still busy. (A counter needs no disposing, unlike a cancellation source.)
    /// </summary>
    private int _revealNumber;

    /// <summary>
    /// Create the card from its feed entry.
    /// </summary>
    /// <param name="source">The card's entry in the feed file; must be of kind <c>timeline</c>.</param>
    public TimelineCardViewModel(CardSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        Heading = source.Heading ?? string.Empty;
        Entries = (source.Entries ?? []).Select(entry => new TimelineEntryViewModel(entry.Year, entry.Text)).ToList();
        StringBuilder text = new StringBuilder().Append('*').Append(Heading).Append("*\n\n");
        foreach (TimelineEntrySource entry in source.Entries ?? [])
        {
            text.Append(entry.Year).Append(" – ").Append(entry.Text).Append('\n');
        }

        ShareText = text.Append('\n').Append(Strings.Share_Attribution).ToString();
    }

    /// <summary>Gets the card's heading.</summary>
    public string Heading { get; }

    /// <summary>Gets the years, oldest first.</summary>
    public IReadOnlyList<TimelineEntryViewModel> Entries { get; }

    /// <summary>Gets the text that goes with a shared picture, formatted for WhatsApp.</summary>
    public string ShareText { get; }

    /// <summary>
    /// Show the years one after another, or all at once when motion is reduced.
    /// </summary>
    /// <returns>A task that finishes when every year is shown or the reveal is stopped.</returns>
    public async Task RevealAsync()
    {
        int myNumber = _revealNumber;
        if (ReducedMotion)
        {
            foreach (TimelineEntryViewModel entry in Entries)
            {
                entry.IsShown = true;
            }

            return;
        }

        foreach (TimelineEntryViewModel entry in Entries)
        {
            await Task.Delay(StepDelayMilliseconds).ConfigureAwait(true);
            if (myNumber != _revealNumber)
            {
                // Swiped away or replayed part-way: a newer reveal (or the reset) has taken over.
                return;
            }

            entry.IsShown = true;
        }
    }

    /// <summary>
    /// Show the years again from the start.
    /// </summary>
    [RelayCommand]
    private void Replay()
    {
        Restart();
    }

    /// <summary>
    /// Start the reveal.
    /// </summary>
    protected override void OnActivated()
    {
        Restart();
    }

    /// <summary>
    /// Stop the reveal and hide every year again.
    /// </summary>
    protected override void OnDeactivated()
    {
        StopAndHide();
    }

    /// <summary>
    /// Hide every year and start the reveal from the first.
    /// </summary>
    private void Restart()
    {
        StopAndHide();

        // Fire and forget is safe here: RevealAsync stops by itself when a newer reveal starts.
        _ = RevealAsync();
    }

    /// <summary>
    /// Stop a running reveal and hide every year.
    /// </summary>
    private void StopAndHide()
    {
        _revealNumber++;
        foreach (TimelineEntryViewModel entry in Entries)
        {
            entry.IsShown = false;
        }
    }
}
