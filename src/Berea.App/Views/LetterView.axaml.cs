// CODE-BEHIND for LetterView.axaml: only loads the XAML. Everything the view shows comes from its view model.

using Avalonia.Controls;

namespace Berea.App.Views;

/// <summary>
/// One passage of a scroll as an old letter.
/// </summary>
public partial class LetterView : UserControl
{
    /// <summary>
    /// Create the view and load its XAML.
    /// </summary>
    public LetterView()
    {
        InitializeComponent();
    }
}
