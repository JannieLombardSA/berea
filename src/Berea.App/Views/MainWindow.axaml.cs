// CODE-BEHIND for MainWindow.axaml: loads the XAML and sizes the window to the screen it opens on. Sizing is the
// window's own business (not the view model's), so it stays here.

using Avalonia.Controls;
using Avalonia.Platform;

namespace Berea.App.Views;

/// <summary>
/// The view for the desktop window.
/// </summary>
public partial class MainWindow : Window
{
    /// <summary>The share of the screen's free width the window opens at.</summary>
    private const double OpeningWidthShare = 0.75;

    /// <summary>The share of the screen's free height the window opens at.</summary>
    private const double OpeningHeightShare = 0.85;

    /// <summary>
    /// Create the view, load its XAML and fit it to the screen.
    /// </summary>
    public MainWindow()
    {
        InitializeComponent();
        FitToScreen(Screens.Primary);
    }

    /// <summary>
    /// Open at a share of the screen's free area (without the panel or taskbar), whatever the screen's size, so a
    /// laptop and a large monitor both get a sensible window. Without a screen (tests) the defaults stay.
    /// </summary>
    /// <param name="screen">The screen the window opens on; may be null.</param>
    private void FitToScreen(Screen? screen)
    {
        if (screen is null)
        {
            return;
        }

        // The working area is in physical pixels; the window's size is in device-independent pixels.
        double scaling = screen.Scaling;
        Width = Math.Max(MinWidth, screen.WorkingArea.Width / scaling * OpeningWidthShare);
        Height = Math.Max(MinHeight, screen.WorkingArea.Height / scaling * OpeningHeightShare);
    }
}
