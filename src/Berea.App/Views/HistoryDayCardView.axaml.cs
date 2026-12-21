// CODE-BEHIND for HistoryDayCardView.axaml: only loads the XAML. Everything the view shows comes from its view model.

using Avalonia.Controls;

namespace Berea.App.Views;

/// <summary>
/// The view for the history day card.
/// </summary>
public partial class HistoryDayCardView : UserControl
{
    /// <summary>
    /// Create the view and load its XAML.
    /// </summary>
    public HistoryDayCardView()
    {
        InitializeComponent();
    }
}
