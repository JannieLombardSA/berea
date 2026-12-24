// SCROLL READER (code-behind): goes to the open section when the scroll is shown or another section is asked for
// (search and bookmarks open a work at a section), by bringing that section's first passage into view; and closes the
// verse picker when the dimmed scroll beside it is tapped.

using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Berea.App.ViewModels;

namespace Berea.App.Views;

/// <summary>
/// A work read as an open scroll.
/// </summary>
public partial class ScrollReaderView : UserControl
{
    /// <summary>
    /// The widest the scroll is drawn, in device-independent pixels. The book opening zooms the scroll to this width
    /// (or the window's, if narrower), so the opening ends on the scroll as the reader shows it.
    /// </summary>
    public const double MaxScrollWidth = 720;

    /// <summary>The reader this view shows, while it is listened to.</summary>
    private ReaderViewModel? _reader;

    /// <summary>
    /// Create the view and load its XAML.
    /// </summary>
    public ScrollReaderView()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Follow the reader: listen to the new one and go to its open section.
    /// </summary>
    /// <param name="e">Not used.</param>
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_reader is not null)
        {
            _reader.PropertyChanged -= OnReaderChanged;
        }

        _reader = DataContext as ReaderViewModel;
        if (_reader is { IsScroll: true })
        {
            _reader.PropertyChanged += OnReaderChanged;
            GoToSection();
        }
    }

    /// <summary>
    /// Go to the section the reader moved to.
    /// </summary>
    /// <param name="sender">The reader.</param>
    /// <param name="e">Which property changed.</param>
    private void OnReaderChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ReaderViewModel.SectionStart))
        {
            GoToSection();
        }
    }

    /// <summary>
    /// Bring the open section's first passage into view once the passages are laid out (the first section: the
    /// top, with the title).
    /// </summary>
    private void GoToSection()
    {
        Dispatcher.UIThread.Post(
            () =>
            {
                if (_reader is null)
                {
                    return;
                }

                // The list builds a passage only when it comes into view, so it is asked to scroll there itself; then
                // the passage is asked for a page's height from its top, which puts it at the top of the paper.
                int start = _reader.SectionStart;
                Theses.ScrollIntoView(start);
                if (Theses.ContainerFromIndex(start) is Control first)
                {
                    first.BringIntoView(new Rect(0, 0, first.Bounds.Width, Theses.Bounds.Height));
                }
            },
            DispatcherPriority.Loaded);
    }

    /// <summary>
    /// A tap beside the verse picker, on the dimmed scroll, closes the picker.
    /// </summary>
    /// <param name="sender">The dimmed background.</param>
    /// <param name="e">The tap.</param>
    private void OnPickerScrimPressed(object? sender, PointerPressedEventArgs e)
    {
        _reader?.VersePicker?.CloseCommand.Execute(null);
    }

    /// <summary>
    /// A tap on the picker itself does not reach the background behind it.
    /// </summary>
    /// <param name="sender">The picker.</param>
    /// <param name="e">The tap.</param>
    private void OnPickerPressed(object? sender, PointerPressedEventArgs e)
    {
        e.Handled = true;
    }
}
