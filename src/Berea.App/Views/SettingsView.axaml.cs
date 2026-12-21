// CODE-BEHIND for SettingsView.axaml: loads the XAML, and brings the update card to the middle of the screen when
// the settings ask for it (after "Kyk" on the new-version pop-up). Scrolling is the view's own work, so it is done
// here and not in the view model.
//
// The request is a property that waits (SettingsViewModel.IsUpdateCardWanted), not an event: the first time
// Instellings opens, this view is only created after the pop-up's "Kyk" made the request, so an event would have
// been raised before anyone listened.

using System.ComponentModel;
using Avalonia;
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
        DataContextChanged += (_, _) => Listen(DataContext as SettingsViewModel);

        // A request made before this view existed is answered as soon as the view is on screen and laid out.
        Loaded += (_, _) => ShowUpdateCardIfWanted();
    }

    /// <summary>
    /// Listen to a new view model, and stop listening to the old one.
    /// </summary>
    /// <param name="settings">The new view model, or null.</param>
    private void Listen(SettingsViewModel? settings)
    {
        if (_settings is not null)
        {
            _settings.PropertyChanged -= OnSettingsChanged;
        }

        _settings = settings;
        if (_settings is not null)
        {
            _settings.PropertyChanged += OnSettingsChanged;
        }
    }

    /// <summary>
    /// Answer a request for the update card made while this view is already showing.
    /// </summary>
    /// <param name="sender">The settings view model.</param>
    /// <param name="e">Which property changed.</param>
    private void OnSettingsChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SettingsViewModel.IsUpdateCardWanted))
        {
            ShowUpdateCardIfWanted();
        }
    }

    /// <summary>
    /// If the update card is wanted and this view is on screen, scroll so the card sits in the middle. Posted at
    /// a low priority, so it runs after the screen has been laid out and the card's position is known.
    /// </summary>
    private void ShowUpdateCardIfWanted()
    {
        if (_settings is not { IsUpdateCardWanted: true } || !IsLoaded)
        {
            return;
        }

        Dispatcher.UIThread.Post(
            () =>
            {
                CentreUpdateCard();
                _settings.IsUpdateCardWanted = false;
            },
            DispatcherPriority.Background);
    }

    /// <summary>
    /// Scroll the settings so the update card's middle is at the middle of the visible part of the screen, as far
    /// as the page can scroll.
    /// </summary>
    private void CentreUpdateCard()
    {
        if (Scroller.Content is not Visual page || UpdatesCard.TranslatePoint(default, page) is not { } top)
        {
            return;
        }

        double wanted = top.Y + (UpdatesCard.Bounds.Height / 2) - (Scroller.Viewport.Height / 2);
        double furthest = Math.Max(0, Scroller.Extent.Height - Scroller.Viewport.Height);
        Scroller.Offset = new Vector(Scroller.Offset.X, Math.Clamp(wanted, 0, furthest));
    }
}
