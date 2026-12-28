// CODE-BEHIND for StudyView.axaml: only loads the XAML. Everything the view shows comes from its view model.

using Avalonia.Controls;

namespace Berea.App.Views;

/// <summary>
/// The view for <see cref="ViewModels.StudyViewModel"/>.
/// </summary>
public partial class StudyView : UserControl
{
    /// <summary>
    /// Load the view.
    /// </summary>
    public StudyView()
    {
        InitializeComponent();
    }
}
