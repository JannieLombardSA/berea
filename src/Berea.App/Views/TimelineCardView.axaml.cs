// CODE-BEHIND for TimelineCardView.axaml: only loads the XAML. Everything the view shows comes from its view model.

using Avalonia.Controls;

namespace Berea.App.Views;

/// <summary>
/// The view for a timeline card.
/// </summary>
public partial class TimelineCardView : UserControl
{
    /// <summary>
    /// Create the view and load its XAML.
    /// </summary>
    public TimelineCardView()
    {
        InitializeComponent();
    }
}
