// CODE-BEHIND for SearchView.axaml: only loads the XAML. Everything the view shows comes from its view model.

using Avalonia.Controls;

namespace Berea.App.Views;

/// <summary>
/// The view for the search screen.
/// </summary>
public partial class SearchView : UserControl
{
    /// <summary>
    /// Create the view and load its XAML.
    /// </summary>
    public SearchView()
    {
        InitializeComponent();
    }
}
