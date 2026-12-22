// CODE-BEHIND for CreditsView.axaml: only loads the XAML. Everything the view shows comes from its view model.

using Avalonia.Controls;

namespace Berea.App.Views;

/// <summary>
/// The view for the Erkennings page.
/// </summary>
public partial class CreditsView : UserControl
{
    /// <summary>
    /// Create the view and load its XAML.
    /// </summary>
    public CreditsView()
    {
        InitializeComponent();
    }
}
