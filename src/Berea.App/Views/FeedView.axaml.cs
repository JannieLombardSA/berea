// CODE-BEHIND for FeedView.axaml: loads the XAML, and tells the view model how many cards the layout shows at once.
// Which layout shows is decided by the style file's container queries (by the window's width); this file only
// watches whether the open book ('spread') is the one showing, so the width rules live in one place.

using Avalonia;
using Avalonia.Controls;
using Berea.App.ViewModels;

namespace Berea.App.Views;

/// <summary>
/// The view for the card feed.
/// </summary>
public partial class FeedView : UserControl
{
    /// <summary>Cards on screen when the open book shows.</summary>
    private const int SpreadPageSize = 2;

    /// <summary>
    /// Create the view and load its XAML.
    /// </summary>
    public FeedView()
    {
        InitializeComponent();
        Spread.PropertyChanged += OnSpreadPropertyChanged;
        DataContextChanged += (_, _) => UpdatePageSize();
    }

    /// <summary>
    /// Follow the open book showing or hiding as the window is resized.
    /// </summary>
    /// <param name="sender">The open book's grid.</param>
    /// <param name="e">Which property changed.</param>
    private void OnSpreadPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == IsVisibleProperty)
        {
            UpdatePageSize();
        }
    }

    /// <summary>
    /// Tell the view model whether one card or two show at once.
    /// </summary>
    private void UpdatePageSize()
    {
        if (DataContext is FeedViewModel feed)
        {
            feed.PageSize = Spread.IsVisible ? SpreadPageSize : 1;
        }
    }
}
