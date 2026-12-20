// CODE-BEHIND for FeedbackView.axaml: only loads the XAML. Everything the view shows comes from its view model.

using Avalonia.Controls;

namespace Berea.App.Views;

/// <summary>
/// The feedback screen, for problem reports and suggestions alike.
/// </summary>
public partial class FeedbackView : UserControl
{
    /// <summary>
    /// Create the view and load its XAML.
    /// </summary>
    public FeedbackView()
    {
        InitializeComponent();
    }
}
