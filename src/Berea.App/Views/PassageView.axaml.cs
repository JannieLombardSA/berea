// CODE-BEHIND for PassageView.axaml: only loads the XAML. Everything the view shows comes from its view model.

using Avalonia.Controls;

namespace Berea.App.Views;

/// <summary>
/// The view for one question and answer.
/// </summary>
public partial class PassageView : UserControl
{
    /// <summary>
    /// Create the view and load its XAML.
    /// </summary>
    public PassageView()
    {
        InitializeComponent();
    }
}
