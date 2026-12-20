// CODE-BEHIND for PeopleView.axaml: only loads the XAML. Everything the view shows comes from its view model.

using Avalonia.Controls;

namespace Berea.App.Views;

/// <summary>
/// The view for the Persone gallery.
/// </summary>
public partial class PeopleView : UserControl
{
    /// <summary>
    /// Create the view and load its XAML.
    /// </summary>
    public PeopleView()
    {
        InitializeComponent();
    }
}
