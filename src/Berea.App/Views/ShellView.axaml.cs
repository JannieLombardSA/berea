// CODE-BEHIND for ShellView.axaml: only loads the XAML. Everything the view shows comes from its view model.

using Avalonia.Controls;

namespace Berea.App.Views;

/// <summary>
/// The view for the shell.
/// </summary>
public partial class ShellView : UserControl
{
    /// <summary>
    /// Create the view and load its XAML.
    /// </summary>
    public ShellView()
    {
        InitializeComponent();
    }
}
