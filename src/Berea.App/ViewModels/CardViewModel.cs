// CARD VIEW MODEL: what every card in the feed has in common. A card plays its animation when it becomes the
// card on screen, and goes back to its starting state when it is swiped away, so it plays again next time.

using CommunityToolkit.Mvvm.ComponentModel;

namespace Berea.App.ViewModels;

/// <summary>
/// The base class of every feed card.
/// </summary>
public abstract partial class CardViewModel : ViewModelBase
{
    /// <summary>
    /// Gets or sets a value indicating whether the card is the one on screen.
    /// </summary>
    [ObservableProperty]
    private bool _isActive;

    /// <summary>
    /// Gets a value indicating whether motion is kept to a minimum; set once by the feed.
    /// </summary>
    public bool ReducedMotion { get; private set; }

    /// <summary>
    /// Make this the card on screen and play its animation.
    /// </summary>
    /// <param name="reducedMotion">True to show the card in its final state at once, without animation.</param>
    public void Activate(bool reducedMotion)
    {
        ReducedMotion = reducedMotion;
        IsActive = true;
        OnActivated();
    }

    /// <summary>
    /// The card has left the screen: stop anything still playing and go back to the starting state.
    /// </summary>
    public void Deactivate()
    {
        IsActive = false;
        OnDeactivated();
    }

    /// <summary>
    /// Start the card's own animation. Called after <see cref="IsActive"/> becomes true.
    /// </summary>
    protected abstract void OnActivated();

    /// <summary>
    /// Stop the card's own animation and reset it. Called after <see cref="IsActive"/> becomes false.
    /// </summary>
    protected abstract void OnDeactivated();
}
