// LIBRARY CARD: each day, one passage from a work on the shelf other than the Catechism (the Canons of Dort, Calvin,
// Burgon, Luther, Zwingli, the Gelofte), so the feed reads from the whole library and not from the Catechism alone.
// DailyFeedPlanner chooses which; it is the same card layout as the Catechism's, under the heading "Uit die
// Biblioteek".

using Berea.App.Services;
using Berea.Core.Packs;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Berea.App.ViewModels;

/// <summary>
/// A card with one passage from another work in the library.
/// </summary>
public sealed partial class LibraryCardViewModel : CardViewModel
{
    /// <summary>
    /// Gets or sets a value indicating whether the passage is shown. The style file animates it in when this becomes
    /// true (class 'revealed'), as on the Catechism's cards.
    /// </summary>
    [ObservableProperty]
    private bool _isRevealed;

    /// <summary>
    /// Create the card.
    /// </summary>
    /// <param name="pick">The work and the passage chosen for the day.</param>
    /// <param name="bookmarks">The marked passages.</param>
    /// <param name="study">Opens the passage's study in Ondersoek; null where there is none.</param>
    public LibraryCardViewModel(LibraryPick pick, Bookmarks bookmarks, IRelayCommand? study = null)
    {
        ArgumentNullException.ThrowIfNull(pick);
        Passage = new PassageViewModel(pick.PackId, pick.WorkTitle, pick.Passage, bookmarks) { StudyCommand = study };
    }

    /// <summary>Gets the passage as shown.</summary>
    public PassageViewModel Passage { get; }

    /// <inheritdoc />
    protected override void OnActivated()
    {
        IsRevealed = true;
    }

    /// <inheritdoc />
    protected override void OnDeactivated()
    {
        IsRevealed = false;
    }
}
