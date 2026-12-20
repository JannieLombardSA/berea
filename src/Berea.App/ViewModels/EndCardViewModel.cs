// END CARD: the last card of the day's feed. The feed has a natural end: no streaks, no counters, no pressure
// (docs/STANDARD.md, section 8).

using CommunityToolkit.Mvvm.Input;

namespace Berea.App.ViewModels;

/// <summary>
/// The card that ends the day's feed.
/// </summary>
/// <param name="openSearch">Opens the search screen; supplied by the shell.</param>
public sealed partial class EndCardViewModel(Action openSearch) : CardViewModel
{
    /// <summary>
    /// Go to the search screen.
    /// </summary>
    [RelayCommand]
    private void OpenSearch()
    {
        openSearch();
    }

    /// <summary>
    /// Nothing animates on the end card.
    /// </summary>
    protected override void OnActivated()
    {
    }

    /// <summary>
    /// Nothing to reset on the end card.
    /// </summary>
    protected override void OnDeactivated()
    {
    }
}
