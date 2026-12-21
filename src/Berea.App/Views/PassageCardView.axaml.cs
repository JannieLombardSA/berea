// CODE-BEHIND for PassageCardView.axaml: only loads the XAML. Everything the view shows comes from its view model.

using Avalonia.Controls;

namespace Berea.App.Views;

/// <summary>
/// The view for one person's profile.
/// </summary>
public partial class PassageCardView : UserControl
{
    /// <summary>
    /// Create the view and load its XAML.
    /// </summary>
    public PassageCardView()
    {
        InitializeComponent();
    }
}
