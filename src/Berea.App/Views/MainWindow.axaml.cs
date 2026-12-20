// CODE-BEHIND for MainWindow.axaml: only loads the XAML. Everything the view shows comes from its view model.

using Avalonia.Controls;

namespace Berea.App.Views;

/// <summary>
/// The view for the desktop window.
/// </summary>
public partial class MainWindow : Window
{
    /// <summary>
    /// Create the view and load its XAML.
    /// </summary>
    public MainWindow()
    {
        InitializeComponent();
    }
}
