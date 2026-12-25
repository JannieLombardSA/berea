// BOOK OPENING: plays a book coming off the Biblioteek's shelf and opening, or closing and going back. It moves the
// parts named in LibraryView.axaml's opening layer, frame by frame, from one number: how far along the opening is,
// in milliseconds. Every pose is worked out from that number alone, so skipping, playing backwards and drawing a
// single moment for a test all use the same code. Code, not XAML: the book starts from wherever its picture stands
// on the shelf, which only the laid-out screen knows, and XAML animations cannot take a start position from there.
//
// The steps, forwards (backwards for closing):
//   lift   0–450 ms     the book comes off the shelf to the middle of the screen, and turns from the angled shelf
//                       picture to the front-on one (a crossfade);
//   open   450–1080 ms  the front cover swings open on the spine, showing the endpaper and the title page (a
//                       scroll has no cover: the closed scroll fades as the open one unrolls from its middle);
//   zoom   1080–1480 ms the view moves into the title page (a scroll's paper) until it fills the screen;
//   reveal 1480–1700 ms the layer fades, uncovering the reader.
// Closing plays from the full title page (1480 ms) back to the shelf: it starts at once from the title page, which
// looks like the reader's page, so the shelf never shows before the book has closed onto it.
// Behind the book is the shelf's own wall, so as the book lifts the rest of the shelf seems simply to fall away.
// A tap on the layer skips to the end. With animations off (Instellings, or the system's setting), opening is a
// short fade from the title page to the reader, and closing shows nothing.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Berea.App.ViewModels;

namespace Berea.App.Views;

/// <summary>
/// Plays the book opening or closing on the library's opening layer.
/// </summary>
internal sealed class BookOpening
{
    /// <summary>When the book reaches the middle of the screen, in milliseconds.</summary>
    public const double LiftEnd = 450;

    /// <summary>When the cover has swung open.</summary>
    public const double OpenEnd = 1080;

    /// <summary>When the title page fills the screen.</summary>
    public const double ZoomEnd = 1480;

    /// <summary>When the layer has faded and the reader shows: the whole opening.</summary>
    public const double Total = 1700;

    /// <summary>How far the cover turns when open, in degrees: not quite flat, as an old binding rests.</summary>
    private const double OpenAngle = -168;

    /// <summary>
    /// Where the open scroll lies in the book's 221 x 320 box: the picture (open-scroll.webp) leaves 11 clear on each
    /// side, so the scroll itself starts 11 in and is 198.5 wide.
    /// </summary>
    private const double ScrollLeft = 11;

    /// <summary>The open scroll's width in the book's box.</summary>
    private const double ScrollWidth = 198.5;

    /// <summary>Where the scroll reader's scroll starts from the top of the library: below the back button.</summary>
    private const double ScrollTop = 52;

    /// <summary>How unrolled a scroll is when it starts to unroll: a narrow band across its middle.</summary>
    private const double MinUnrolled = 0.12;

    /// <summary>The share of the lift during which the shelf picture still shows, before it fades into the front view.</summary>
    private const double TurnStart = 0.55;

    /// <summary>The fade's length when animations are off, in milliseconds.</summary>
    private const double PlainFade = 220;

    /// <summary>
    /// How long an unrolled scroll's title page stays still before the reader comes, in milliseconds: long enough to
    /// read its title, place and year. A book's title page is seen while its cover swings, so books do not pause.
    /// </summary>
    public const double ScrollTitleHold = 1500;

    /// <summary>The layer over the library that holds the opening.</summary>
    private readonly Panel _layer;


    /// <summary>The book: its title page, cover and shelf picture.</summary>
    private readonly Control _book;

    /// <summary>The front cover, hinged on the spine.</summary>
    private readonly Control _cover;

    /// <summary>The cover's outside: the front-on picture.</summary>
    private readonly Control _coverFront;

    /// <summary>The cover's inside: the endpaper.</summary>
    private readonly Control _coverInside;

    /// <summary>The angled shelf picture over the book, fading as it turns.</summary>
    private readonly Control _shelfView;

    /// <summary>The title page: for a scroll, the unrolled scroll with its title.</summary>
    private readonly Control _titlePage;

    /// <summary>The scroll's unrolling, reused each frame.</summary>
    private readonly ScaleTransform _unroll = new();

    /// <summary>Finds where the book stands on the shelf, in the layer's coordinates; null when it is not on screen.</summary>
    private readonly Func<Rect?> _findOnShelf;

    /// <summary>The cover's turn about the spine, reused each frame.</summary>
    private readonly Rotate3DTransform _turn = new() { Depth = 900 };

    /// <summary>Called once the opening or closing has finished or been skipped.</summary>
    private Action? _done;

    /// <summary>Where the book stood on the shelf, found once per opening; null until found.</summary>
    private Rect? _spot;

    /// <summary>When the current opening started; null when none is playing.</summary>
    private TimeSpan? _start;

    /// <summary>A value indicating whether the book is closing rather than opening.</summary>
    private bool _closing;

    /// <summary>A value indicating whether animations are off, so only the plain fade plays.</summary>
    private bool _plain;

    /// <summary>A value indicating whether the frames have been stopped, so single moments can be drawn (tests).</summary>
    private bool _held;

    /// <summary>
    /// Get ready to play on the opening layer's parts.
    /// </summary>
    /// <param name="layer">The layer over the library.</param>
    /// <param name="book">The book.</param>
    /// <param name="cover">The front cover.</param>
    /// <param name="coverFront">The cover's outside.</param>
    /// <param name="coverInside">The cover's inside.</param>
    /// <param name="shelfView">The angled shelf picture.</param>
    /// <param name="titlePage">The title page (a scroll's unrolled page).</param>
    /// <param name="findOnShelf">Finds where the book stands on the shelf, in the layer's coordinates.</param>
    public BookOpening(
        Panel layer,
        Control book,
        Control cover,
        Control coverFront,
        Control coverInside,
        Control shelfView,
        Control titlePage,
        Func<Rect?> findOnShelf)
    {
        _layer = layer;
        _book = book;
        _cover = cover;
        _coverFront = coverFront;
        _coverInside = coverInside;
        _shelfView = shelfView;
        _titlePage = titlePage;
        _findOnShelf = findOnShelf;

        // The book moves and scales from its own top left; the cover turns about its left edge, the spine.
        _book.RenderTransformOrigin = new RelativePoint(0, 0, RelativeUnit.Absolute);
        _cover.RenderTransformOrigin = new RelativePoint(0, 0.5, RelativeUnit.Relative);
        _cover.RenderTransform = _turn;

        // A scroll unrolls from its middle, up and down at once.
        _titlePage.RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative);
        _titlePage.RenderTransform = _unroll;
    }

    /// <summary>Gets a value indicating whether an opening or closing is playing.</summary>
    public bool IsPlaying => _done is not null;

    /// <summary>
    /// Start playing.
    /// </summary>
    /// <param name="closing">True to close the book and put it back; false to open it.</param>
    /// <param name="plain">True when animations are off.</param>
    /// <param name="done">Called once it has finished or been skipped.</param>
    public void Play(bool closing, bool plain, Action done)
    {
        _closing = closing;
        _plain = plain;
        _done = done;
        _start = null;

        // Opening: the shelf is already hidden behind the reader, but its last layout still says where the book
        // stood. Closing: the shelf is only now coming back, so its place is found in the frames that follow.
        _spot = closing ? null : _findOnShelf();
        if (plain && closing)
        {
            Finish();
            return;
        }

        _layer.IsVisible = true;
        ShowAt(StartMoment());
        RequestFrame();
    }

    /// <summary>
    /// Stop the frames but keep the layer showing, so single moments can be drawn with <see cref="ShowAt"/>. For tests
    /// that picture the opening step by step; <see cref="Skip"/> ends it.
    /// </summary>
    public void Hold()
    {
        _held = true;
    }

    /// <summary>
    /// Skip to the end: the reader (opening) or the shelf (closing).
    /// </summary>
    public void Skip()
    {
        if (IsPlaying)
        {
            Finish();
        }
    }

    /// <summary>
    /// Pose everything for one moment of the opening. Used for every frame, and by tests to draw single moments.
    /// </summary>
    /// <param name="moment">How far along the opening is, in milliseconds from 0 (on the shelf) to <see cref="Total"/> (the reader).</param>
    public void ShowAt(double moment)
    {
        // Until the layer has been laid out there is nowhere to put the book; keep it hidden rather than let it
        // flash at its untransformed size for a frame.
        Size room = _layer.Bounds.Size;
        if (room.Width <= 0 || room.Height <= 0)
        {
            _book.Opacity = 0;
            return;
        }

        _book.Opacity = 1;

        // Asked every frame, not once at the start: the book's binding to the work being opened may only catch up
        // after the opening has begun.
        bool scroll = IsScroll;

        double width = _book.Bounds.Width > 0 ? _book.Bounds.Width : _book.Width;
        double height = _book.Bounds.Height > 0 ? _book.Bounds.Height : _book.Height;
        Pose middle = Middle(room, width, height);
        Pose zoomed = Zoomed(room, width, height, scroll);

        Pose pose;
        double turn = 0;
        double shelfOpacity = 0;
        double layerOpacity = 1;
        double unrolled = 1;
        if (moment < LiftEnd)
        {
            double t = EaseOutCubic(moment / LiftEnd);
            pose = Pose.Lerp(OnShelf(room, width, height), middle, t);
            double share = moment / LiftEnd;
            shelfOpacity = share < TurnStart ? 1 : 1 - ((share - TurnStart) / (1 - TurnStart));
        }
        else if (moment < OpenEnd)
        {
            pose = middle;
            double opened = EaseInOut((moment - LiftEnd) / (OpenEnd - LiftEnd));
            turn = OpenAngle * opened;
            unrolled = opened;
        }
        else if (moment < ZoomEnd)
        {
            pose = Pose.Lerp(middle, zoomed, EaseInOut((moment - OpenEnd) / (ZoomEnd - OpenEnd)));
            turn = OpenAngle;
        }
        else
        {
            pose = zoomed;
            turn = OpenAngle;
            layerOpacity = _closing ? 1 : 1 - Math.Clamp((moment - ZoomEnd) / (Total - ZoomEnd), 0, 1);
        }

        _book.RenderTransform = new MatrixTransform(
            Matrix.CreateScale(pose.ScaleX, pose.ScaleY) * Matrix.CreateTranslation(pose.X, pose.Y));
        if (scroll)
        {
            // No cover swings: the closed scroll fades while the open one unrolls in its place. Until then the open
            // scroll stays hidden, since it is wider than the closed one and would show beside it.
            bool lifting = moment < LiftEnd;
            _turn.AngleY = 0;
            _coverFront.IsVisible = true;
            _coverInside.IsVisible = false;
            _cover.Opacity = lifting ? 1 : 1 - unrolled;
            _titlePage.Opacity = lifting ? 0 : Math.Clamp(unrolled * 2, 0, 1);
            _unroll.ScaleY = lifting ? MinUnrolled : MinUnrolled + ((1 - MinUnrolled) * unrolled);
        }
        else
        {
            _turn.AngleY = turn;
            _cover.Opacity = 1;
            _titlePage.Opacity = 1;
            _unroll.ScaleY = 1;

            // Past a quarter turn the cover shows its inside; Avalonia draws both faces, so the right one is chosen here.
            bool inside = turn < -90;
            _coverFront.IsVisible = !inside;
            _coverInside.IsVisible = inside;
        }

        _shelfView.Opacity = Math.Clamp(shelfOpacity, 0, 1);
        _layer.Opacity = layerOpacity;
    }

    /// <summary>
    /// Ease out: fast at first, gently arriving.
    /// </summary>
    /// <param name="t">Progress from 0 to 1.</param>
    /// <returns>The eased progress.</returns>
    private static double EaseOutCubic(double t)
    {
        double rest = 1 - Math.Clamp(t, 0, 1);
        return 1 - (rest * rest * rest);
    }

    /// <summary>
    /// Ease in and out: gentle at both ends, as a hand turns a cover.
    /// </summary>
    /// <param name="t">Progress from 0 to 1.</param>
    /// <returns>The eased progress.</returns>
    private static double EaseInOut(double t)
    {
        t = Math.Clamp(t, 0, 1);
        return t < 0.5 ? 4 * t * t * t : 1 - (Math.Pow((-2 * t) + 2, 3) / 2);
    }

    /// <summary>
    /// The book held up in the middle of the screen: as large as fits comfortably, never tiny on a big window.
    /// </summary>
    /// <param name="room">The layer's size.</param>
    /// <param name="width">The book's width.</param>
    /// <param name="height">The book's height.</param>
    /// <returns>The pose.</returns>
    private static Pose Middle(Size room, double width, double height)
    {
        double scale = Math.Clamp(Math.Min(room.Width * 0.62 / width, room.Height * 0.5 / height), 0.8, 2.4);
        return new Pose((room.Width - (width * scale)) / 2, (room.Height - (height * scale)) / 2, scale, scale);
    }

    /// <summary>
    /// The title page filling the screen, its middle on the screen's middle.
    /// </summary>
    /// <param name="room">The layer's size.</param>
    /// <param name="width">The book's width.</param>
    /// <param name="height">The book's height.</param>
    /// <param name="scroll">True for a scroll, which ends as the scroll reader shows it rather than zoomed in.</param>
    /// <returns>The pose.</returns>
    private static Pose Zoomed(Size room, double width, double height, bool scroll)
    {
        if (scroll)
        {
            // The whole scroll, as wide as the scroll reader draws it in the room under the back button
            // (ScrollReaderView.WidthFor) and with its top where the reader's starts, so the reader takes over
            // seamlessly.
            double across = ScrollReaderView.WidthFor(room.Width, room.Height - ScrollTop - 6);
            double size = across / ScrollWidth;
            return new Pose(((room.Width - across) / 2) - (ScrollLeft * size), ScrollTop, size, size);
        }

        // A book's title page lies 14 in from the spine and 6 from the other edges (the style file's Border.title-page).
        Thickness inset = new(14, 6, 6, 6);
        double pageWidth = width - inset.Left - inset.Right;
        double pageHeight = height - inset.Top - inset.Bottom;
        double pageMiddleX = inset.Left + (pageWidth / 2);
        double pageMiddleY = inset.Top + (pageHeight / 2);
        double scale = Math.Max(room.Width / pageWidth, room.Height / pageHeight) * 1.04;
        return new Pose((room.Width / 2) - (pageMiddleX * scale), (room.Height / 2) - (pageMiddleY * scale), scale, scale);
    }

    /// <summary>
    /// The moment to start from: the shelf when opening, the full title page when closing.
    /// </summary>
    /// <returns>The moment, in milliseconds.</returns>
    private double StartMoment()
    {
        if (_plain)
        {
            return ZoomEnd;
        }

        // Closing starts from the full title page, not from the reveal: the reader is already gone.
        return _closing ? ZoomEnd : 0;
    }

    /// <summary>
    /// The book exactly over its picture on the shelf, so it seems to lift straight off it.
    /// </summary>
    /// <param name="room">The layer's size.</param>
    /// <param name="width">The book's width.</param>
    /// <param name="height">The book's height.</param>
    /// <returns>The pose; a small book low in the middle when the shelf is not on screen.</returns>
    private Pose OnShelf(Size room, double width, double height)
    {
        _spot ??= _findOnShelf();
        if (_spot is { } spot && spot.Width > 0)
        {
            return new Pose(spot.X, spot.Y, spot.Width / width, spot.Height / height);
        }

        double scale = 0.5;
        return new Pose((room.Width - (width * scale)) / 2, room.Height - (height * scale) - 40, scale, scale);
    }

    /// <summary>Ask for the next frame.</summary>
    private void RequestFrame()
    {
        TopLevel.GetTopLevel(_layer)?.RequestAnimationFrame(OnFrame);
    }

    /// <summary>
    /// Draw the next frame, timed from the first.
    /// </summary>
    /// <param name="now">The frame's time.</param>
    private void OnFrame(TimeSpan now)
    {
        if (!IsPlaying || _held)
        {
            return;
        }

        _start ??= now;
        double elapsed = (now - _start.Value).TotalMilliseconds;
        double moment;
        bool finished;
        if (_plain)
        {
            moment = ZoomEnd + (elapsed / PlainFade * (Total - ZoomEnd));
            finished = moment >= Total;
        }
        else if (_closing || !IsScroll)
        {
            moment = _closing ? ZoomEnd - elapsed : elapsed;
            finished = _closing ? moment <= 0 : moment >= Total;
        }
        else
        {
            // A scroll stops once unrolled so its title page can be read, then goes on as before.
            moment = elapsed < OpenEnd ? elapsed : Math.Max(OpenEnd, elapsed - ScrollTitleHold);
            finished = moment >= Total;
        }

        if (finished)
        {
            Finish();
            return;
        }

        ShowAt(moment);
        RequestFrame();
    }

    /// <summary>
    /// Gets a value indicating whether the work being opened is a scroll; asked when needed, since the book's binding
    /// to the work may only catch up after the opening has begun.
    /// </summary>
    private bool IsScroll => _book.DataContext is WorkTileViewModel { IsScroll: true };

    /// <summary>Hide the layer, put everything back for next time, and say it is done.</summary>
    private void Finish()
    {
        Action? done = _done;
        _done = null;
        _start = null;
        _held = false;
        _spot = null;
        _layer.IsVisible = false;
        _layer.Opacity = 1;
        done?.Invoke();
    }

    /// <summary>
    /// Where the book is and how large: its top left and its scale across and down (the shelf picture is narrower
    /// for its height than the book, so the two can differ while it lifts).
    /// </summary>
    /// <param name="X">The book's left edge.</param>
    /// <param name="Y">The book's top edge.</param>
    /// <param name="ScaleX">The scale across.</param>
    /// <param name="ScaleY">The scale down.</param>
    private readonly record struct Pose(double X, double Y, double ScaleX, double ScaleY)
    {
        /// <summary>
        /// The pose part way between two others.
        /// </summary>
        /// <param name="from">The first pose.</param>
        /// <param name="to">The second pose.</param>
        /// <param name="t">How far from the first to the second, from 0 to 1.</param>
        /// <returns>The pose between them.</returns>
        public static Pose Lerp(Pose from, Pose to, double t)
        {
            return new Pose(
                from.X + ((to.X - from.X) * t),
                from.Y + ((to.Y - from.Y) * t),
                from.ScaleX + ((to.ScaleX - from.ScaleX) * t),
                from.ScaleY + ((to.ScaleY - from.ScaleY) * t));
        }
    }
}
