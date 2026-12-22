// CODE-BEHIND for PrivacyView.axaml: only loads the XAML. Everything the view shows comes from its view model.

using Avalonia.Controls;

namespace Berea.App.Views;

/// <summary>
/// The view for the privacy policy.
/// </summary>
public partial class PrivacyView : UserControl
{
    /// <summary>
    /// Create the view and load its XAML.
    /// </summary>
    public PrivacyView()
    {
        InitializeComponent();
    }
}
