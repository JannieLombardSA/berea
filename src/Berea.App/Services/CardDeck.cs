// CARD DECK: shuffles the feed's cards like a deck. Each time cards are drawn they come in a new, random order, but
// no card comes round again until every card of its kind has been shown (a "shuffle bag"), and while a season of the
// church year is on, that season's cards are drawn first (Feed/seasons.json, SeasonCalendar). What has been shown in
// the current round is kept in the settings file on the device, so it carries over from one opening to the next;
// nothing leaves the device.
using Berea.App.Feed;
using Berea.Core.Settings;

namespace Berea.App.Services;

/// <summary>
/// One kind of feed card, for the deck.
/// </summary>
/// <typeparam name="T">The kind of card.</typeparam>
/// <param name="Name">The kind's name, e.g. <c>fact</c>; with a card's own name it makes the card's key, e.g.
/// <c>fact:luther-reis-worms</c>, as Feed/seasons.json and the settings file use it.</param>
/// <param name="Cards">Every card of the kind.</param>
/// <param name="CardName">A card's lasting name, e.g. a fact's id.</param>
public sealed record CardKind<T>(string Name, IReadOnlyList<T> Cards, Func<T, string> CardName)
{
    /// <summary>
    /// A card's key: the kind's name and the card's own name.
    /// </summary>
    /// <param name="card">The card.</param>
    /// <returns>The key, e.g. <c>fact:luther-reis-worms</c>.</returns>
    public string KeyOf(T card) => Name + ":" + CardName(card);
}

/// <summary>
/// Draws feed cards in a shuffled order without repeats.
/// </summary>
public sealed class CardDeck
{
    /// <summary>Where the cards already shown are remembered.</summary>
    private readonly SettingsStore _settings;

    /// <summary>The cards of each season, by season name.</summary>
    private readonly IReadOnlyDictionary<string, IReadOnlyList<string>> _seasons;

    /// <summary>The source of the shuffle; a seeded one in tests.</summary>
    private readonly Random _random;

    /// <summary>
    /// Create the deck.
    /// </summary>
    /// <param name="settings">Where the cards already shown are remembered.</param>
    /// <param name="seasons">Which cards belong to which season.</param>
    /// <param name="random">The source of the shuffle.</param>
    public CardDeck(SettingsStore settings, SeasonsFile seasons, Random random)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(seasons);
        ArgumentNullException.ThrowIfNull(random);
        _settings = settings;
        _seasons = seasons.Seasons;
        _random = random;
    }

    /// <summary>
    /// Draw cards of one kind: first the season's cards not yet shown, then the rest not yet shown, each group in a
    /// random order. When too few are left, a new round starts with every card, leaving out the ones just drawn.
    /// </summary>
    /// <typeparam name="T">The kind of card.</typeparam>
    /// <param name="kind">The kind of card and all its cards.</param>
    /// <param name="count">How many to draw.</param>
    /// <param name="day">The date, for the season.</param>
    /// <returns>The cards drawn; fewer than asked only when there are fewer cards altogether.</returns>
    public IReadOnlyList<T> Draw<T>(CardKind<T> kind, int count, DateOnly day)
    {
        ArgumentNullException.ThrowIfNull(kind);
        AppSettings settings = _settings.Load();
        HashSet<string> seen = [.. settings.CardsSeen?.GetValueOrDefault(kind.Name) ?? []];
        HashSet<string> inSeason =
            [.. SeasonCalendar.SeasonsOn(day).SelectMany(season => _seasons.GetValueOrDefault(season) ?? [])];
        List<T> unseen = [.. kind.Cards.Where(card => !seen.Contains(kind.KeyOf(card)))];

        List<T> drawn =
            [.. Shuffled(unseen.Where(card => inSeason.Contains(kind.KeyOf(card))))
                .Concat(Shuffled(unseen.Where(card => !inSeason.Contains(kind.KeyOf(card)))))
                .Take(count)];

        if (drawn.Count < count)
        {
            // Every card of the kind has been shown: a new round starts. Only the cards drawn now count as seen in it.
            seen.Clear();
            HashSet<string> already = [.. drawn.Select(kind.KeyOf)];
            IEnumerable<T> rest = kind.Cards.Where(card => !already.Contains(kind.KeyOf(card)));
            drawn.AddRange(Shuffled(rest).Take(count - drawn.Count));
        }

        seen.UnionWith(drawn.Select(kind.KeyOf));
        Dictionary<string, IReadOnlyList<string>> all = settings.CardsSeen is null ? [] : new(settings.CardsSeen);
        all[kind.Name] = [.. seen];
        _settings.Save(settings with { CardsSeen = all });
        return drawn;
    }

    /// <summary>
    /// Put cards in a random order (the Fisher–Yates shuffle, through Random.Shuffle).
    /// </summary>
    /// <typeparam name="T">The kind of card.</typeparam>
    /// <param name="cards">The cards.</param>
    /// <returns>The same cards in a random order.</returns>
    private T[] Shuffled<T>(IEnumerable<T> cards)
    {
        T[] order = [.. cards];
        _random.Shuffle(order);
        return order;
    }
}
