// CODE-BEHIND for FactCardView.axaml: only loads the XAML. Everything the view shows comes from its view model.

using Avalonia.Controls;

namespace Berea.App.Views;

/// <summary>
/// The view for the fact card.
/// </summary>
public partial class FactCardView : UserControl
{
    /// <summary>
    /// Create the view and load its XAML.
    /// </summary>
    public FactCardView()
    {
        InitializeComponent();
    }
}
