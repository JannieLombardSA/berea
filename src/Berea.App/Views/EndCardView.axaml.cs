// CODE-BEHIND for EndCardView.axaml: only loads the XAML. Everything the view shows comes from its view model.

using Avalonia.Controls;

namespace Berea.App.Views;

/// <summary>
/// The view for the end card.
/// </summary>
public partial class EndCardView : UserControl
{
    /// <summary>
    /// Create the view and load its XAML.
    /// </summary>
    public EndCardView()
    {
        InitializeComponent();
    }
}
