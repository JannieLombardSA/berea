// CODE-BEHIND for ShellView.axaml: loads the XAML, and passes the phone's back button or gesture to the shell, so
// back moves back inside Berea instead of closing it. Listening to the window is the view's work, so it is here.
//
// On a phone it also asks for the whole screen: the status and navigation bars hidden and Berea drawn edge to edge,
// through Avalonia's own insets manager. Avalonia's "safe area" is not used: it also counts the hidden bars and
// left a large empty band at the top. Only a camera cut-out is kept clear, measured by the platform (the shell's
// CutoutTop). On the desktop there is no insets manager and nothing changes.
//
// It also works the bar for chosen sentences (ViewModels/TextSelection): copying them, sharing them as words or as a
// card, which only a view can do (the clipboard, drawing a picture); and a tap anywhere beside the text and the bar
// lets the chosen sentences go, as in other reading apps.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using Berea.App.Controls;
using Berea.App.Resources;
using Berea.App.ViewModels;

namespace Berea.App.Views;

/// <summary>
/// The view for the shell.
/// </summary>
public partial class ShellView : UserControl
{
    /// <summary>
    /// How wide a card of chosen words is drawn, in logical pixels: a phone's card, so the words read as on screen.
    /// </summary>
    private const double QuoteCardWidth = 420;

    /// <summary>How far a finger may drift, in device-independent pixels, and still be a tap.</summary>
    private const double TapTolerance = 10;

    /// <summary>The window (or phone screen) this view is shown in, while it is shown.</summary>
    private TopLevel? _topLevel;

    /// <summary>Where the last press began, to tell a tap from a scroll.</summary>
    private Point _pressPoint;

    /// <summary>
    /// Create the view and load its XAML, and watch for taps beside the chosen text.
    /// </summary>
    public ShellView()
    {
        InitializeComponent();
        AddHandler(PointerPressedEvent, OnAnyPressed, RoutingStrategies.Tunnel, handledEventsToo: true);
        AddHandler(PointerReleasedEvent, OnAnyReleased, RoutingStrategies.Bubble);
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
            _topLevel = null;
        }

        base.OnDetachedFromVisualTree(e);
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

    /// <summary>
    /// Remember where any press begins.
    /// </summary>
    /// <param name="sender">This view.</param>
    /// <param name="e">The press.</param>
    private void OnAnyPressed(object? sender, PointerPressedEventArgs e)
    {
        _pressPoint = e.GetPosition(this);
    }

    /// <summary>
    /// A tap that nothing else took (not on chosen text, a button or the bar) lets the chosen sentences go.
    /// </summary>
    /// <param name="sender">This view.</param>
    /// <param name="e">The lift.</param>
    private void OnAnyReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (DataContext is not ShellViewModel { Selection.HasSelection: true } shell)
        {
            return;
        }

        Vector moved = e.GetPosition(this) - _pressPoint;
        bool tap = Math.Abs(moved.X) <= TapTolerance && Math.Abs(moved.Y) <= TapTolerance;
        bool onBar = e.Source is Visual source && (source == SelectionBar || SelectionBar.IsVisualAncestorOf(source));
        if (tap && !onBar)
        {
            shell.Selection.Clear();
        }
    }

    /// <summary>
    /// Copy the chosen sentences with their source.
    /// </summary>
    /// <param name="sender">The Kopieer button.</param>
    /// <param name="e">Not used.</param>
    private async void OnCopyChosenAsync(object? sender, RoutedEventArgs e)
    {
        if (DataContext is ShellViewModel { Selection: { HasSelection: true } chosen })
        {
            await ShareButton.CopyWordsAsync(CopyChosen, chosen.ShareText, Strings.Select_Copied).ConfigureAwait(true);
        }
    }

    /// <summary>
    /// Share the chosen sentences as words, with their source: the share menu, or the clipboard on the desktop.
    /// </summary>
    /// <param name="sender">The Deel teks button.</param>
    /// <param name="e">Not used.</param>
    private async void OnShareChosenTextAsync(object? sender, RoutedEventArgs e)
    {
        if (DataContext is ShellViewModel { Selection: { HasSelection: true } chosen })
        {
            await ShareButton.ShareWordsAsync(ShareChosenText, chosen.ShareText).ConfigureAwait(true);
        }
    }

    /// <summary>
    /// Share the chosen sentences as a picture: a letter on a scroll, a card of their own from a book, with their
    /// source under them and in the words that go with the picture.
    /// </summary>
    /// <param name="sender">The Deel kaart button.</param>
    /// <param name="e">Not used.</param>
    private async void OnShareChosenCardAsync(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not ShellViewModel { Selection: { HasSelection: true } chosen })
        {
            return;
        }

        try
        {
            ShareChosenCard.IsEnabled = false;
            using RenderTargetBitmap? picture = chosen.Letter is { } letter
                ? ShareButton.DrawLetter(this, letter.WithText(chosen.Text))
                : ShareButton.DrawAside(
                    this,
                    new QuoteCardView { DataContext = new QuoteCardViewModel(chosen.Text, chosen.Source) },
                    view => ShareButton.FitWidth(view, QuoteCardWidth));
            if (picture is null)
            {
                ShareButton.ShowMessage(ShareChosenCard, Strings.Share_Failed);
                return;
            }

            await ShareButton.SharePictureAsync(ShareChosenCard, picture, chosen.ShareText).ConfigureAwait(true);
        }
        catch (IOException)
        {
            // The picture could not be written (for example a full phone): nothing is shared, and nothing breaks.
            ShareButton.ShowMessage(ShareChosenCard, Strings.Share_Failed);
        }
        finally
        {
            ShareChosenCard.IsEnabled = true;
        }
    }
}
