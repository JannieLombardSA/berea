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

    /// <summary>
    /// The largest part of the scroll's height its two rolls may take. The rolls grow with the scroll's width, so on a
    /// wide but low window (a tablet on its side, a computer) a full-width scroll left room for little more than one
    /// passage between them; there the scroll is drawn narrower instead.
    /// </summary>
    public const double MaxRollShare = 0.45;

    /// <summary>The scroll is never drawn narrower than this for want of height (unless the window is narrower).</summary>
    public const double MinScrollWidth = 320;

    /// <summary>The two rolls' height for each pixel of the scroll's width (the pictures are 879 wide, the top roll
    /// 200 high and the bottom roll with its seal 416).</summary>
    private const double RollsPerWidth = (200.0 + 416.0) / 879.0;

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
    /// How wide the scroll is drawn in a space of the given size: as wide as the space, but no wider than
    /// MaxScrollWidth, and no wider than lets the rolls stay within MaxRollShare of the height. The book opening uses
    /// the same width, so it ends on the scroll as the reader shows it.
    /// </summary>
    /// <param name="width">The space's width.</param>
    /// <param name="height">The space's height.</param>
    /// <returns>The scroll's width.</returns>
    public static double WidthFor(double width, double height)
    {
        double byHeight = Math.Max(MinScrollWidth, height * MaxRollShare / RollsPerWidth);
        return Math.Min(Math.Min(width, MaxScrollWidth), byHeight);
    }

    /// <summary>
    /// Fit the scroll to the new size (see WidthFor).
    /// </summary>
    /// <param name="e">The old and new size.</param>
    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        Scroll.MaxWidth = WidthFor(e.NewSize.Width, e.NewSize.Height - Scroll.Margin.Bottom);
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
