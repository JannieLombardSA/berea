// CODE-BEHIND for StudyUnitView.axaml: only loads the XAML. Everything the view shows comes from its view model.

using Avalonia.Controls;

namespace Berea.App.Views;

/// <summary>
/// The view for <see cref="ViewModels.StudyUnitViewModel"/>.
/// </summary>
public partial class StudyUnitView : UserControl
{
    /// <summary>
    /// Load the view.
    /// </summary>
    public StudyUnitView()
    {
        InitializeComponent();
    }
}
