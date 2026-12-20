// CODE-BEHIND for CatechismCardView.axaml: only loads the XAML. Everything the view shows comes from its view model.

using Avalonia.Controls;

namespace Berea.App.Views;

/// <summary>
/// The view for a catechism card.
/// </summary>
public partial class CatechismCardView : UserControl
{
    /// <summary>
    /// Create the view and load its XAML.
    /// </summary>
    public CatechismCardView()
    {
        InitializeComponent();
    }
}
