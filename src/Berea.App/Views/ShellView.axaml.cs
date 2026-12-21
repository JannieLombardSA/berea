// CODE-BEHIND for ShellView.axaml: loads the XAML, and passes the phone's back button or gesture to the shell, so
// back moves back inside Berea instead of closing it. Listening to the window is the view's work, so it is here.
//
// On a phone it also asks for the whole screen: the status and navigation bars hidden and Berea drawn edge to edge,
// through Avalonia's own insets manager. Hiding the bars only in the Android activity left Avalonia keeping room
// for them, which showed as an empty white band at the top. Only a camera cut-out, if the phone has one, is kept
// clear, in the page's own parchment colour. On the desktop there is no insets manager and nothing changes.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Platform;
using Avalonia.Interactivity;
using Berea.App.ViewModels;

namespace Berea.App.Views;

/// <summary>
/// The view for the shell.
/// </summary>
public partial class ShellView : UserControl
{
    /// <summary>The window (or phone screen) this view is shown in, while it is shown.</summary>
    private TopLevel? _topLevel;

    /// <summary>
    /// Create the view and load its XAML.
    /// </summary>
    public ShellView()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Start listening for back once the view is on screen.
    /// </summary>
    /// <param name="e">The attach event.</param>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _topLevel = TopLevel.GetTopLevel(this);
        if (_topLevel is not null)
        {
            _topLevel.BackRequested += OnBackRequested;
        }

        if (_topLevel?.InsetsManager is { } insets)
        {
            insets.DisplayEdgeToEdgePreference = true;
            insets.IsSystemBarVisible = false;
            insets.SafeAreaChanged += OnSafeAreaChanged;
            Padding = insets.SafeAreaPadding;
        }
    }

    /// <summary>
    /// Stop listening when the view leaves the screen.
    /// </summary>
    /// <param name="e">The detach event.</param>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (_topLevel is not null)
        {
            _topLevel.BackRequested -= OnBackRequested;
            if (_topLevel.InsetsManager is { } insets)
            {
                insets.SafeAreaChanged -= OnSafeAreaChanged;
            }

            _topLevel = null;
        }

        base.OnDetachedFromVisualTree(e);
    }

    /// <summary>
    /// Keep the page clear of what the phone still covers (a camera cut-out) when that changes, e.g. on turning.
    /// </summary>
    /// <param name="sender">The insets manager.</param>
    /// <param name="e">The new safe area.</param>
    private void OnSafeAreaChanged(object? sender, SafeAreaChangedArgs e)
    {
        Padding = e.SafeAreaPadding;
    }

    /// <summary>
    /// Go back inside Berea; only when there is nothing left to go back to is back left to the phone.
    /// </summary>
    /// <param name="sender">The window.</param>
    /// <param name="e">The back event; marked handled when Berea went back.</param>
    private void OnBackRequested(object? sender, RoutedEventArgs e)
    {
        if (DataContext is ShellViewModel shell)
        {
            e.Handled = shell.GoBack();
        }
    }
}
