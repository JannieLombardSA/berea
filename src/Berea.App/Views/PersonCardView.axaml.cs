// CODE-BEHIND for PersonCardView.axaml: only loads the XAML. Everything the view shows comes from its view model.

using Avalonia.Controls;

namespace Berea.App.Views;

/// <summary>
/// The view for the person card.
/// </summary>
public partial class PersonCardView : UserControl
{
    /// <summary>
    /// Create the view and load its XAML.
    /// </summary>
    public PersonCardView()
    {
        InitializeComponent();
    }
}
