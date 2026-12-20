// CODE-BEHIND for LibraryView.axaml: only loads the XAML. Everything the view shows comes from its view model.

using Avalonia.Controls;

namespace Berea.App.Views;

/// <summary>
/// The view for the Biblioteek.
/// </summary>
public partial class LibraryView : UserControl
{
    /// <summary>
    /// Create the view and load its XAML.
    /// </summary>
    public LibraryView()
    {
        InitializeComponent();
    }
}
