// CATECHISM CARD: one question and answer of the day's Sondag. The question appears first, then the answer; the
// English source, the Scripture references and any note come with it (PassageViewModel).

using Berea.App.Services;
using Berea.Core.Packs;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Berea.App.ViewModels;

/// <summary>
/// A card with one question and answer.
/// </summary>
public sealed partial class CatechismCardViewModel : CardViewModel
{
    /// <summary>
    /// Gets or sets a value indicating whether the question and answer are shown. The style file animates them in
    /// when this becomes true (class 'revealed').
    /// </summary>
    [ObservableProperty]
    private bool _isRevealed;

    /// <summary>
    /// Create the card.
    /// </summary>
    /// <param name="workTitle">The work's title.</param>
    /// <param name="passage">The question and answer.</param>
    /// <param name="bookmarks">The marked passages.</param>
    /// <param name="study">Opens the passage's study in Ondersoek; null where there is none.</param>
    public CatechismCardViewModel(string workTitle, Passage passage, Bookmarks bookmarks, IRelayCommand? study = null)
    {
        Passage = new PassageViewModel(CatechismSource.PackId, workTitle, passage, bookmarks) { StudyCommand = study };
    }

    /// <summary>Gets the question and answer as shown.</summary>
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
