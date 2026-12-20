// VIEW MODEL BASE: the parent of every view model. CommunityToolkit.Mvvm's ObservableObject tells the screen
// whenever a property changes, so views never have to be updated by hand.

using CommunityToolkit.Mvvm.ComponentModel;

namespace Berea.App.ViewModels;

/// <summary>
/// The base class of all Berea view models.
/// </summary>
public abstract class ViewModelBase : ObservableObject
{
}
