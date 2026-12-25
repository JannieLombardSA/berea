// SCENE CANVAS: the small set of drawing tools the card scenes are drawn with (Controls/Scenes). Every scene is drawn
// on a canvas of 380 by 210 units, in the flat colours and brown ink outline of an old book's woodcut, and the canvas
// is scaled to the card's width. Shapes are given as path data in the same units; each is parsed once and kept.

using Avalonia;
using Avalonia.Media;

namespace Berea.App.Controls.Scenes;

/// <summary>
/// Drawing tools for one frame of a scene.
/// </summary>
/// <param name="context">Where the frame is drawn, already scaled to scene units.</param>
internal sealed class SceneCanvas(DrawingContext context)
{
    /// <summary>The scene's width, in its own units.</summary>
    public const double Width = 380;

    /// <summary>The scene's height, in its own units.</summary>
    public const double Height = 210;

    /// <summary>The brown ink every shape is outlined in.</summary>
    private static readonly Pen Ink = new(new SolidColorBrush(Color.Parse("#3B2410")), 1.6, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);

    /// <summary>Brushes by colour, made once.</summary>
    private static readonly Dictionary<string, IBrush> Brushes = [];

    /// <summary>Shapes by path data, parsed once.</summary>
    private static readonly Dictionary<string, Geometry> Shapes = [];

    /// <summary>
    /// Fill a box.
    /// </summary>
    /// <param name="fill">The colour, e.g. "#7A5230".</param>
    /// <param name="x">The left edge.</param>
    /// <param name="y">The top edge.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="outline">Whether the box is outlined in ink.</param>
    public void Box(string fill, double x, double y, double width, double height, bool outline = true)
    {
        context.DrawRectangle(Brush(fill), outline ? Ink : null, new Rect(x, y, width, height));
    }

    /// <summary>
    /// Fill a shape given as path data.
    /// </summary>
    /// <param name="fill">The colour; null for an outline alone.</param>
    /// <param name="data">The path data, in scene units.</param>
    /// <param name="outline">Whether the shape is outlined in ink.</param>
    public void Shape(string? fill, string data, bool outline = true)
    {
        if (!Shapes.TryGetValue(data, out Geometry? shape))
        {
            shape = StreamGeometry.Parse(data);
            Shapes[data] = shape;
        }

        context.DrawGeometry(fill is null ? null : Brush(fill), outline ? Ink : null, shape);
    }

    /// <summary>
    /// Fill an ellipse.
    /// </summary>
    /// <param name="fill">The colour.</param>
    /// <param name="x">The centre's left position.</param>
    /// <param name="y">The centre's height.</param>
    /// <param name="radiusX">The width's half.</param>
    /// <param name="radiusY">The height's half.</param>
    /// <param name="outline">Whether the ellipse is outlined in ink.</param>
    public void Oval(string fill, double x, double y, double radiusX, double radiusY, bool outline = true)
    {
        context.DrawEllipse(Brush(fill), outline ? Ink : null, new Point(x, y), radiusX, radiusY);
    }

    /// <summary>
    /// Draw a line.
    /// </summary>
    /// <param name="colour">The colour.</param>
    /// <param name="thickness">The thickness.</param>
    /// <param name="x1">The start's left position.</param>
    /// <param name="y1">The start's height.</param>
    /// <param name="x2">The end's left position.</param>
    /// <param name="y2">The end's height.</param>
    public void Line(string colour, double thickness, double x1, double y1, double x2, double y2)
    {
        context.DrawLine(new Pen(Brush(colour), thickness, lineCap: PenLineCap.Round), new Point(x1, y1), new Point(x2, y2));
    }

    /// <summary>
    /// Draw a wave line across the scene: a gentle curve that moves sideways with the shift. Made afresh each frame,
    /// as its shape changes all the time (the fixed shapes are kept instead).
    /// </summary>
    /// <param name="colour">The colour.</param>
    /// <param name="thickness">The thickness.</param>
    /// <param name="y">The line's middle height.</param>
    /// <param name="height">How far it rises and falls.</param>
    /// <param name="length">The distance from one crest to the next.</param>
    /// <param name="shift">How far it has moved sideways.</param>
    public void Wave(string colour, double thickness, double y, double height, double length, double shift)
    {
        StreamGeometry wave = new();
        using (StreamGeometryContext path = wave.Open())
        {
            const double Step = 6;
            path.BeginFigure(new Point(0, y + (height * Math.Sin((0 + shift) / length * 2 * Math.PI))), false);
            for (double x = Step; x <= Width + Step; x += Step)
            {
                path.LineTo(new Point(x, y + (height * Math.Sin((x + shift) / length * 2 * Math.PI))));
            }

            path.EndFigure(false);
        }

        context.DrawGeometry(null, new Pen(Brush(colour), thickness, lineCap: PenLineCap.Round), wave);
    }

    /// <summary>
    /// Draw a person, faceless, as the period's woodcuts drew them: a coat, a head, and hair or a cap.
    /// </summary>
    /// <param name="x">The middle of the figure.</param>
    /// <param name="floor">Where the figure's coat ends (the floor, or the table it sits behind).</param>
    /// <param name="coat">The coat's colour.</param>
    /// <param name="hair">The hair's or cap's colour.</param>
    /// <param name="ruff">Whether the figure wears a white ruff collar, as ministers of the 1500s and 1600s did.</param>
    public void Person(double x, double floor, string coat, string hair, bool ruff = false)
    {
        Shape(coat, $"M{x - 16},{floor} C{x - 16},{floor - 36} {x - 12},{floor - 52} {x},{floor - 52} C{x + 12},{floor - 52} {x + 16},{floor - 36} {x + 16},{floor}Z");
        Oval("#E9C9A0", x, floor - 63, 11, 11);
        Shape(hair, $"M{x - 11},{floor - 66} C{x - 10},{floor - 78} {x + 10},{floor - 78} {x + 11},{floor - 66}Z", false);
        if (ruff)
        {
            Oval("#FBF6EA", x, floor - 51, 14, 4.5);
        }
    }

    /// <summary>
    /// Draw a Boer or Voortrekker man walking, faceless as every figure is: long trousers, a shirt with its sleeves, a
    /// belt, boots, and a wide-brimmed leather hat (Jan's description of how they looked). He walks to the left, his boots pointing that way; his legs swing with his
    /// stride, and his right arm is raised to hold a whip, which the scene draws.
    /// </summary>
    /// <param name="x">The middle of the figure.</param>
    /// <param name="floor">The ground he walks on.</param>
    /// <param name="stride">How far his legs are swung, from -1 to 1.</param>
    public void Boer(double x, double floor, double stride)
    {
        double hips = floor - 30;
        foreach (double leg in new[] { stride, -stride })
        {
            using (Turn(14 * leg, x, hips))
            {
                Shape("#4A4038", $"M{x - 5},{hips} H{x + 5} L{x + 4},{floor - 4} H{x - 4} Z");
                Oval("#2B1A0C", x - 2, floor - 2, 6, 3, false);
            }
        }

        Shape("#EFE6CF", $"M{x - 12},{hips} C{x - 13},{hips - 20} {x - 10},{hips - 30} {x},{hips - 31} C{x + 10},{hips - 30} {x + 13},{hips - 20} {x + 12},{hips} Z");
        Shape(null, $"M{x - 9},{hips - 26} C{x - 13},{hips - 16} {x - 13},{hips - 10} {x - 10},{hips - 4}");
        Box("#5A3A1E", x - 12, hips - 4, 24, 4);
        Line("#EFE6CF", 5, x + 8, hips - 26, x + 15, hips - 40);
        Oval("#E9C9A0", x + 16, hips - 42, 3.5, 3.5, false);
        Oval("#E9C9A0", x, hips - 41, 10, 10);
        Shape("#6B4423", $"M{x - 8},{hips - 47} C{x - 8},{hips - 59} {x + 8},{hips - 59} {x + 8},{hips - 47} Z");
        Oval("#6B4423", x, hips - 47, 17, 3.5);
    }

    /// <summary>
    /// Move what is drawn next.
    /// </summary>
    /// <param name="dx">How far right.</param>
    /// <param name="dy">How far down.</param>
    /// <returns>Undoes the move when disposed.</returns>
    public IDisposable Move(double dx, double dy) => context.PushTransform(Matrix.CreateTranslation(dx, dy));

    /// <summary>
    /// Turn what is drawn next about a point.
    /// </summary>
    /// <param name="degrees">How far, clockwise.</param>
    /// <param name="x">The point's left position.</param>
    /// <param name="y">The point's height.</param>
    /// <returns>Undoes the turn when disposed.</returns>
    public IDisposable Turn(double degrees, double x, double y) => Stack(
        context.PushTransform(Matrix.CreateTranslation(x, y)),
        context.PushTransform(Matrix.CreateRotation(degrees * Math.PI / 180)),
        context.PushTransform(Matrix.CreateTranslation(-x, -y)));

    /// <summary>
    /// Stretch what is drawn next about a point (a candle's flame).
    /// </summary>
    /// <param name="scaleX">The sideways stretch.</param>
    /// <param name="scaleY">The upward stretch.</param>
    /// <param name="x">The point's left position.</param>
    /// <param name="y">The point's height.</param>
    /// <returns>Undoes the stretch when disposed.</returns>
    public IDisposable Stretch(double scaleX, double scaleY, double x, double y) => Stack(
        context.PushTransform(Matrix.CreateTranslation(x, y)),
        context.PushTransform(Matrix.CreateScale(scaleX, scaleY)),
        context.PushTransform(Matrix.CreateTranslation(-x, -y)));

    /// <summary>
    /// Draw what comes next partly see-through.
    /// </summary>
    /// <param name="opacity">From 0 (unseen) to 1 (solid).</param>
    /// <returns>Undoes it when disposed.</returns>
    public IDisposable Fade(double opacity) => context.PushOpacity(Math.Clamp(opacity, 0, 1));

    /// <summary>
    /// A colour's brush, made once.
    /// </summary>
    /// <param name="colour">The colour, e.g. "#7A5230" or "#807A5230" with see-through.</param>
    /// <returns>The brush.</returns>
    private static IBrush Brush(string colour)
    {
        if (!Brushes.TryGetValue(colour, out IBrush? brush))
        {
            brush = new SolidColorBrush(Color.Parse(colour)).ToImmutable();
            Brushes[colour] = brush;
        }

        return brush;
    }

    /// <summary>
    /// Several pushed transforms undone together, the last first.
    /// </summary>
    /// <param name="pushed">The transforms, in the order pushed.</param>
    /// <returns>Undoes them all when disposed.</returns>
    private static Undo Stack(params DrawingContext.PushedState[] pushed) => new(pushed);

    /// <summary>
    /// Undoes pushed transforms, the last first.
    /// </summary>
    /// <param name="pushed">The transforms, in the order pushed.</param>
    private sealed class Undo(DrawingContext.PushedState[] pushed) : IDisposable
    {
        /// <inheritdoc />
        public void Dispose()
        {
            for (int i = pushed.Length - 1; i >= 0; i--)
            {
                pushed[i].Dispose();
            }
        }
    }
}
