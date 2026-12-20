// CODE-BEHIND for SettingsView.axaml: only loads the XAML. Everything the view shows comes from its view model.

using Avalonia.Controls;

namespace Berea.App.Views;

/// <summary>
/// The view for the settings screen.
/// </summary>
public partial class SettingsView : UserControl
{
    /// <summary>
    /// Create the view and load its XAML.
    /// </summary>
    public SettingsView()
    {
        InitializeComponent();
    }
}
