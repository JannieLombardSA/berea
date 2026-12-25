// INITIAL TEXT: a paragraph whose first letter is a large red initial, as in printed books of the 1500s and 1600s.
// Used for the answers in the readers and the feed, and for a shared letter. The letter's size, font and colour come
// from the style file; a scroll's text has no initial (HasInitial off).
//
// A paragraph can also be chosen from, sentence by sentence (IsSelectable): a long press on a sentence chooses it,
// and while anything is chosen a tap chooses or lets go of another (ViewModels/TextSelection holds the choice). A
// chosen sentence is underlined as a reader of the 1600s marked his book: an uneven stroke of ink under each of its
// lines, never quite straight and never twice the same, and a pointing hand (a manicule) in the margin beside its
// first line. The ink, the hand's shape and the long press's timing are set in the style file and below. The ink is
// drawn with the text; the hands, which stand outside the text, by the margin around it (MarginHands).

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using Berea.App.ViewModels;
using Berea.Core.Text;

namespace Berea.App.Controls;

/// <summary>
/// A paragraph that opens with a large initial letter, and whose sentences can be chosen with a long press.
/// </summary>
public sealed class InitialTextBlock : TextBlock
{
    /// <summary>Defines the <see cref="Paragraph"/> property.</summary>
    public static readonly StyledProperty<string?> ParagraphProperty =
        AvaloniaProperty.Register<InitialTextBlock, string?>(nameof(Paragraph));

    /// <summary>Defines the <see cref="InitialBrush"/> property.</summary>
    public static readonly StyledProperty<IBrush?> InitialBrushProperty =
        AvaloniaProperty.Register<InitialTextBlock, IBrush?>(nameof(InitialBrush));

    /// <summary>Defines the <see cref="InitialFontFamily"/> property.</summary>
    public static readonly StyledProperty<FontFamily?> InitialFontFamilyProperty =
        AvaloniaProperty.Register<InitialTextBlock, FontFamily?>(nameof(InitialFontFamily));

    /// <summary>Defines the <see cref="InitialFontSize"/> property.</summary>
    public static readonly StyledProperty<double> InitialFontSizeProperty =
        AvaloniaProperty.Register<InitialTextBlock, double>(nameof(InitialFontSize), defaultValue: 40);

    /// <summary>Defines the <see cref="HasInitial"/> property.</summary>
    public static readonly StyledProperty<bool> HasInitialProperty =
        AvaloniaProperty.Register<InitialTextBlock, bool>(nameof(HasInitial), defaultValue: true);

    /// <summary>Defines the <see cref="IsSelectable"/> property.</summary>
    public static readonly StyledProperty<bool> IsSelectableProperty =
        AvaloniaProperty.Register<InitialTextBlock, bool>(nameof(IsSelectable));

    /// <summary>Defines the <see cref="SelectionOwner"/> property.</summary>
    public static readonly StyledProperty<object?> SelectionOwnerProperty =
        AvaloniaProperty.Register<InitialTextBlock, object?>(nameof(SelectionOwner));

    /// <summary>Defines the <see cref="SelectionSource"/> property.</summary>
    public static readonly StyledProperty<string?> SelectionSourceProperty =
        AvaloniaProperty.Register<InitialTextBlock, string?>(nameof(SelectionSource));

    /// <summary>Defines the <see cref="SelectionLetter"/> property.</summary>
    public static readonly StyledProperty<LetterViewModel?> SelectionLetterProperty =
        AvaloniaProperty.Register<InitialTextBlock, LetterViewModel?>(nameof(SelectionLetter));

    /// <summary>Defines the <see cref="MarkBrush"/> property.</summary>
    public static readonly StyledProperty<IBrush?> MarkBrushProperty =
        AvaloniaProperty.Register<InitialTextBlock, IBrush?>(nameof(MarkBrush));

    /// <summary>Defines the <see cref="HandGeometry"/> property.</summary>
    public static readonly StyledProperty<Geometry?> HandGeometryProperty =
        AvaloniaProperty.Register<InitialTextBlock, Geometry?>(nameof(HandGeometry));

    /// <summary>
    /// How long a finger must rest on a sentence to choose it: half a second, the long press Android itself uses
    /// (ViewConfiguration's long-press timeout is 400 to 500 ms), so it feels like any other app's.
    /// </summary>
    internal static readonly TimeSpan HoldDelay = TimeSpan.FromMilliseconds(500);

    /// <summary>
    /// How far a finger may drift, in device-independent pixels, and still be pressing rather than scrolling.
    /// </summary>
    private const double MoveTolerance = 10;

    /// <summary>How thick the ink is for each pixel of the font's size.</summary>
    private const double InkPerFontSize = 0.075;

    /// <summary>How far under the line's baseline the ink lies, for each pixel of the font's size.</summary>
    private const double InkDropPerFontSize = 0.2;

    /// <summary>How wide the pointing hand is drawn, for each pixel of the font's size.</summary>
    private const double HandPerFontSize = 1.05;

    /// <summary>The gap between the hand's fingertip and the text, for each pixel of the font's size.</summary>
    private const double HandGapPerFontSize = 0.2;

    /// <summary>
    /// Counts presses, so a wait for a long press that outlives its press (the finger lifted or moved, another press
    /// began) knows it is no longer wanted.
    /// </summary>
    private int _press;

    /// <summary>Where the finger or mouse went down, in this control's coordinates.</summary>
    private Point _pressPoint;

    /// <summary>Whether a finger or mouse button is down on the text.</summary>
    private bool _pressed;

    /// <summary>Whether the press lasted long enough to choose a sentence.</summary>
    private bool _held;

    /// <summary>The choice this control listens to while it is on screen.</summary>
    private TextSelection? _selection;

    /// <summary>Where the text was last drawn from (inside the padding), so a press is matched to the right letter.</summary>
    private Point _origin;


    /// <summary>Gets or sets the paragraph; its first letter becomes the initial.</summary>
    public string? Paragraph
    {
        get => GetValue(ParagraphProperty);
        set => SetValue(ParagraphProperty, value);
    }

    /// <summary>Gets or sets the initial's colour.</summary>
    public IBrush? InitialBrush
    {
        get => GetValue(InitialBrushProperty);
        set => SetValue(InitialBrushProperty, value);
    }

    /// <summary>Gets or sets the initial's typeface.</summary>
    public FontFamily? InitialFontFamily
    {
        get => GetValue(InitialFontFamilyProperty);
        set => SetValue(InitialFontFamilyProperty, value);
    }

    /// <summary>Gets or sets the initial's size.</summary>
    public double InitialFontSize
    {
        get => GetValue(InitialFontSizeProperty);
        set => SetValue(InitialFontSizeProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the first letter is drawn as an initial (not on a scroll).</summary>
    public bool HasInitial
    {
        get => GetValue(HasInitialProperty);
        set => SetValue(HasInitialProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether sentences can be chosen with a long press.</summary>
    public bool IsSelectable
    {
        get => GetValue(IsSelectableProperty);
        set => SetValue(IsSelectableProperty, value);
    }

    /// <summary>Gets or sets what the paragraph belongs to (its passage), so its chosen sentences are known as its own.</summary>
    public object? SelectionOwner
    {
        get => GetValue(SelectionOwnerProperty);
        set => SetValue(SelectionOwnerProperty, value);
    }

    /// <summary>Gets or sets where the paragraph comes from, shown under shared words.</summary>
    public string? SelectionSource
    {
        get => GetValue(SelectionSourceProperty);
        set => SetValue(SelectionSourceProperty, value);
    }

    /// <summary>Gets or sets the passage's letter on a scroll, so chosen words are shared as a letter; otherwise null.</summary>
    public LetterViewModel? SelectionLetter
    {
        get => GetValue(SelectionLetterProperty);
        set => SetValue(SelectionLetterProperty, value);
    }

    /// <summary>Gets or sets the ink of the underline and the hand.</summary>
    public IBrush? MarkBrush
    {
        get => GetValue(MarkBrushProperty);
        set => SetValue(MarkBrushProperty, value);
    }

    /// <summary>Gets or sets the pointing hand's outline, pointing right (style file, Manicule).</summary>
    public Geometry? HandGeometry
    {
        get => GetValue(HandGeometryProperty);
        set => SetValue(HandGeometryProperty, value);
    }

    /// <summary>
    /// Draw the text, then the marks under the chosen sentences.
    /// </summary>
    /// <param name="context">Where to draw.</param>
    /// <param name="origin">Where the text starts.</param>
    protected override void RenderTextLayout(DrawingContext context, Point origin)
    {
        base.RenderTextLayout(context, origin);
        _origin = origin;
        if (!IsSelectable || MarkBrush is not { } ink || _selection is null)
        {
            return;
        }

        IReadOnlyList<SentenceSpan> chosen = _selection.ChosenIn(SelectionOwner, Paragraph);
        if (chosen.Count == 0)
        {
            return;
        }

        TextLayout layout = TextLayout;
        Pen pen = new(ink, Math.Max(1.1, FontSize * InkPerFontSize), lineCap: PenLineCap.Round);
        foreach (SentenceSpan sentence in chosen)
        {
            foreach (TextLine line in layout.TextLines)
            {
                int start = Math.Max(sentence.Start, line.FirstTextSourceIndex);
                int end = Math.Min(sentence.End, line.FirstTextSourceIndex + line.Length);
                if (!TrimmedRange(ref start, ref end) || !LineSpan(layout, start, end, out Rect area))
                {
                    continue;
                }

                double baseline = origin.Y + area.Top + line.Baseline;
                double left = origin.X + area.Left;
                DrawInk(context, pen, left, origin.X + area.Right, baseline + (FontSize * InkDropPerFontSize),
                    (sentence.Start * 31) + line.FirstTextSourceIndex);
            }
        }
    }

    /// <summary>
    /// Draw the pointing hands, one beside the first line of each chosen sentence. Called by the margin around this
    /// text (MarginHands), because a text block draws nothing outside its text, and the hands stand in the margin.
    /// </summary>
    /// <param name="context">Where to draw, in this control's coordinates.</param>
    /// <param name="room">How much room the margin has to the left of this control.</param>
    internal void DrawHands(DrawingContext context, double room)
    {
        if (!IsSelectable || MarkBrush is not { } ink || _selection is null)
        {
            return;
        }

        TextLayout layout = TextLayout;
        foreach (SentenceSpan sentence in _selection.ChosenIn(SelectionOwner, Paragraph))
        {
            foreach (TextLine line in layout.TextLines)
            {
                int start = Math.Max(sentence.Start, line.FirstTextSourceIndex);
                int end = Math.Min(sentence.End, line.FirstTextSourceIndex + line.Length);
                if (TrimmedRange(ref start, ref end) && LineSpan(layout, start, end, out Rect area))
                {
                    DrawHand(context, ink, _origin.Y + area.Top + line.Baseline - (FontSize * 0.33), room + _origin.X);
                    break;
                }
            }
        }
    }

    /// <summary>
    /// Choose the sentence at a point, as a long press or a tap does; for the tests, which cannot hold a finger down.
    /// </summary>
    /// <param name="point">The point, in this control's coordinates.</param>
    /// <returns>True when the point lay on the text and a sentence was chosen or let go.</returns>
    internal bool ToggleAt(Point point)
    {
        if (!IsSelectable || SelectionOwner is null || string.IsNullOrEmpty(Paragraph) || TextSelection.Current is not { } selection)
        {
            return false;
        }

        TextHitTestResult hit = TextLayout.HitTestPoint(new Point(point.X - _origin.X, point.Y - _origin.Y));
        if (!hit.IsInside)
        {
            return false;
        }

        selection.Toggle(SelectionOwner, Paragraph, SelectionSource ?? string.Empty, SelectionLetter, hit.TextPosition);
        return true;
    }

    /// <summary>
    /// Where a character of the paragraph stands, for the tests, which press on a sentence as a finger would.
    /// </summary>
    /// <param name="index">The character's index.</param>
    /// <returns>The middle of the character, in this control's coordinates.</returns>
    internal Point PointOf(int index)
    {
        Rect letter = TextLayout.HitTestTextPosition(index);
        return new Point(_origin.X + letter.Center.X, _origin.Y + letter.Center.Y);
    }

    /// <summary>
    /// Rebuild the text when the paragraph or the initial's look changes.
    /// </summary>
    /// <param name="change">Which property changed.</param>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ParagraphProperty || change.Property == InitialBrushProperty
            || change.Property == InitialFontFamilyProperty || change.Property == InitialFontSizeProperty
            || change.Property == HasInitialProperty)
        {
            Build();
        }
        else if (change.Property == SelectionOwnerProperty || change.Property == MarkBrushProperty)
        {
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Listen to the choice while on screen, so the marks follow it.
    /// </summary>
    /// <param name="e">Not used.</param>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _selection = TextSelection.Current;
        if (_selection is not null)
        {
            _selection.Changed += OnSelectionChanged;
        }

    }

    /// <summary>
    /// Stop listening once off screen, so a page that is gone is not kept alive by the choice.
    /// </summary>
    /// <param name="e">Not used.</param>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        if (_selection is not null)
        {
            _selection.Changed -= OnSelectionChanged;
            _selection = null;
        }

        CancelPress();
    }

    /// <summary>
    /// A finger or the left mouse button goes down: start waiting for a long press.
    /// </summary>
    /// <param name="e">Where, and with what.</param>
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!IsSelectable || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            return;
        }

        CancelPress();
        _pressPoint = e.GetPosition(this);
        _pressed = true;
        _ = WaitForHoldAsync(_press);
    }

    /// <summary>
    /// A finger that moves is scrolling, not pressing: stop waiting.
    /// </summary>
    /// <param name="e">Where the finger is now.</param>
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_pressed && Distance(e.GetPosition(this), _pressPoint) > MoveTolerance)
        {
            CancelPress();
        }
    }

    /// <summary>
    /// The finger lifts. After a long press nothing more happens; a short tap while something is chosen chooses or
    /// lets go of the sentence under it.
    /// </summary>
    /// <param name="e">Where.</param>
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (!_pressed)
        {
            return;
        }

        bool held = _held;
        CancelPress();
        if (held)
        {
            // The long press already chose the sentence; the shell must not take the lift for a tap beside the text.
            e.Handled = true;
        }
        else if (TextSelection.Current is { HasSelection: true } && ToggleAt(_pressPoint))
        {
            e.Handled = true;
        }
    }

    /// <summary>
    /// The press was taken over (a scroll started): stop waiting.
    /// </summary>
    /// <param name="e">Not used.</param>
    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        CancelPress();
    }

    /// <summary>
    /// The distance between two points.
    /// </summary>
    /// <param name="a">One point.</param>
    /// <param name="b">The other.</param>
    /// <returns>How far apart they are.</returns>
    private static double Distance(Point a, Point b)
    {
        Vector apart = a - b;
        return Math.Sqrt((apart.X * apart.X) + (apart.Y * apart.Y));
    }

    /// <summary>
    /// Leave the spaces at either end out of a part of a sentence, so the ink does not run under them.
    /// </summary>
    /// <param name="start">The part's first character; moved past spaces.</param>
    /// <param name="end">Just past its last character; moved back before spaces.</param>
    /// <returns>True when anything but spaces is left.</returns>
    private bool TrimmedRange(ref int start, ref int end)
    {
        string text = Paragraph ?? string.Empty;
        end = Math.Min(end, text.Length);
        while (start < end && char.IsWhiteSpace(text[start]))
        {
            start++;
        }

        while (end > start && char.IsWhiteSpace(text[end - 1]))
        {
            end--;
        }

        return end > start;
    }

    /// <summary>
    /// The area a part of one line takes.
    /// </summary>
    /// <param name="layout">The laid-out text.</param>
    /// <param name="start">The part's first character.</param>
    /// <param name="end">Just past its last character.</param>
    /// <param name="area">The area, in the text's own coordinates.</param>
    /// <returns>True when the part has an area.</returns>
    private static bool LineSpan(TextLayout layout, int start, int end, out Rect area)
    {
        area = default;
        bool found = false;
        foreach (Rect part in layout.HitTestTextRange(start, end - start))
        {
            area = found ? area.Union(part) : part;
            found = true;
        }

        return found && area.Width > 0;
    }

    /// <summary>
    /// A number between -1 and 1 that is always the same for the same seed and step, so the ink keeps its shape each
    /// time the text is drawn, and differs from line to line.
    /// </summary>
    /// <param name="seed">The line's own number.</param>
    /// <param name="step">Which point of the line.</param>
    /// <returns>The number.</returns>
    private static double Wobble(int seed, int step)
    {
        uint mixed = unchecked(((uint)seed * 2654435761u) ^ ((uint)step * 40503u));
        mixed ^= mixed >> 13;
        mixed = unchecked(mixed * 1274126177u);
        return ((mixed % 2001) / 1000.0) - 1.0;
    }

    /// <summary>
    /// Draw one uneven stroke of ink under a line: it starts and ends a little off the straight, as a quill does.
    /// </summary>
    /// <param name="context">Where to draw.</param>
    /// <param name="pen">The ink.</param>
    /// <param name="left">Where the words on the line begin.</param>
    /// <param name="right">Where they end.</param>
    /// <param name="y">The stroke's height.</param>
    /// <param name="seed">The line's own number, which shapes its stroke.</param>
    private static void DrawInk(DrawingContext context, Pen pen, double left, double right, double y, int seed)
    {
        double rise = pen.Thickness * 0.9;
        double width = right - left;
        StreamGeometry stroke = new();
        using (StreamGeometryContext path = stroke.Open())
        {
            path.BeginFigure(new Point(left - 1 + Wobble(seed, 1), y + (Wobble(seed, 2) * rise)), false);
            path.CubicBezierTo(
                new Point(left + (width * 0.33), y + (Wobble(seed, 3) * rise)),
                new Point(left + (width * 0.66), y + (Wobble(seed, 4) * rise)),
                new Point(right + 1 + Wobble(seed, 5), y + (Wobble(seed, 6) * rise)));
            path.EndFigure(false);
        }

        context.DrawGeometry(null, pen, stroke);
    }

    /// <summary>
    /// Draw the pointing hand in the margin, its fingertip just short of the text, beside a sentence's first line.
    /// </summary>
    /// <param name="context">Where to draw.</param>
    /// <param name="ink">The ink.</param>
    /// <param name="middle">The height the hand points at: the middle of the line's small letters.</param>
    /// <param name="room">How much room there is to the left of the text.</param>
    private void DrawHand(DrawingContext context, IBrush ink, double middle, double room)
    {
        if (HandGeometry is not { } hand || hand.Bounds.Width <= 0)
        {
            return;
        }

        // The hand is drawn in the room the text keeps on its left (its padding, style file); where that room is small
        // (a narrow phone) the hand is drawn smaller rather than cut off.
        Rect shape = hand.Bounds;
        double gap = FontSize * HandGapPerFontSize;
        double width = Math.Min(FontSize * HandPerFontSize, room - gap - 1);
        if (width < 6)
        {
            return;
        }

        double scale = width / shape.Width;
        double right = _origin.X - gap;
        // Nested, so the innermost applies first: the fingertip to the origin, then the size, then its place.
        using (context.PushTransform(Matrix.CreateTranslation(right, middle)))
        using (context.PushTransform(Matrix.CreateScale(scale, scale)))
        using (context.PushTransform(Matrix.CreateTranslation(-shape.Right, -shape.Center.Y)))
        {
            context.DrawGeometry(null, new Pen(ink, 1.3 / scale, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round), hand);
        }
    }

    /// <summary>
    /// Wait for the long press; if the finger is still resting on the sentence after <see cref="HoldDelay"/>, choose
    /// it. The wait goes back to the screen's own thread before anything is chosen.
    /// </summary>
    /// <param name="press">The press waited for; a later press, a lift or a move makes it stale.</param>
    /// <returns>A task that finishes when the wait is over.</returns>
    private async Task WaitForHoldAsync(int press)
    {
        await Task.Delay(HoldDelay).ConfigureAwait(true);
        if (_pressed && press == _press)
        {
            _held = ToggleAt(_pressPoint);
        }
    }

    /// <summary>
    /// Stop waiting for a long press.
    /// </summary>
    private void CancelPress()
    {
        _press++;
        _pressed = false;
        _held = false;
    }

    /// <summary>
    /// The choice changed: draw the marks again.
    /// </summary>
    /// <param name="sender">The choice.</param>
    /// <param name="e">Not used.</param>
    private void OnSelectionChanged(object? sender, EventArgs e)
    {
        InvalidateVisual();
        (Parent as MarginHands)?.InvalidateVisual();
    }

    /// <summary>
    /// Split the paragraph into the initial and the rest, as two runs; or one run, without an initial.
    /// </summary>
    private void Build()
    {
        Inlines ??= [];
        Inlines.Clear();
        if (string.IsNullOrEmpty(Paragraph))
        {
            return;
        }

        if (!HasInitial)
        {
            Inlines.Add(new Run(Paragraph));
            return;
        }

        Run initial = new(Paragraph[..1]) { FontSize = InitialFontSize, BaselineAlignment = BaselineAlignment.Baseline };
        if (InitialBrush is { } brush)
        {
            initial.Foreground = brush;
        }

        if (InitialFontFamily is { } font)
        {
            initial.FontFamily = font;
        }

        Inlines.Add(initial);
        Inlines.Add(new Run(Paragraph[1..]));
    }
}
