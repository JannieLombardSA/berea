// FEED: the cards, one per page, or two side by side like an open book when the window is wide enough (PageSize,
// set by the view from the layout the style file chose). Swiping (or the previous and next buttons) moves between
// them; the card on screen plays its animation and the one that left goes back to its start.
// Today's cards come first (the DailyFeedPlanner decides them from the date), ending with a card that offers to go
// deeper. The feed does not stop there: as the reader nears the end, the next days' cards are added (the next
// Sondag, more people, facts, history and timelines), leaving out anything already shown in this session, so there
// is always more to read.

using System.Collections.ObjectModel;
using System.Globalization;
using System.Runtime.InteropServices;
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
    /// <summary>"Kaart {0}", prepared once.</summary>
    private static readonly CompositeFormat PositionFormat = CompositeFormat.Parse(Strings.Feed_Card);

    /// <summary>"Kaarte {0}–{1}" for an open book, prepared once.</summary>
    private static readonly CompositeFormat SpreadPositionFormat = CompositeFormat.Parse(Strings.Feed_Cards);

    /// <summary>
    /// How many pages ahead there must always be: when fewer cards are left, the next day's cards are added, so
    /// paging never reaches an end.
    /// </summary>
    private const int PagesAhead = 3;

    /// <summary>Decides each day's cards.</summary>
    private readonly DailyFeedPlanner _planner;

    /// <summary>The Catechism's title, shown on its cards.</summary>
    private readonly string _catechismTitle;

    /// <summary>The marked passages.</summary>
    private readonly Bookmarks _bookmarks;

    /// <summary>Everything already shown in this session (except the Catechism), so it is not shown twice.</summary>
    private readonly HashSet<object> _used = [];

    /// <summary>The day whose cards were added last.</summary>
    private DateOnly _lastDay;

    /// <summary>Whether animations are kept to a minimum.</summary>
    private readonly bool _reducedMotion;

    /// <summary>The clock, for today's date when the cards are dealt.</summary>
    private readonly TimeProvider _time;

    /// <summary>Shuffles the order of a day's cards.</summary>
    /// <summary>The studies in Ondersoek, for the cards' Bestudeer button.</summary>
    private readonly StudyCatalog _studies;

    private readonly Random _random;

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
    /// <param name="random">Shuffles the order of a day's cards.</param>
    /// <param name="studies">The studies in Ondersoek, for the cards' Bestudeer button.</param>
    public FeedViewModel(
        DailyFeedPlanner planner,
        CatechismSource catechism,
        FeedContent content,
        TimeProvider time,
        MotionPolicy motion,
        Bookmarks bookmarks,
        Random random,
        StudyCatalog studies)
    {
        ArgumentNullException.ThrowIfNull(planner);
        ArgumentNullException.ThrowIfNull(catechism);
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(motion);
        ArgumentNullException.ThrowIfNull(random);

        _reducedMotion = motion.ReducedMotion;
        _planner = planner;
        _catechismTitle = catechism.Title;
        _bookmarks = bookmarks;
        _time = time;
        _random = random;
        _studies = studies;
        Deal();
    }

    /// <summary>Raised when the end card asks for the search screen.</summary>
    public event EventHandler? SearchRequested;

    /// <summary>Raised when the end card asks for a Sondag in the reader; the argument is the Sondag.</summary>
    public event EventHandler<string>? ReaderRequested;

    /// <summary>Raised when a card's Bestudeer button asks for its study in Ondersoek.</summary>
    public event EventHandler<StudyTarget>? StudyRequested;

    /// <summary>Raised when the end card asks for the Persone gallery.</summary>
    public event EventHandler? PeopleRequested;

    /// <summary>Raised when a person card asks for a full profile; the argument is the person's id.</summary>
    public event EventHandler<string>? PersonRequested;

    /// <summary>Gets today's Sondag, e.g. "Sondag 3".</summary>
    public string Section { get; private set; } = string.Empty;

    /// <summary>Gets today's cards, in order.</summary>
    public ObservableCollection<CardViewModel> Cards { get; } = [];

    /// <summary>Gets the position shown between the buttons, e.g. "2 van 9".</summary>
    public string Position => SelectedIndex < 0
        ? string.Empty
        : RightCard is null
            ? string.Format(CultureInfo.CurrentCulture, PositionFormat, SelectedIndex + 1)
            : string.Format(CultureInfo.CurrentCulture, SpreadPositionFormat, SelectedIndex + 1, SelectedIndex + 2);

    /// <summary>Gets the card on the left of an open book (the current card).</summary>
    public CardViewModel? LeftCard => SelectedIndex >= 0 && SelectedIndex < Cards.Count ? Cards[SelectedIndex] : null;

    /// <summary>Gets the card on the right of an open book, or null when one card shows or this is the last.</summary>
    public CardViewModel? RightCard => PageSize > 1 && SelectedIndex >= 0 && SelectedIndex + 1 < Cards.Count
        ? Cards[SelectedIndex + 1]
        : null;

    /// <summary>
    /// Deal the cards afresh, freshly shuffled, from the first. The app does this when it is opened again after it was
    /// closed: on Android the app itself can stay in memory after its screen is closed, and before this the same
    /// cards came back on reopening (Jan's report, 26 December 2026).
    /// </summary>
    public void Deal()
    {
        SelectedIndex = -1;
        Cards.Clear();
        _used.Clear();
        _lastDay = DateOnly.FromDateTime(_time.GetLocalNow().DateTime);
        DailyPlan plan = _planner.Plan(_lastDay);
        Section = plan.Section;
        OnPropertyChanged(nameof(Section));
        AddDay(plan, plan.IsToday);

        // Today ends with the card that offers to go deeper; the feed carries on after it.
        Cards.Add(new EndCardViewModel(
            plan.Section,
            () => ReaderRequested?.Invoke(this, plan.Section),
            () => PeopleRequested?.Invoke(this, EventArgs.Empty),
            () => SearchRequested?.Invoke(this, EventArgs.Empty)));

        SelectedIndex = 0;
    }

    /// <summary>
    /// Start the cards that arrived and reset the ones that left.
    /// </summary>
    /// <param name="value">The index of the card now on screen (the left one of an open book).</param>
    partial void OnSelectedIndexChanged(int value)
    {
        KeepCardsAhead();
        ShowCards();
    }

    /// <summary>
    /// Add the following days' cards whenever the reader comes within a few pages of the end.
    /// </summary>
    private void KeepCardsAhead()
    {
        while (SelectedIndex >= 0 && Cards.Count - SelectedIndex <= PagesAhead * PageSize)
        {
            _lastDay = _lastDay.AddDays(1);
            // A later day's history card is never "today", even if its date falls on that later day.
            AddDay(_planner.Plan(_lastDay), isToday: false);
        }
    }

    /// <summary>
    /// Add a day's cards, in a shuffled order: every card belongs to the day (its Sondag, its date in the faith
    /// history), but which comes first changes every time the cards are dealt (Jan, 27 December 2026: "shuffle them
    /// but fitting to the day"). The Sondag's questions stay together and in their order, as they are read.
    /// </summary>
    /// <param name="plan">The day's plan.</param>
    /// <param name="isToday">Whether the history card's date is today's date.</param>
    private void AddDay(DailyPlan plan, bool isToday)
    {
        List<List<CardViewModel>> day = [[.. plan.Questions.Select(question =>
            (CardViewModel)new CatechismCardViewModel(
                _catechismTitle, question, _bookmarks, StudyCommandFor(CatechismSource.PackId, question.Section)))]];
        day.AddRange(MakeOthers(plan, isToday).Select(card => new List<CardViewModel> { card }));
        day.RemoveAll(cards => cards.Count == 0);
        _random.Shuffle(CollectionsMarshal.AsSpan(day));
        foreach (CardViewModel card in day.SelectMany(cards => cards))
        {
            Cards.Add(card);
        }
    }

    /// <summary>
    /// The Bestudeer button's command for a passage, when its section can be studied in Ondersoek.
    /// </summary>
    /// <param name="packId">The work's pack id.</param>
    /// <param name="section">The passage's section.</param>
    /// <returns>The command, or null when there is no such study (the button is then hidden).</returns>
    private RelayCommand? StudyCommandFor(string packId, string section)
    {
        return _studies.Find(StudyCatalog.KeyOf(packId, section)) is null
            ? null
            : new RelayCommand(() => StudyRequested?.Invoke(this, new StudyTarget(packId, section)));
    }

    /// <summary>
    /// Make a day's cards other than the Catechism, leaving out what this session has already shown.
    /// </summary>
    /// <param name="plan">The day's plan.</param>
    /// <param name="isToday">Whether the history card's date is today's date.</param>
    /// <returns>The cards, in the planner's order.</returns>
    private List<CardViewModel> MakeOthers(DailyPlan plan, bool isToday)
    {
        List<CardViewModel> cards = [];
        FeedContent content = _planner.Content;
        if (plan.HistoryDay is not null)
        {
            DaySource day = Fresh(plan.HistoryDay, content.Days);
            cards.Add(new HistoryDayCardViewModel(day, isToday && day == plan.HistoryDay));
        }

        PersonSource person = Fresh(plan.Person, _planner.People);
        cards.Add(new PersonCardViewModel(person, id => PersonRequested?.Invoke(this, id)));
        if (plan.FromLibrary is not null)
        {
            // One passage from another work on the shelf; the works take turns from day to day.
            cards.Add(new LibraryCardViewModel(
                plan.FromLibrary,
                _bookmarks,
                StudyCommandFor(plan.FromLibrary.PackId, plan.FromLibrary.Passage.Section)));
        }

        cards.Add(new FactCardViewModel(Fresh(plan.Facts[0], content.Facts)));
        cards.Add(new TimelineCardViewModel(Fresh(plan.Timeline, content.Timelines)));
        cards.Add(new FactCardViewModel(Fresh(plan.Facts[1], content.Facts)));
        if (plan.IncludeMap && _used.Add(content.Map))
        {
            cards.Add(new MapCardViewModel(content.Map));
        }

        foreach (FactSource fact in plan.Facts.Skip(2))
        {
            cards.Add(new FactCardViewModel(Fresh(fact, content.Facts)));
        }

        return cards;
    }

    /// <summary>
    /// Choose what to show: the day's own pick if this session has not shown it yet, otherwise the first one of
    /// the same kind not yet shown. Only when every one has been shown do they all come round again.
    /// </summary>
    /// <typeparam name="T">The kind of content: a fact, a person, a timeline or a history day.</typeparam>
    /// <param name="preferred">The day's own pick.</param>
    /// <param name="all">Everything of that kind.</param>
    /// <returns>The item to show, now marked as shown.</returns>
    private T Fresh<T>(T preferred, IEnumerable<T> all)
        where T : class
    {
        if (_used.Add(preferred))
        {
            return preferred;
        }

        T? unused = all.FirstOrDefault(item => !_used.Contains(item));
        if (unused is not null)
        {
            _used.Add(unused);
            return unused;
        }

        // Everything of this kind has been shown: start the round again with the day's own pick.
        _used.ExceptWith(all);
        _used.Add(preferred);
        return preferred;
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
        // More cards are always added before the end is reached (KeepCardsAhead).
        return SelectedIndex + PageSize < Cards.Count;
    }
}
