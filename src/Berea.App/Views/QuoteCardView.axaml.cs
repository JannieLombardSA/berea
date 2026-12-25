// CODE-BEHIND for QuoteCardView.axaml: only loads the XAML. Everything the view shows comes from its view model.

using Avalonia.Controls;

namespace Berea.App.Views;

/// <summary>
/// Chosen sentences as a card of their own.
/// </summary>
public partial class QuoteCardView : UserControl
{
    /// <summary>
    /// Create the view and load its XAML.
    /// </summary>
    public QuoteCardView()
    {
        InitializeComponent();
    }
}
