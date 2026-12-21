// CODE-BEHIND for SettingsView.axaml: loads the XAML, and brings the update card into view when the settings ask
// for it (after "Kyk" on the new-version pop-up). Scrolling is the view's own work, so it is done here and not in
// the view model.

using Avalonia.Controls;
using Avalonia.Threading;
using Berea.App.ViewModels;

namespace Berea.App.Views;

/// <summary>
/// The settings screen.
/// </summary>
public partial class SettingsView : UserControl
{
    /// <summary>The view model this view listens to, so it can stop listening when it changes.</summary>
    private SettingsViewModel? _settings;

    /// <summary>
    /// Load the view.
    /// </summary>
    public SettingsView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) =>
        {
            if (_settings is not null)
            {
                _settings.FocusUpdatesRequested -= OnFocusUpdates;
            }

            _settings = DataContext as SettingsViewModel;
            if (_settings is not null)
            {
                _settings.FocusUpdatesRequested += OnFocusUpdates;
            }
        };
    }

    /// <summary>
    /// Bring the update card into view. Posted, so it runs after the screen has been laid out when it has only
    /// just been opened.
    /// </summary>
    /// <param name="sender">The settings view model.</param>
    /// <param name="e">Nothing.</param>
    private void OnFocusUpdates(object? sender, EventArgs e)
    {
        Dispatcher.UIThread.Post(() => UpdatesCard.BringIntoView(), DispatcherPriority.Background);
    }
}
