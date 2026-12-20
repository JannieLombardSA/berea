// CODE-BEHIND for FeedView.axaml: only loads the XAML. Everything the view shows comes from its view model.

using Avalonia.Controls;

namespace Berea.App.Views;

/// <summary>
/// The view for the card feed.
/// </summary>
public partial class FeedView : UserControl
{
    /// <summary>
    /// Create the view and load its XAML.
    /// </summary>
    public FeedView()
    {
        InitializeComponent();
    }
}
