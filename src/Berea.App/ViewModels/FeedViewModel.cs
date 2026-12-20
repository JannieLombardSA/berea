// FEED: the day's cards, one per page. Swiping (or the previous and next buttons) moves between them; the card on
// screen plays its animation and the one that left goes back to its start.

using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using Berea.App.Feed;
using Berea.App.Resources;
using Berea.App.Services;
using Berea.Core.Packs;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Berea.App.ViewModels;

/// <summary>
/// The card feed.
/// </summary>
public sealed partial class FeedViewModel : ViewModelBase
{
    /// <summary>
    /// The words-file pattern for the card position, e.g. "{0} van {1}", read once.
    /// </summary>
    private static readonly CompositeFormat PositionFormat = CompositeFormat.Parse(Strings.Feed_Position);

    /// <summary>
    /// The index of the card on screen, counted from 0.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Position))]
    [NotifyCanExecuteChangedFor(nameof(PreviousCommand), nameof(NextCommand))]
    private int _selectedIndex = -1;

    /// <summary>
    /// Whether animations are kept to a minimum.
    /// </summary>
    private readonly bool _reducedMotion;

    /// <summary>
    /// Build the feed from the feed file and the installed packs.
    /// </summary>
    /// <param name="feedLoader">Reads the feed file.</param>
    /// <param name="library">The installed packs, for catechism cards.</param>
    /// <param name="motion">Whether animations should play.</param>
    public FeedViewModel(FeedLoader feedLoader, PackLibrary library, MotionPolicy motion)
    {
        ArgumentNullException.ThrowIfNull(feedLoader);
        ArgumentNullException.ThrowIfNull(library);
        ArgumentNullException.ThrowIfNull(motion);

        _reducedMotion = motion.ReducedMotion;
        foreach (CardSource source in feedLoader.Load().Cards)
        {
            CardViewModel? card = CreateCard(source, library);
            if (card is not null)
            {
                Cards.Add(card);
            }
        }

        SelectedIndex = Cards.Count > 0 ? 0 : -1;
    }

    /// <summary>
    /// Raised when the end card's search button is pressed; the shell then opens the search screen.
    /// </summary>
    public event EventHandler? SearchRequested;

    /// <summary>Gets the day's cards in order; the last is the end card.</summary>
    public ObservableCollection<CardViewModel> Cards { get; } = [];

    /// <summary>Gets the position shown under the cards, e.g. "2 van 4".</summary>
    public string Position => SelectedIndex < 0
        ? string.Empty
        : string.Format(CultureInfo.CurrentCulture, PositionFormat, SelectedIndex + 1, Cards.Count);

    /// <summary>
    /// Deactivate the card that left the screen and activate the one that arrived.
    /// </summary>
    /// <param name="oldValue">The index of the card that left; -1 at the start.</param>
    /// <param name="newValue">The index of the card now on screen.</param>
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

    /// <summary>
    /// Go back one card.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanGoPrevious))]
    private void Previous()
    {
        SelectedIndex--;
    }

    /// <summary>
    /// Go forward one card.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanGoNext))]
    private void Next()
    {
        SelectedIndex++;
    }

    /// <summary>
    /// Say whether there is a card before this one.
    /// </summary>
    /// <returns>True unless the first card is on screen.</returns>
    private bool CanGoPrevious()
    {
        return SelectedIndex > 0;
    }

    /// <summary>
    /// Say whether there is a card after this one.
    /// </summary>
    /// <returns>True unless the last card is on screen.</returns>
    private bool CanGoNext()
    {
        return SelectedIndex < Cards.Count - 1;
    }

    /// <summary>
    /// Create the view model for one card in the feed file.
    /// </summary>
    /// <param name="source">The card's entry in the feed file.</param>
    /// <param name="library">The installed packs.</param>
    /// <returns>The card, or null when it cannot be shown (an unknown kind, or a pack that is not installed).</returns>
    private CardViewModel? CreateCard(CardSource source, PackLibrary library)
    {
        switch (source.Kind)
        {
            case "catechism":
                ContentPack? pack = library.Packs.FirstOrDefault(p => p.Id == source.PackId);
                Passage? passage = pack?.ReadPassages().FirstOrDefault(p => p.Number == source.Number);
                return pack is null || passage is null ? null : new CatechismCardViewModel(pack.TitleAf, passage);
            case "map":
                return new MapCardViewModel(source);
            case "timeline":
                return new TimelineCardViewModel(source);
            case "end":
                return new EndCardViewModel(() => SearchRequested?.Invoke(this, EventArgs.Empty));
            default:
                // A card kind from a newer feed file: leave it out rather than show an empty card.
                return null;
        }
    }
}
