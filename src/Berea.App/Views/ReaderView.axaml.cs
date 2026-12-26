// CODE-BEHIND for ReaderView.axaml: turning pages, and where the list of passages is scrolled to. Everything else the
// view shows comes from its view model (ReaderViewModel and ReaderViewModel.Pages.cs).
//
// Why here: a page is a screenful, and how much fits on a screen is known only to the view (the screen's size, the
// text size, which passages show their English). So the view turns the pages, counts them, and tells the view model
// the page number for the label under the text.
//
// - A page shows whole lines only, as on an e-reader: the text is cut off under the last line that fits (a clip
//   on the list), and the next page starts with the line that was cut off. Turning back, the page before ends just
//   above the line the current one starts with.
// - Scrolling with a finger, the mouse wheel or the scroll bar is smooth, like the scrolls: the text follows the
//   finger and stays where it stops, with no cut under the last line and no jump to a line afterwards (Jan's report,
//   26 December 2026: the text jumped back while scrolling). The next page turn by the buttons shows whole lines again.
// - At the end of a section the next arrow opens the next section at its first page; at the start of one, the
//   previous arrow opens the previous section at its last page.
// - A new section starts at its top. Before, the list kept the scroll position of the section just read, so the
//   next one opened at its bottom (tester's report, 24 December 2026).
// - The book's page number: the open section's pages are counted exactly; the other sections' pages are estimated
//   from their length in letters, at the open section's letters per page, as e-readers do.

using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Berea.App.ViewModels;

namespace Berea.App.Views;

/// <summary>
/// The view for a work's reader.
/// </summary>
public partial class ReaderView : UserControl
{
    /// <summary>How close to the end of a section counts as its last page, in logical pixels (about a heading).</summary>
    private const double EndSlack = 100;

    /// <summary>The smallest page turn, for a very short window.</summary>
    private const double SmallestStep = 60;

    /// <summary>The reader this view listens to.</summary>
    private ReaderViewModel? _reader;

    /// <summary>The list's scroller, once the list's template has been applied.</summary>
    private ScrollViewer? _scroller;

    /// <summary>Where the next section should open: its top, its end or a page in it.</summary>
    private Landing _landing = Landing.Top;

    /// <summary>The page in the next section to open at (counted from 1), for <see cref="Landing.Page"/>.</summary>
    private int _landingPage = 1;

    /// <summary>The estimated pages of every section, from the last count; used to go to a page of the book.</summary>
    private int[] _sectionPages = [];

    /// <summary>How many letters fill a page; 0 until measured.</summary>
    private double _lettersPerPage;

    /// <summary>The screen size and text size the letters per page were measured for.</summary>
    private (double Width, double Height, double Scale) _measuredFor;

    /// <summary>True while the view itself moves the list, so that move is not taken for a finger's.</summary>
    private bool _moving;

    /// <summary>
    /// True once a finger, the mouse wheel or the scroll bar has moved the text: it then scrolls smoothly, like the
    /// scrolls, with no cut under the last line and no jump to a line when it stops. A page turn by the buttons sets
    /// it back to false, and that page shows whole lines again.
    /// </summary>
    private bool _scrolledByHand;

    /// <summary>
    /// The offset the view itself last moved the list to. The scroller reports a move after the layout that follows
    /// it, when the view's own move is already over, so a reported offset equal to this one is the view's, not a hand's.
    /// </summary>
    private double _offsetSetByView = double.NaN;

    /// <summary>
    /// Where a page turned back must end (the top of the page it came from), and the offset that applies to; NaN
    /// when there is no such limit.
    /// </summary>
    private (double End, double ForOffset) _pageEnd = (double.NaN, double.NaN);

    /// <summary>
    /// Create the view and load its XAML.
    /// </summary>
    public ReaderView()
    {
        InitializeComponent();
        PassageList.TemplateApplied += (_, _) => Dispatcher.UIThread.Post(AttachScroller, DispatcherPriority.Loaded);
        // Passages are built and laid out as they come on screen (and change height when their English is shown):
        // each time, cut the text off again under its last whole line. Setting the clip does not lay anything out.
        PassageList.LayoutUpdated += (_, _) => ClipToWholeLines();
    }

    /// <summary>Where a newly opened section is scrolled to.</summary>
    private enum Landing
    {
        /// <summary>Its first page.</summary>
        Top,

        /// <summary>Its last page (going back from the next section).</summary>
        End,

        /// <summary>A given page (from the slider).</summary>
        Page,
    }

    /// <inheritdoc />
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_reader is not null)
        {
            _reader.PropertyChanged -= OnReaderChanged;
            _reader.PassageRequested -= OnPassageRequested;
            _reader.PageRequested -= OnPageRequested;
        }

        _reader = DataContext as ReaderViewModel;
        if (_reader is not null)
        {
            _reader.PropertyChanged += OnReaderChanged;
            _reader.PassageRequested += OnPassageRequested;
            _reader.PageRequested += OnPageRequested;
        }

        AttachScroller();
    }

    /// <summary>
    /// Find the list's scroller and follow its scrolling, so the page label stays right.
    /// </summary>
    private void AttachScroller()
    {
        ScrollViewer? scroller = PassageList.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault();
        if (scroller is null || scroller == _scroller)
        {
            return;
        }

        if (_scroller is not null)
        {
            _scroller.ScrollChanged -= OnScrolled;
        }

        _scroller = scroller;
        _scroller.ScrollChanged += OnScrolled;
        CountPages();
    }

    /// <summary>
    /// When the passages change (a new section), scroll to where the section should open once it is laid out.
    /// </summary>
    /// <param name="sender">The reader.</param>
    /// <param name="e">Which property changed.</param>
    private void OnReaderChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(ReaderViewModel.Passages))
        {
            return;
        }

        Landing landing = _landing;
        _landing = Landing.Top;
        Dispatcher.UIThread.Post(() => Land(landing), DispatcherPriority.Loaded);
    }

    /// <summary>
    /// Scroll a newly opened section to where it should open.
    /// </summary>
    /// <param name="landing">Where.</param>
    private void Land(Landing landing)
    {
        AttachScroller();
        if (_scroller is null)
        {
            return;
        }

        switch (landing)
        {
            case Landing.End:
                // The list builds only what is on screen, so its height is known exactly only once the end has
                // been laid out: scroll there, then once more after that layout.
                _scroller.ScrollToEnd();
                Dispatcher.UIThread.Post(
                    () =>
                    {
                        _scroller?.ScrollToEnd();
                        Dispatcher.UIThread.Post(() => MoveTo(StartOfRow(_scroller?.Offset.Y ?? 0)), DispatcherPriority.Loaded);
                    },
                    DispatcherPriority.Loaded);
                break;
            case Landing.Page:
                GoToPageInSection(_landingPage);
                break;
            default:
                _scroller.ScrollToHome();
                break;
        }

        CountPages();
    }

    /// <summary>
    /// The contents pane chose a passage: open it at the top (its section is already open, or opening).
    /// </summary>
    /// <param name="sender">The reader.</param>
    /// <param name="passage">The passage's place in the open section.</param>
    private void OnPassageRequested(object? sender, int passage)
    {
        // The section may have changed in the same call (OnReaderChanged then runs first); either way the passage
        // is shown once the list is laid out.
        _landing = Landing.Top;
        Dispatcher.UIThread.Post(() => ShowPassage(passage), DispatcherPriority.Background);
    }

    /// <summary>
    /// The slider chose a page of the book: open its section at that page.
    /// </summary>
    /// <param name="sender">The reader.</param>
    /// <param name="page">The page, counted from 1.</param>
    private void OnPageRequested(object? sender, int page)
    {
        if (_reader is null || _sectionPages.Length == 0)
        {
            return;
        }

        int before = 0;
        for (int section = 0; section < _sectionPages.Length; section++)
        {
            if (page <= before + _sectionPages[section] || section == _sectionPages.Length - 1)
            {
                int local = Math.Max(1, page - before);
                if (section == _reader.Index)
                {
                    _landingPage = local;
                    Land(Landing.Page);
                }
                else
                {
                    _landing = Landing.Page;
                    _landingPage = local;
                    _reader.GoToSection(section);
                }

                return;
            }

            before += _sectionPages[section];
        }
    }

    /// <summary>
    /// Go to a page of the open section: the passage where that page's letters start, at the top.
    /// </summary>
    /// <param name="page">The page in the section, counted from 1.</param>
    private void GoToPageInSection(int page)
    {
        if (_reader is null || _lettersPerPage <= 0 || page <= 1)
        {
            _scroller?.ScrollToHome();
            return;
        }

        IReadOnlyList<int> letters = _reader.PassageLengths[Math.Clamp(_reader.Index, 0, _reader.PassageLengths.Count - 1)];
        double wanted = (page - 1) * _lettersPerPage;
        double above = 0;
        for (int index = 0; index < letters.Count; index++)
        {
            if (above + letters[index] > wanted)
            {
                ShowPassage(index);
                return;
            }

            above += letters[index];
        }

        _scroller?.ScrollToEnd();
    }

    /// <summary>
    /// Put a passage of the open section at the top of the screen.
    /// </summary>
    /// <param name="passage">Its place in the section.</param>
    private void ShowPassage(int passage)
    {
        if (_scroller is null || passage < 0 || passage >= PassageList.ItemCount)
        {
            return;
        }

        PassageList.ScrollIntoView(passage);
        Dispatcher.UIThread.Post(
            () =>
            {
                if (_scroller is not null && PassageList.ContainerFromIndex(passage) is Control card
                    && card.TranslatePoint(new Point(0, 0), _scroller) is Point top)
                {
                    MoveTo(Math.Clamp(_scroller.Offset.Y + top.Y, 0, MaxOffset()));
                }

                CountPages();
            },
            DispatcherPriority.Loaded);
    }

    /// <summary>
    /// The next arrow: one page on, or the next section at the end of this one.
    /// </summary>
    /// <param name="sender">The button.</param>
    /// <param name="e">The click.</param>
    private void OnNextPage(object? sender, RoutedEventArgs e)
    {
        if (_scroller is null || _reader is null)
        {
            return;
        }

        if (_scroller.Offset.Y < MaxOffset() - 1)
        {
            // The next page starts with the line the clip cut off at the bottom of this one.
            double bottom = _scroller.Offset.Y + Step();
            double start = StartOfRow(bottom);
            if (start <= _scroller.Offset.Y + 1)
            {
                // A single line or picture taller than the screen: just go on a screenful.
                start = bottom;
            }

            if (start > MaxOffset())
            {
                // The last page of the section: the list cannot scroll as far as the line, and the furthest it can
                // scroll may stop halfway through a line. Start the page at that line's top instead, so it shows
                // whole (the line may repeat from the page before); if that would not move on, scroll to the end.
                double last = StartOfRow(MaxOffset());
                start = last > _scroller.Offset.Y + 1 ? last : MaxOffset();
            }

            MoveTo(start);

            // The list builds a passage only when it comes on screen, so the line at the new top may not have been
            // measured before the move. Once the passages there are built, start the page at that line's top if
            // the move stopped inside it.
            Dispatcher.UIThread.Post(
                () =>
                {
                    if (_scroller is not null && _scroller.Offset.Y > 0)
                    {
                        double top = StartOfRow(_scroller.Offset.Y);
                        if (top < _scroller.Offset.Y - 0.5)
                        {
                            MoveTo(top);
                        }
                    }
                },
                DispatcherPriority.Loaded);
        }
        else if (_reader.NextCommand.CanExecute(null))
        {
            _landing = Landing.Top;
            _reader.NextCommand.Execute(null);
        }
    }

    /// <summary>
    /// The previous arrow: one page back, or the previous section at its last page.
    /// </summary>
    /// <param name="sender">The button.</param>
    /// <param name="e">The click.</param>
    private void OnPreviousPage(object? sender, RoutedEventArgs e)
    {
        if (_scroller is null || _reader is null)
        {
            return;
        }

        if (_scroller.Offset.Y > 1)
        {
            // The page before ends just above this page's first line. Its top is a screenful up, moved down to the
            // next whole line once the passages there have been built.
            double end = _scroller.Offset.Y;
            MoveTo(Math.Max(end - Step(), 0));
            Dispatcher.UIThread.Post(
                () =>
                {
                    if (_scroller is null)
                    {
                        return;
                    }

                    double top = _scroller.Offset.Y <= 0 ? 0 : Math.Min(EndOfRow(_scroller.Offset.Y), end);
                    MoveTo(top);
                    _pageEnd = (end, top);
                    ClipToWholeLines();
                },
                DispatcherPriority.Loaded);
        }
        else if (_reader.PreviousCommand.CanExecute(null))
        {
            _landing = Landing.End;
            _reader.PreviousCommand.Execute(null);
        }
    }

    /// <summary>
    /// The list scrolled or changed size: count the pages again.
    /// </summary>
    /// <param name="sender">The scroller.</param>
    /// <param name="e">What changed.</param>
    private void OnScrolled(object? sender, ScrollChangedEventArgs e)
    {
        CountPages();
        ClipToWholeLines();
        bool viewsOwnMove = _scroller is not null && Math.Abs(_scroller.Offset.Y - _offsetSetByView) < 0.5;
        if (!_moving && !viewsOwnMove && e.OffsetDelta.Y != 0)
        {
            // A finger, the mouse wheel or the scroll bar: from now the text scrolls freely, without a cut or a jump.
            _pageEnd = (double.NaN, double.NaN);
            _scrolledByHand = true;
            PassageList.Clip = null;
        }
    }

    /// <summary>
    /// Move the list to an offset, as the view's own move (not a finger's).
    /// </summary>
    /// <param name="offset">The new offset.</param>
    private void MoveTo(double offset)
    {
        if (_scroller is null)
        {
            return;
        }

        _moving = true;
        _scrolledByHand = false;
        try
        {
            _offsetSetByView = Math.Clamp(offset, 0, MaxOffset());
            _scroller.Offset = new Vector(0, _offsetSetByView);
        }
        finally
        {
            _moving = false;
        }

        ClipToWholeLines();
    }

    /// <summary>
    /// Cut the text off under the last whole line on screen, so no line shows only its top half.
    /// </summary>
    private void ClipToWholeLines()
    {
        if (_scroller is null || _scroller.Viewport.Height <= 0)
        {
            return;
        }

        if (_scrolledByHand)
        {
            // Scrolling by hand: the text runs on smoothly to the bottom edge, like a scroll.
            PassageList.Clip = null;
            return;
        }

        double offset = _scroller.Offset.Y;
        double bottom = offset + _scroller.Viewport.Height;
        double cut = StartOfRow(bottom);
        if (!double.IsNaN(_pageEnd.End) && Math.Abs(_pageEnd.ForOffset - offset) < 0.5)
        {
            cut = Math.Min(cut, _pageEnd.End);
        }

        PassageList.Clip = cut >= bottom - 0.5
            ? null
            : new RectangleGeometry(new Rect(0, 0, PassageList.Bounds.Width, Math.Max(0, cut - offset)));
    }

    /// <summary>
    /// Where the line (or button, or picture) that a height cuts through begins; the height itself when it cuts
    /// through none.
    /// </summary>
    /// <param name="y">A height in the list, from the top of the section.</param>
    /// <returns>The top of the row cut through, in the same measure.</returns>
    private double StartOfRow(double y)
    {
        double start = y;
        foreach ((double top, double bottom) in Rows())
        {
            if (top < y - 0.5 && bottom > y + 0.5)
            {
                start = Math.Min(start, top);
            }
        }

        return start;
    }

    /// <summary>
    /// Where the line (or button, or picture) that a height cuts through ends; the height itself when it cuts
    /// through none.
    /// </summary>
    /// <param name="y">A height in the list, from the top of the section.</param>
    /// <returns>The bottom of the row cut through, in the same measure.</returns>
    private double EndOfRow(double y)
    {
        double end = y;
        foreach ((double top, double bottom) in Rows())
        {
            if (top < y - 0.5 && bottom > y + 0.5)
            {
                end = Math.Max(end, bottom);
            }
        }

        return end;
    }

    /// <summary>
    /// The rows of the passages built so far: every line of text, and every button, as a top and a bottom measured
    /// from the top of the section. A page may begin or end only between rows.
    /// </summary>
    /// <returns>The rows, in no particular order.</returns>
    internal IEnumerable<(double Top, double Bottom)> Rows()
    {
        if (_scroller is null)
        {
            yield break;
        }

        double offset = _scroller.Offset.Y;
        for (int index = 0; index < PassageList.ItemCount; index++)
        {
            if (PassageList.ContainerFromIndex(index) is not Control card || !card.IsEffectivelyVisible)
            {
                continue;
            }

            foreach (Visual part in card.GetVisualDescendants())
            {
                if (part is Button button && button.IsEffectivelyVisible && button.Bounds.Height > 0)
                {
                    if (Span(button, 0, button.Bounds.Height, offset) is (double, double) row)
                    {
                        yield return row;
                    }
                }
                else if (part is TextBlock text && text.IsEffectivelyVisible && text.FindAncestorOfType<Button>() is null)
                {
                    // Each line of the text block, from its own top (inside its padding).
                    double y = text.Padding.Top;
                    foreach (Avalonia.Media.TextFormatting.TextLine line in text.TextLayout.TextLines)
                    {
                        if (Span(text, y, y + line.Height, offset) is (double, double) row)
                        {
                            yield return row;
                        }

                        y += line.Height;
                    }
                }
            }
        }
    }

    /// <summary>
    /// A stretch of a control, from one height in it to another, measured from the top of the section.
    /// </summary>
    /// <param name="part">The control.</param>
    /// <param name="from">The top, in the control.</param>
    /// <param name="to">The bottom, in the control.</param>
    /// <param name="offset">How far the list is scrolled.</param>
    /// <returns>The stretch, or null when the control is not in the list.</returns>
    private (double, double)? Span(Visual part, double from, double to, double offset)
    {
        // Through TranslatePoint, so a heading shrunk to fit (WordFit) is measured as it shows.
        if (part.TranslatePoint(new Point(0, from), _scroller!) is Point top
            && part.TranslatePoint(new Point(0, to), _scroller!) is Point bottom)
        {
            return (top.Y + offset, bottom.Y + offset);
        }

        return null;
    }

    /// <summary>
    /// Count the pages, in letters, and tell the view model the page shown.
    /// </summary>
    /// <remarks>
    /// A page holds as many letters as fit on the screen: measured from the passages on screen (letters per pixel of
    /// their height, times a page turn). Every section then has its letters divided by that; the page shown is how
    /// many letters lie above the top of the screen. Counting in pixels instead made the numbers jump, because the
    /// list only guesses the height of passages it has not built yet.
    /// </remarks>
    private void CountPages()
    {
        if (_scroller is null || _reader is null || _reader.PassageLengths.Count == 0 || _scroller.Viewport.Height <= 0)
        {
            return;
        }

        int current = Math.Clamp(_reader.Index, 0, _reader.PassageLengths.Count - 1);
        IReadOnlyList<int> letters = _reader.PassageLengths[current];
        MeasureLettersPerPage(letters);
        if (_lettersPerPage <= 0)
        {
            return;
        }

        int[] pages = [.. _reader.SectionLengths.Select(length => Math.Max(1, (int)Math.Ceiling(length / _lettersPerPage)))];
        int pageHere = PageInSection(letters, pages[current]);

        _sectionPages = pages;
        _reader.PageCount = pages.Sum();
        _reader.PageNumber = pages.Take(current).Sum() + pageHere;
        double offset = _scroller.Offset.Y;
        PreviousPage.IsEnabled = offset > 1 || _reader.PreviousCommand.CanExecute(null);
        NextPage.IsEnabled = offset < MaxOffset() - 1 || _reader.NextCommand.CanExecute(null);
    }

    /// <summary>
    /// Work out how many letters fill a page, from the passages on screen. Done again only when the screen's size or
    /// the text size changes, so the count stays steady while reading.
    /// </summary>
    /// <param name="letters">The open section's letters per passage.</param>
    private void MeasureLettersPerPage(IReadOnlyList<int> letters)
    {
        Size screen = _scroller!.Viewport;
        TopLevel? window = TopLevel.GetTopLevel(this);
        double scale = window is null ? 1 : PassageList.TransformToVisual(window)?.M11 ?? 1;
        (double, double, double) key = (Math.Round(screen.Width), Math.Round(screen.Height), Math.Round(scale, 2));
        if (_lettersPerPage > 0 && key == _measuredFor)
        {
            return;
        }

        double height = 0;
        int count = 0;
        for (int index = 0; index < letters.Count; index++)
        {
            if (PassageList.ContainerFromIndex(index) is Control card && card.Bounds.Height > 0)
            {
                height += card.Bounds.Height;
                count += letters[index];
            }
        }

        if (height <= 0 || count <= 0)
        {
            return;
        }

        _lettersPerPage = count / height * Step();
        _measuredFor = key;
    }

    /// <summary>
    /// Which page of the open section is shown: the letters above the top of the screen, in pages.
    /// </summary>
    /// <param name="letters">The open section's letters per passage.</param>
    /// <param name="pages">How many pages the section has.</param>
    /// <returns>The page, counted from 1.</returns>
    private int PageInSection(IReadOnlyList<int> letters, int pages)
    {
        double offset = _scroller!.Offset.Y;
        // The last page of a section may stop a little short of the end, on a whole line.
        if (offset >= MaxOffset() - EndSlack && offset > 0)
        {
            return pages;
        }

        double above = 0;
        for (int index = 0; index < letters.Count; index++)
        {
            if (PassageList.ContainerFromIndex(index) is Control card && card.Bounds.Height > 0
                && card.TranslatePoint(new Point(0, 0), _scroller) is Point top)
            {
                if (top.Y + card.Bounds.Height > 1)
                {
                    // The first passage still on screen: count the part of it scrolled past.
                    above += letters[index] * Math.Clamp(-top.Y / card.Bounds.Height, 0, 1);
                    return Math.Clamp((int)Math.Floor((above / _lettersPerPage) + 0.5) + 1, 1, pages);
                }
            }

            above += letters[index];
        }

        return Math.Clamp((int)Math.Floor(above / _lettersPerPage) + 1, 1, pages);
    }

    /// <summary>
    /// How far one page turn scrolls at most: a screenful (the clip then hides the line cut off at the bottom).
    /// </summary>
    /// <returns>The distance, in logical pixels.</returns>
    private double Step()
    {
        return _scroller is null ? SmallestStep : Math.Max(SmallestStep, _scroller.Viewport.Height);
    }

    /// <summary>
    /// How far down the list can scroll.
    /// </summary>
    /// <returns>The largest offset.</returns>
    private double MaxOffset()
    {
        return _scroller is null ? 0 : Math.Max(0, _scroller.Extent.Height - _scroller.Viewport.Height);
    }

    /// <summary>
    /// A tap on the dimmed screen around the contents pane closes it.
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
