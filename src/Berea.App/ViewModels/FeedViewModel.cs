// FEED: the day's cards, one per page, or two side by side like an open book when the window is wide enough
// (PageSize, set by the view from the layout the style file chose). Swiping (or the previous and next buttons) moves between them; the card on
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

    /// <summary>"{0}–{1} van {2}" for an open book, prepared once.</summary>
    private static readonly CompositeFormat SpreadPositionFormat = CompositeFormat.Parse(Strings.Feed_SpreadPosition);

    /// <summary>Whether animations are kept to a minimum.</summary>
    private readonly bool _reducedMotion;

    /// <summary>Gets or sets the index of the card on screen; -1 when there are no cards.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Position), nameof(LeftCard), nameof(RightCard))]
    [NotifyCanExecuteChangedFor(nameof(PreviousCommand), nameof(NextCommand))]
    private int _selectedIndex = -1;

    /// <summary>
    /// Gets or sets how many cards show at once: 1, or 2 side by side (an open book) on a wide window. The view sets
    /// it from the layout the style file chose, so this class knows nothing about widths or screens.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Position), nameof(RightCard))]
    [NotifyCanExecuteChangedFor(nameof(PreviousCommand), nameof(NextCommand))]
    private int _pageSize = 1;

    /// <summary>The cards on screen now, whose animations are running.</summary>
    private readonly List<CardViewModel> _shown = [];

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
        : RightCard is null
            ? string.Format(CultureInfo.CurrentCulture, PositionFormat, SelectedIndex + 1, Cards.Count)
            : string.Format(CultureInfo.CurrentCulture, SpreadPositionFormat, SelectedIndex + 1, SelectedIndex + 2, Cards.Count);

    /// <summary>Gets the card on the left of an open book (the current card).</summary>
    public CardViewModel? LeftCard => SelectedIndex >= 0 && SelectedIndex < Cards.Count ? Cards[SelectedIndex] : null;

    /// <summary>Gets the card on the right of an open book, or null when one card shows or this is the last.</summary>
    public CardViewModel? RightCard => PageSize > 1 && SelectedIndex >= 0 && SelectedIndex + 1 < Cards.Count
        ? Cards[SelectedIndex + 1]
        : null;

    /// <summary>
    /// Start the cards that arrived and reset the ones that left.
    /// </summary>
    /// <param name="value">The index of the card now on screen (the left one of an open book).</param>
    partial void OnSelectedIndexChanged(int value)
    {
        ShowCards();
    }

    /// <summary>
    /// Start the animations of the cards now on screen, and put the ones that left back to their start.
    /// </summary>
    /// <param name="value">The new number of cards per page.</param>
    partial void OnPageSizeChanged(int value)
    {
        ShowCards();
    }

    /// <summary>
    /// Bring the running animations in line with the cards on screen: a card that stays on screen keeps going.
    /// </summary>
    private void ShowCards()
    {
        List<CardViewModel> now = [.. new[] { LeftCard, RightCard }.OfType<CardViewModel>()];
        foreach (CardViewModel card in _shown.Except(now))
        {
            card.Deactivate();
        }

        foreach (CardViewModel card in now.Except(_shown))
        {
            card.Activate(_reducedMotion);
        }

        _shown.Clear();
        _shown.AddRange(now);
    }

    /// <summary>Go to the previous card.</summary>
    [RelayCommand(CanExecute = nameof(CanGoPrevious))]
    private void Previous()
    {
        SelectedIndex = Math.Max(0, SelectedIndex - PageSize);
    }

    /// <summary>Go to the next card.</summary>
    [RelayCommand(CanExecute = nameof(CanGoNext))]
    private void Next()
    {
        SelectedIndex = Math.Min(Cards.Count - 1, SelectedIndex + PageSize);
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
        return SelectedIndex + PageSize < Cards.Count;
    }
}
