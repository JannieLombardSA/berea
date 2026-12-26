// CODE-BEHIND for ReaderView.axaml: only what a view must do itself. Everything the view shows, and the page turns,
// come from its view model (ReaderViewModel and ReaderViewModel.Pages.cs).
//
// - A page is one passage. A new page starts at its top: the scroller keeps the offset of the page before, so a long
//   passage would otherwise open part-way down.
// - The contents pane closes on a tap beside it (the scrim), and not on a tap on the pane itself.
//
// Before December 2026 a page was a screenful of whole lines, counted and scrolled by about 700 lines here. Jan's
// screen recordings showed small hitches while scrolling (the pages were counted on every scroll event, and passages
// were built as they came on screen); one passage per page needs neither, and its page numbers are exact.

using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Berea.App.ViewModels;

namespace Berea.App.Views;

/// <summary>
/// The view for a work's reader.
/// </summary>
public partial class ReaderView : UserControl
{
    /// <summary>The reader this view listens to.</summary>
    private ReaderViewModel? _reader;

    /// <summary>
    /// Create the view and load its XAML.
    /// </summary>
    public ReaderView()
    {
        InitializeComponent();
    }

    /// <inheritdoc />
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_reader is not null)
        {
            _reader.PropertyChanged -= OnReaderChanged;
        }

        _reader = DataContext as ReaderViewModel;
        if (_reader is not null)
        {
            _reader.PropertyChanged += OnReaderChanged;
        }
    }

    /// <summary>
    /// A new page: show it from its top.
    /// </summary>
    /// <param name="sender">The reader.</param>
    /// <param name="e">Which property changed.</param>
    private void OnReaderChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ReaderViewModel.Page))
        {
            PageScroller.Offset = new Vector(PageScroller.Offset.X, 0);
        }
    }

    /// <summary>
    /// A tap beside the contents pane closes it.
    /// </summary>
    /// <param name="sender">The scrim.</param>
    /// <param name="e">The tap.</param>
    private void OnScrimPressed(object? sender, PointerPressedEventArgs e)
    {
        if (_reader is not null && _reader.IsContentsOpen)
        {
            _reader.ToggleContentsCommand.Execute(null);
        }
    }

    /// <summary>
    /// A tap on the pane itself does not reach the scrim behind it.
    /// </summary>
    /// <param name="sender">The pane.</param>
    /// <param name="e">The tap.</param>
    private void OnPanePressed(object? sender, PointerPressedEventArgs e)
    {
        e.Handled = true;
    }
}
