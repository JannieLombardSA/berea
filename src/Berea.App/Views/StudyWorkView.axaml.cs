// CODE-BEHIND for StudyWorkView.axaml: only loads the XAML. Everything the view shows comes from its view model.

using Avalonia.Controls;

namespace Berea.App.Views;

/// <summary>
/// The view for <see cref="ViewModels.StudyWorkViewModel"/>.
/// </summary>
public partial class StudyWorkView : UserControl
{
    /// <summary>
    /// Load the view.
    /// </summary>
    public StudyWorkView()
    {
        InitializeComponent();
    }
}
