// CODE-BEHIND for LibraryCardView.axaml: only loads the XAML. Everything the view shows comes from its view model.

using Avalonia.Controls;

namespace Berea.App.Views;

/// <summary>
/// The view for a card from the library.
/// </summary>
public partial class LibraryCardView : UserControl
{
    /// <summary>
    /// Create the view and load its XAML.
    /// </summary>
    public LibraryCardView()
    {
        InitializeComponent();
    }
}
