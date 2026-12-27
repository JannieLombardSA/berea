// CARD FRAME: every card in Berea, drawn like a page of an old printed book. It draws the whole card itself (a
// Decorator, because Border's own drawing cannot be extended): the card's face and outer gilt rule, then, in the
// order a binder or printer would: the paper or leather grain, a second gilt rule inside the outer one (a double
// rule), a gold-tooled dotted line, a small corner piece in each corner and, on the feed's cards, an ornament band
// (headpiece) at the top. The look is the same in both themes; only the colours change, which come from the style
// file (docs/STANDARD.md, section 8), so this file holds shapes only, never a colour.
//
// The Vlugskrif's cards are printed pamphlets rather than bound books (IsPrinted): a 1600s title page had no gilt or
// tooling but a printed border: a thick rule with a thin one inside it, square at the corners, with a printer's
// flower (fleuron) in each corner, in the same ink as the text. The headpiece stays, printed in that ink.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Berea.App.Controls;

/// <summary>
/// A card with the old-book frame.
/// </summary>
public sealed class CardFrame : Decorator
{
    /// <summary>Defines the <see cref="Background"/> property.</summary>
    public static readonly StyledProperty<IBrush?> BackgroundProperty = Border.BackgroundProperty.AddOwner<CardFrame>();

    /// <summary>Defines the <see cref="BorderBrush"/> property.</summary>
    public static readonly StyledProperty<IBrush?> BorderBrushProperty = Border.BorderBrushProperty.AddOwner<CardFrame>();

    /// <summary>Defines the <see cref="BorderThickness"/> property.</summary>
    public static readonly StyledProperty<Thickness> BorderThicknessProperty =
        Border.BorderThicknessProperty.AddOwner<CardFrame>();

    /// <summary>Defines the <see cref="CornerRadius"/> property.</summary>
    public static readonly StyledProperty<CornerRadius> CornerRadiusProperty =
        Border.CornerRadiusProperty.AddOwner<CardFrame>();

    /// <summary>Defines the <see cref="OrnamentBrush"/> property.</summary>
    public static readonly StyledProperty<IBrush?> OrnamentBrushProperty =
        AvaloniaProperty.Register<CardFrame, IBrush?>(nameof(OrnamentBrush));

    /// <summary>Defines the <see cref="GrainBrush"/> property.</summary>
    public static readonly StyledProperty<IBrush?> GrainBrushProperty =
        AvaloniaProperty.Register<CardFrame, IBrush?>(nameof(GrainBrush));

    /// <summary>Defines the <see cref="Headpiece"/> property.</summary>
    public static readonly StyledProperty<Geometry?> HeadpieceProperty =
        AvaloniaProperty.Register<CardFrame, Geometry?>(nameof(Headpiece));

    /// <summary>Defines the <see cref="ShowOrnaments"/> property.</summary>
    public static readonly StyledProperty<bool> ShowOrnamentsProperty =
        AvaloniaProperty.Register<CardFrame, bool>(nameof(ShowOrnaments), defaultValue: true);

    /// <summary>Defines the <see cref="IsPrinted"/> property.</summary>
    public static readonly StyledProperty<bool> IsPrintedProperty =
        AvaloniaProperty.Register<CardFrame, bool>(nameof(IsPrinted));

    /// <summary>How far inside the outer border the thin rule of a printed border runs.</summary>
    private const double PrintedRuleInset = 6;

    /// <summary>The size of a printer's flower in a printed border's corner.</summary>
    private const double FleuronSize = 13;

    /// <summary>
    /// A printer's flower: four leaves round a centre, as cast in type and set in the corners of a border.
    /// Drawn in a 10 by 10 box.
    /// </summary>
    private static readonly Geometry Fleuron = Geometry.Parse(
        "M5,0.6 C6.4,2 6.4,3.4 5,4.2 C3.6,3.4 3.6,2 5,0.6 Z M5,9.4 C6.4,8 6.4,6.6 5,5.8 C3.6,6.6 3.6,8 5,9.4 Z "
        + "M0.6,5 C2,3.6 3.4,3.6 4.2,5 C3.4,6.4 2,6.4 0.6,5 Z M9.4,5 C8,3.6 6.6,3.6 5.8,5 C6.6,6.4 8,6.4 9.4,5 Z "
        + "M5,5 m-0.8,0 a0.8,0.8 0 1 0 1.6,0 a0.8,0.8 0 1 0 -1.6,0 Z");

    /// <summary>How far inside the outer border the second gilt rule runs.</summary>
    private const double InnerRuleInset = 5;

    /// <summary>How far inside the outer border the gold-tooled dotted line runs.</summary>
    private const double ToolingInset = 9;

    /// <summary>The size of a corner piece.</summary>
    private const double CornerSize = 18;

    /// <summary>How far a corner piece sits from the card's edge.</summary>
    private const double CornerInset = 7;

    /// <summary>The headpiece's width; its height follows the geometry's own proportions.</summary>
    private const double HeadpieceWidth = 64;

    /// <summary>The headpiece's distance from the top edge.</summary>
    private const double HeadpieceTop = 12;

    /// <summary>
    /// One corner piece, for the top-left corner, in a 18 x 18 square: two quarter curls and a dot. The other
    /// corners are the same piece mirrored.
    /// </summary>
    private static readonly Geometry Corner =
        Geometry.Parse("M1,17 V7 A6,6 0 0 1 7,1 H17 M4.5,14 V8.5 A4,4 0 0 1 8.5,4.5 H14 M6.2,6.2 m-1.3,0 a1.3,1.3 0 1 0 2.6,0 a1.3,1.3 0 1 0 -2.6,0");

    /// <summary>
    /// Create the card frame. Ornaments are drawn on every change of size or colour.
    /// </summary>
    static CardFrame()
    {
        AffectsRender<CardFrame>(BackgroundProperty, BorderBrushProperty, BorderThicknessProperty, CornerRadiusProperty,
            OrnamentBrushProperty, GrainBrushProperty, HeadpieceProperty, ShowOrnamentsProperty, IsPrintedProperty);
        AffectsMeasure<CardFrame>(BorderThicknessProperty);
    }

    /// <summary>Gets or sets the card's face.</summary>
    public IBrush? Background
    {
        get => GetValue(BackgroundProperty);
        set => SetValue(BackgroundProperty, value);
    }

    /// <summary>Gets or sets the outer rule's colour.</summary>
    public IBrush? BorderBrush
    {
        get => GetValue(BorderBrushProperty);
        set => SetValue(BorderBrushProperty, value);
    }

    /// <summary>Gets or sets the outer rule's width; the left value is used all round.</summary>
    public Thickness BorderThickness
    {
        get => GetValue(BorderThicknessProperty);
        set => SetValue(BorderThicknessProperty, value);
    }

    /// <summary>Gets or sets the card's corner rounding; the top-left value is used all round.</summary>
    public CornerRadius CornerRadius
    {
        get => GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>Gets or sets the gilt of the rules, tooling, corner pieces and headpiece.</summary>
    public IBrush? OrnamentBrush
    {
        get => GetValue(OrnamentBrushProperty);
        set => SetValue(OrnamentBrushProperty, value);
    }

    /// <summary>Gets or sets the paper or leather grain laid over the card's background.</summary>
    public IBrush? GrainBrush
    {
        get => GetValue(GrainBrushProperty);
        set => SetValue(GrainBrushProperty, value);
    }

    /// <summary>Gets or sets the ornament band drawn at the top; null for none.</summary>
    public Geometry? Headpiece
    {
        get => GetValue(HeadpieceProperty);
        set => SetValue(HeadpieceProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the rules, tooling and corner pieces are drawn.</summary>
    public bool ShowOrnaments
    {
        get => GetValue(ShowOrnamentsProperty);
        set => SetValue(ShowOrnamentsProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the card is a printed pamphlet (a printed border with fleurons) rather
    /// than a bound book (gilt rules, tooling and corner pieces).
    /// </summary>
    public bool IsPrinted
    {
        get => GetValue(IsPrintedProperty);
        set => SetValue(IsPrintedProperty, value);
    }

    /// <summary>
    /// Draw the card: its face, the grain, the outer rule, then the ornaments. The content is drawn afterwards, on
    /// top, and sits inside the padding, clear of the ornaments.
    /// </summary>
    /// <param name="context">Where to draw.</param>
    public override void Render(DrawingContext context)
    {
        base.Render(context);
        double edge = BorderThickness.Left;
        Rect bounds = new(Bounds.Size);
        double radius = CornerRadius.TopLeft;
        RoundedRect face = new(bounds.Deflate(edge / 2), Math.Max(0, radius - (edge / 2)));

        context.DrawRectangle(Background, null, face);
        GrainPainter.Paint(context, GrainBrush, face);

        if (BorderBrush is { } outer && edge > 0)
        {
            context.DrawRectangle(null, new Pen(outer, edge), face);
        }

        if (!ShowOrnaments || OrnamentBrush is not { } gilt)
        {
            return;
        }

        if (IsPrinted)
        {
            DrawPrintedBorder(context, gilt, bounds);
            if (Headpiece is { } printedHead)
            {
                DrawHeadpiece(context, gilt, printedHead, bounds);
            }

            return;
        }

        Pen rule = new(gilt, 0.9);
        context.DrawRectangle(null, rule, new RoundedRect(bounds.Deflate(InnerRuleInset), Math.Max(0, radius - InnerRuleInset)));
        Pen tooling = new(gilt, 0.8, new DashStyle([0.1, 3.2], 0), PenLineCap.Round);
        context.DrawRectangle(null, tooling, new RoundedRect(bounds.Deflate(ToolingInset), Math.Max(0, radius - ToolingInset)));

        DrawCorners(context, new Pen(gilt, 1.1), bounds);
        if (Headpiece is { } headpiece)
        {
            DrawHeadpiece(context, gilt, headpiece, bounds);
        }
    }

    /// <summary>
    /// Leave room for the outer rule around the padding and the content.
    /// </summary>
    /// <param name="availableSize">The room offered.</param>
    /// <returns>The room the card needs.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        Thickness rule = BorderThickness;
        Size inner = base.MeasureOverride(availableSize.Deflate(rule));
        return inner.Inflate(rule);
    }

    /// <summary>
    /// Place the content inside the outer rule and the padding.
    /// </summary>
    /// <param name="finalSize">The card's size.</param>
    /// <returns>The size used.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        Thickness rule = BorderThickness;
        Child?.Arrange(new Rect(finalSize).Deflate(rule).Deflate(Padding));
        return finalSize;
    }

    /// <summary>
    /// Draw a corner piece in each corner, mirrored so each curls into its own corner.
    /// </summary>
    /// <param name="context">Where to draw.</param>
    /// <param name="pen">The gilt line.</param>
    /// <param name="bounds">The card's area.</param>
    private static void DrawCorners(DrawingContext context, Pen pen, Rect bounds)
    {
        double right = bounds.Width - CornerInset;
        double bottom = bounds.Height - CornerInset;
        (double X, double Y, double ScaleX, double ScaleY)[] corners =
        [
            (CornerInset, CornerInset, 1, 1),
            (right, CornerInset, -1, 1),
            (CornerInset, bottom, 1, -1),
            (right, bottom, -1, -1),
        ];
        foreach ((double x, double y, double scaleX, double scaleY) in corners)
        {
            Matrix place = Matrix.CreateScale(scaleX, scaleY) * Matrix.CreateTranslation(x, y);
            using (context.PushTransform(place))
            {
                context.DrawGeometry(null, pen, Corner);
            }
        }
    }

    /// <summary>
    /// Draw a printed border inside the outer rule: a thin rule, square at the corners, and a printer's flower in each
    /// corner between the two rules.
    /// </summary>
    /// <param name="context">Where to draw.</param>
    /// <param name="ink">The printer's ink.</param>
    /// <param name="bounds">The card's bounds.</param>
    private static void DrawPrintedBorder(DrawingContext context, IBrush ink, Rect bounds)
    {
        context.DrawRectangle(null, new Pen(ink, 0.9), bounds.Deflate(PrintedRuleInset));
        double scale = FleuronSize / 10;
        double inset = PrintedRuleInset + 3;
        double right = bounds.Width - inset - FleuronSize;
        double bottom = bounds.Height - inset - FleuronSize;
        foreach ((double x, double y) in new[] { (inset, inset), (right, inset), (inset, bottom), (right, bottom) })
        {
            using (context.PushTransform(Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(x, y)))
            {
                context.DrawGeometry(ink, null, Fleuron);
            }
        }
    }

    /// <summary>
    /// Draw the headpiece centred at the top, scaled to its set width.
    /// </summary>
    /// <param name="context">Where to draw.</param>
    /// <param name="gilt">The ornament colour.</param>
    /// <param name="headpiece">The ornament's shape.</param>
    /// <param name="bounds">The card's area.</param>
    private static void DrawHeadpiece(DrawingContext context, IBrush gilt, Geometry headpiece, Rect bounds)
    {
        Rect shape = headpiece.Bounds;
        if (shape.Width <= 0)
        {
            return;
        }

        double scale = HeadpieceWidth / shape.Width;
        double left = (bounds.Width - HeadpieceWidth) / 2;
        Matrix place = Matrix.CreateTranslation(-shape.X, -shape.Y) * Matrix.CreateScale(scale, scale)
            * Matrix.CreateTranslation(left, HeadpieceTop);
        using (context.PushTransform(place))
        {
            context.DrawGeometry(null, new Pen(gilt, 1.2 / scale), headpiece);
        }
    }
}
