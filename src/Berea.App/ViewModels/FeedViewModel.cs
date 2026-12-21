// FEED: the day's cards, one per page. Swiping (or the previous and next buttons) moves between them; the card on
// screen plays its animation and the one that left goes back to its start. Which cards appear is decided by the
// DailyFeedPlanner from the date, so each day brings the next Sondag, a person, facts and a timeline.

using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using Berea.App.Feed;
using Berea.App.Resources;
using Berea.App.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Berea.App.ViewModels;

/// <summary>
/// The day's feed of cards.
/// </summary>
public sealed partial class FeedViewModel : ViewModelBase
{
    /// <summary>"{0} van {1}", prepared once.</summary>
    private static readonly CompositeFormat PositionFormat = CompositeFormat.Parse(Strings.Feed_Position);

    /// <summary>Whether animations are kept to a minimum.</summary>
    private readonly bool _reducedMotion;

    /// <summary>Gets or sets the index of the card on screen; -1 when there are no cards.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Position))]
    [NotifyCanExecuteChangedFor(nameof(PreviousCommand), nameof(NextCommand))]
    private int _selectedIndex = -1;

    /// <summary>
    /// Build today's cards.
    /// </summary>
    /// <param name="planner">Decides what today's cards are.</param>
    /// <param name="catechism">The Catechism, for the work's title.</param>
    /// <param name="content">The feed content, for the map.</param>
    /// <param name="time">The clock; a fixed one in tests.</param>
    /// <param name="motion">Whether animations should play.</param>
    /// <param name="bookmarks">The marked passages.</param>
    public FeedViewModel(
        DailyFeedPlanner planner,
        CatechismSource catechism,
        FeedContent content,
        TimeProvider time,
        MotionPolicy motion,
        Bookmarks bookmarks)
    {
        ArgumentNullException.ThrowIfNull(planner);
        ArgumentNullException.ThrowIfNull(catechism);
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(motion);

        _reducedMotion = motion.ReducedMotion;
        DateOnly today = DateOnly.FromDateTime(time.GetLocalNow().DateTime);
        DailyPlan plan = planner.Plan(today);
        Section = plan.Section;

        // The order mixes the kinds, so no two cards of the same kind follow each other after the questions.
        foreach (Core.Packs.Passage question in plan.Questions)
        {
            Cards.Add(new CatechismCardViewModel(catechism.Title, question, bookmarks));
        }

        if (plan.HistoryDay is not null)
        {
            Cards.Add(new HistoryDayCardViewModel(plan.HistoryDay, plan.IsToday));
        }

        Cards.Add(new PersonCardViewModel(plan.Person, id => PersonRequested?.Invoke(this, id)));
        Cards.Add(new FactCardViewModel(plan.Facts[0]));
        Cards.Add(new TimelineCardViewModel(plan.Timeline));
        Cards.Add(new FactCardViewModel(plan.Facts[1]));
        if (plan.IncludeMap)
        {
            Cards.Add(new MapCardViewModel(content.Map));
        }

        foreach (FactSource fact in plan.Facts.Skip(2))
        {
            Cards.Add(new FactCardViewModel(fact));
        }

        Cards.Add(new EndCardViewModel(
            plan.Section,
            () => ReaderRequested?.Invoke(this, plan.Section),
            () => PeopleRequested?.Invoke(this, EventArgs.Empty),
            () => SearchRequested?.Invoke(this, EventArgs.Empty)));

        SelectedIndex = 0;
    }

    /// <summary>Raised when the end card asks for the search screen.</summary>
    public event EventHandler? SearchRequested;

    /// <summary>Raised when the end card asks for a Sondag in the reader; the argument is the Sondag.</summary>
    public event EventHandler<string>? ReaderRequested;

    /// <summary>Raised when the end card asks for the Persone gallery.</summary>
    public event EventHandler? PeopleRequested;

    /// <summary>Raised when a person card asks for a full profile; the argument is the person's id.</summary>
    public event EventHandler<string>? PersonRequested;

    /// <summary>Gets today's Sondag, e.g. "Sondag 3".</summary>
    public string Section { get; }

    /// <summary>Gets today's cards, in order.</summary>
    public ObservableCollection<CardViewModel> Cards { get; } = [];

    /// <summary>Gets the position shown between the buttons, e.g. "2 van 9".</summary>
    public string Position => SelectedIndex < 0
        ? string.Empty
        : string.Format(CultureInfo.CurrentCulture, PositionFormat, SelectedIndex + 1, Cards.Count);

    /// <summary>
    /// Start the card that arrived and reset the one that left.
    /// </summary>
    /// <param name="oldValue">The card that was on screen.</param>
    /// <param name="newValue">The card now on screen.</param>
    partial void OnSelectedIndexChanged(int oldValue, int newValue)
    {
        if (oldValue >= 0 && oldValue < Cards.Count)
        {
            Cards[oldValue].Deactivate();
        }

        if (newValue >= 0 && newValue < Cards.Count)
        {
            Cards[newValue].Activate(_reducedMotion);
        }
    }

    /// <summary>Go to the previous card.</summary>
    [RelayCommand(CanExecute = nameof(CanGoPrevious))]
    private void Previous()
    {
        SelectedIndex--;
    }

    /// <summary>Go to the next card.</summary>
    [RelayCommand(CanExecute = nameof(CanGoNext))]
    private void Next()
    {
        SelectedIndex++;
    }

    /// <summary>Whether there is a card before this one.</summary>
    /// <returns>True when this is not the first card.</returns>
    private bool CanGoPrevious()
    {
        return SelectedIndex > 0;
    }

    /// <summary>Whether there is a card after this one.</summary>
    /// <returns>True when this is not the last card.</returns>
    private bool CanGoNext()
    {
        return SelectedIndex < Cards.Count - 1;
    }
}
