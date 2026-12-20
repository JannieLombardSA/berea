// CODE-BEHIND for MapCardView.axaml: only loads the XAML. Everything the view shows comes from its view model.

using Avalonia.Controls;

namespace Berea.App.Views;

/// <summary>
/// The view for a map card.
/// </summary>
public partial class MapCardView : UserControl
{
    /// <summary>
    /// Create the view and load its XAML.
    /// </summary>
    public MapCardView()
    {
        InitializeComponent();
    }
}
