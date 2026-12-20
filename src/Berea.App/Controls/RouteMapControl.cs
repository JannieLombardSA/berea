// ROUTE MAP: draws a journey on an old map, step by step, in code (no video, no animation file).
//
// How one frame is drawn, for a Progress p between 0 and 1:
//   - The first 80 % of p draws the route: a red dashed line grows from the first point to the last, and each
//     town gets its dot and name as the line reaches it.
//   - The last 20 % zooms out to the whole map. Only the towns marked "keep" (start and end) keep their names,
//     so the labels never crowd each other at full size.
//   - A "camera" follows the end of the line while it is drawn: it shows a window of the map NearWidth map pixels
//     wide, centred on the pen, and widens to the whole map while zooming out.
// All positions in the feed file are in the map image's own pixels; the camera turns them into screen positions.

using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Styling;
using Berea.App.Feed;

namespace Berea.App.Controls;

/// <summary>
/// An old map with a route that draws itself.
/// </summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Design",
    "CA1001:Types that own disposable fields should be disposable",
    Justification = "Avalonia controls are not disposable; the play is stopped when the control leaves the screen, "
        + "and the map picture lives as long as the control.")]
public sealed class RouteMapControl : Avalonia.Controls.Control
{
    /// <summary>Defines the <see cref="ImageName"/> property.</summary>
    public static readonly StyledProperty<string?> ImageNameProperty =
        AvaloniaProperty.Register<RouteMapControl, string?>(nameof(ImageName));

    /// <summary>Defines the <see cref="Route"/> property.</summary>
    public static readonly StyledProperty<IReadOnlyList<double[]>?> RouteProperty =
        AvaloniaProperty.Register<RouteMapControl, IReadOnlyList<double[]>?>(nameof(Route));

    /// <summary>Defines the <see cref="Towns"/> property.</summary>
    public static readonly StyledProperty<IReadOnlyList<TownSource>?> TownsProperty =
        AvaloniaProperty.Register<RouteMapControl, IReadOnlyList<TownSource>?>(nameof(Towns));

    /// <summary>Defines the <see cref="Progress"/> property.</summary>
    public static readonly StyledProperty<double> ProgressProperty =
        AvaloniaProperty.Register<RouteMapControl, double>(nameof(Progress));

    /// <summary>Defines the <see cref="IsActive"/> property.</summary>
    public static readonly StyledProperty<bool> IsActiveProperty =
        AvaloniaProperty.Register<RouteMapControl, bool>(nameof(IsActive));

    /// <summary>Defines the <see cref="PlayCount"/> property.</summary>
    public static readonly StyledProperty<int> PlayCountProperty =
        AvaloniaProperty.Register<RouteMapControl, int>(nameof(PlayCount));

    /// <summary>Defines the <see cref="ReducedMotion"/> property.</summary>
    public static readonly StyledProperty<bool> ReducedMotionProperty =
        AvaloniaProperty.Register<RouteMapControl, bool>(nameof(ReducedMotion));

    /// <summary>Defines the <see cref="RouteBrush"/> property.</summary>
    public static readonly StyledProperty<IBrush?> RouteBrushProperty =
        AvaloniaProperty.Register<RouteMapControl, IBrush?>(nameof(RouteBrush));

    /// <summary>Defines the <see cref="DotBrush"/> property.</summary>
    public static readonly StyledProperty<IBrush?> DotBrushProperty =
        AvaloniaProperty.Register<RouteMapControl, IBrush?>(nameof(DotBrush));

    /// <summary>Defines the <see cref="DotRingBrush"/> property.</summary>
    public static readonly StyledProperty<IBrush?> DotRingBrushProperty =
        AvaloniaProperty.Register<RouteMapControl, IBrush?>(nameof(DotRingBrush));

    /// <summary>Defines the <see cref="LabelBrush"/> property.</summary>
    public static readonly StyledProperty<IBrush?> LabelBrushProperty =
        AvaloniaProperty.Register<RouteMapControl, IBrush?>(nameof(LabelBrush));

    /// <summary>Defines the <see cref="LabelBackground"/> property.</summary>
    public static readonly StyledProperty<IBrush?> LabelBackgroundProperty =
        AvaloniaProperty.Register<RouteMapControl, IBrush?>(nameof(LabelBackground));

    /// <summary>Defines the <see cref="LabelFontFamily"/> property.</summary>
    public static readonly StyledProperty<FontFamily?> LabelFontFamilyProperty =
        AvaloniaProperty.Register<RouteMapControl, FontFamily?>(nameof(LabelFontFamily));

    /// <summary>
    /// How long one full play takes: drawing the route and zooming out.
    /// </summary>
    private static readonly TimeSpan PlayDuration = TimeSpan.FromSeconds(7);

    /// <summary>
    /// The share of Progress spent drawing the route; the rest zooms out.
    /// </summary>
    private const double DrawShare = 0.8;

    /// <summary>
    /// The width of the map window while the route is drawn, in map pixels (the map is 1020 wide): close enough
    /// to read the town names on a phone.
    /// </summary>
    private const double NearWidth = 420;

    /// <summary>
    /// Dash length and gap of the route line, in screen pixels.
    /// </summary>
    private static readonly double[] RouteDashes = [3, 2.2];

    /// <summary>The map picture, loaded when <see cref="ImageName"/> is set.</summary>
    private Bitmap? _map;

    /// <summary>Stops a play that is still running.</summary>
    private CancellationTokenSource? _playing;

    /// <summary>Gets or sets the map's file name in Assets/Images.</summary>
    public string? ImageName
    {
        get => GetValue(ImageNameProperty);
        set => SetValue(ImageNameProperty, value);
    }

    /// <summary>Gets or sets the route as [x, y] points in map pixels, in travel order.</summary>
    public IReadOnlyList<double[]>? Route
    {
        get => GetValue(RouteProperty);
        set => SetValue(RouteProperty, value);
    }

    /// <summary>Gets or sets the towns on the route, in travel order.</summary>
    public IReadOnlyList<TownSource>? Towns
    {
        get => GetValue(TownsProperty);
        set => SetValue(TownsProperty, value);
    }

    /// <summary>Gets or sets how far the play has come: 0 is the start, 1 the finished map.</summary>
    public double Progress
    {
        get => GetValue(ProgressProperty);
        set => SetValue(ProgressProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the card is on screen; leaving clears the route.</summary>
    public bool IsActive
    {
        get => GetValue(IsActiveProperty);
        set => SetValue(IsActiveProperty, value);
    }

    /// <summary>Gets or sets a number that changes every time the route should play from the start.</summary>
    public int PlayCount
    {
        get => GetValue(PlayCountProperty);
        set => SetValue(PlayCountProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether to show the finished map at once, without animation.</summary>
    public bool ReducedMotion
    {
        get => GetValue(ReducedMotionProperty);
        set => SetValue(ReducedMotionProperty, value);
    }

    /// <summary>Gets or sets the brush of the route line; set in the style file.</summary>
    public IBrush? RouteBrush
    {
        get => GetValue(RouteBrushProperty);
        set => SetValue(RouteBrushProperty, value);
    }

    /// <summary>Gets or sets the brush of the town dots; set in the style file.</summary>
    public IBrush? DotBrush
    {
        get => GetValue(DotBrushProperty);
        set => SetValue(DotBrushProperty, value);
    }

    /// <summary>Gets or sets the brush of the ring around each town dot; set in the style file.</summary>
    public IBrush? DotRingBrush
    {
        get => GetValue(DotRingBrushProperty);
        set => SetValue(DotRingBrushProperty, value);
    }

    /// <summary>Gets or sets the brush of the town names; set in the style file.</summary>
    public IBrush? LabelBrush
    {
        get => GetValue(LabelBrushProperty);
        set => SetValue(LabelBrushProperty, value);
    }

    /// <summary>Gets or sets the backing behind each town name; set in the style file.</summary>
    public IBrush? LabelBackground
    {
        get => GetValue(LabelBackgroundProperty);
        set => SetValue(LabelBackgroundProperty, value);
    }

    /// <summary>Gets or sets the font of the town names; set in the style file.</summary>
    public FontFamily? LabelFontFamily
    {
        get => GetValue(LabelFontFamilyProperty);
        set => SetValue(LabelFontFamilyProperty, value);
    }

    /// <summary>
    /// Ask for the map's own shape: as wide as allowed, and as tall as the picture's proportions need.
    /// </summary>
    /// <param name="availableSize">The space the layout offers.</param>
    /// <returns>The size the map wants.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        double width = double.IsInfinity(availableSize.Width) ? 360 : availableSize.Width;
        double ratio = _map is null ? 0.65 : _map.PixelSize.Height / (double)_map.PixelSize.Width;
        return new Size(width, width * ratio);
    }

    /// <summary>
    /// React to property changes: load the map, start or stop a play, and redraw.
    /// </summary>
    /// <param name="change">Which property changed.</param>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ImageNameProperty)
        {
            LoadMap();
        }
        else if (change.Property == PlayCountProperty && IsActive)
        {
            Play();
        }
        else if (change.Property == IsActiveProperty && !IsActive)
        {
            Stop();
            Progress = 0;
        }
        else if (change.Property == ProgressProperty)
        {
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Draw the map window, the route so far, and the towns reached.
    /// </summary>
    /// <param name="context">Where to draw.</param>
    public override void Render(DrawingContext context)
    {
        base.Render(context);
        if (_map is null || Route is not { Count: > 1 } route || Bounds.Width <= 0)
        {
            return;
        }

        double drawn = Math.Clamp(Progress / DrawShare, 0, 1);
        double zoomOut = Ease(Math.Clamp((Progress - DrawShare) / (1 - DrawShare), 0, 1));
        List<Point> points = route.Select(p => new Point(p[0], p[1])).ToList();
        double[] lengths = CumulativeLengths(points);
        Point pen = PointAt(points, lengths, drawn * lengths[^1]);

        Camera camera = Camera.For(_map.PixelSize, Bounds.Size, pen, zoomOut);
        context.DrawImage(_map, camera.Source, new Rect(Bounds.Size));

        DrawRoute(context, camera, points, lengths, drawn * lengths[^1]);
        DrawTowns(context, camera, points, lengths, drawn * lengths[^1], zoomOut);
    }

    /// <summary>
    /// Stop a running play when the control leaves the screen.
    /// </summary>
    /// <param name="e">Details of the change.</param>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        Stop();
        base.OnDetachedFromVisualTree(e);
    }

    /// <summary>
    /// A gentle ease in and out, used for the zoom.
    /// </summary>
    /// <param name="t">Time from 0 to 1.</param>
    /// <returns>The eased value from 0 to 1.</returns>
    private static double Ease(double t)
    {
        return t * t * (3 - (2 * t));
    }

    /// <summary>
    /// The straight-line distance between two points.
    /// </summary>
    /// <param name="a">The first point.</param>
    /// <param name="b">The second point.</param>
    /// <returns>The distance, in the points' own units.</returns>
    private static double Distance(Point a, Point b)
    {
        double dx = b.X - a.X;
        double dy = b.Y - a.Y;
        return Math.Sqrt((dx * dx) + (dy * dy));
    }

    /// <summary>
    /// The distance along the route to each point, starting with 0.
    /// </summary>
    /// <param name="points">The route's points.</param>
    /// <returns>One distance per point; the last is the route's length.</returns>
    private static double[] CumulativeLengths(List<Point> points)
    {
        double[] lengths = new double[points.Count];
        for (int i = 1; i < points.Count; i++)
        {
            lengths[i] = lengths[i - 1] + Distance(points[i - 1], points[i]);
        }

        return lengths;
    }

    /// <summary>
    /// The point a given distance along the route.
    /// </summary>
    /// <param name="points">The route's points.</param>
    /// <param name="lengths">The distances from <see cref="CumulativeLengths"/>.</param>
    /// <param name="distance">How far along, in map pixels.</param>
    /// <returns>The point on the route; the last point if the distance is past the end.</returns>
    private static Point PointAt(List<Point> points, double[] lengths, double distance)
    {
        for (int i = 1; i < points.Count; i++)
        {
            if (distance <= lengths[i])
            {
                double segment = lengths[i] - lengths[i - 1];
                double share = segment <= 0 ? 0 : (distance - lengths[i - 1]) / segment;
                return points[i - 1] + ((points[i] - points[i - 1]) * share);
            }
        }

        return points[^1];
    }

    /// <summary>
    /// Load the map picture from the app's assets.
    /// </summary>
    private void LoadMap()
    {
        _map?.Dispose();
        _map = null;
        if (!string.IsNullOrEmpty(ImageName))
        {
            using Stream stream = AssetLoader.Open(new Uri($"avares://Berea.App/Assets/Images/{ImageName}"));
            _map = new Bitmap(stream);
        }

        InvalidateMeasure();
        InvalidateVisual();
    }

    /// <summary>
    /// Play the route from the start, or show the finished map at once when motion is reduced.
    /// </summary>
    private void Play()
    {
        Stop();
        if (ReducedMotion)
        {
            Progress = 1;
            return;
        }

        _playing = new CancellationTokenSource();
        Animation animation = new()
        {
            Duration = PlayDuration,
            Easing = new LinearEasing(),
            FillMode = FillMode.Forward,
            Children =
            {
                new KeyFrame { Cue = new Cue(0), Setters = { new Setter(ProgressProperty, 0.0) } },
                new KeyFrame { Cue = new Cue(1), Setters = { new Setter(ProgressProperty, 1.0) } },
            },
        };

        // Fire and forget is safe: a cancelled animation simply stops where it is.
        _ = animation.RunAsync(this, _playing.Token);
    }

    /// <summary>
    /// Stop a running play.
    /// </summary>
    private void Stop()
    {
        _playing?.Cancel();
        _playing?.Dispose();
        _playing = null;
    }

    /// <summary>
    /// Draw the route from its start to the given distance as a dashed line.
    /// </summary>
    /// <param name="context">Where to draw.</param>
    /// <param name="camera">Turns map pixels into screen positions.</param>
    /// <param name="points">The route's points.</param>
    /// <param name="lengths">The distances from <see cref="CumulativeLengths"/>.</param>
    /// <param name="distance">How far the line has come, in map pixels.</param>
    private void DrawRoute(DrawingContext context, Camera camera, List<Point> points, double[] lengths, double distance)
    {
        if (distance <= 0)
        {
            return;
        }

        StreamGeometry geometry = new();
        using (StreamGeometryContext line = geometry.Open())
        {
            line.BeginFigure(camera.ToScreen(points[0]), false);
            for (int i = 1; i < points.Count && lengths[i - 1] < distance; i++)
            {
                Point end = lengths[i] <= distance ? points[i] : PointAt(points, lengths, distance);
                line.LineTo(camera.ToScreen(end));
            }

            line.EndFigure(false);
        }

        // The line is thicker when zoomed in, so it reads the same at both scales.
        double thickness = Math.Max(2.5, 3.2 * camera.Scale);
        Pen pen = new(RouteBrush ?? Brushes.DarkRed, thickness, new DashStyle(RouteDashes, 0), PenLineCap.Round);
        context.DrawGeometry(null, pen, geometry);
    }

    /// <summary>
    /// Draw a dot and name for every town the route has reached.
    /// </summary>
    /// <param name="context">Where to draw.</param>
    /// <param name="camera">Turns map pixels into screen positions.</param>
    /// <param name="points">The route's points.</param>
    /// <param name="lengths">The distances from <see cref="CumulativeLengths"/>.</param>
    /// <param name="distance">How far the line has come, in map pixels.</param>
    /// <param name="zoomOut">How far the zoom-out has come, 0 to 1; names not marked "keep" fade out with it.</param>
    private void DrawTowns(
        DrawingContext context, Camera camera, List<Point> points, double[] lengths, double distance, double zoomOut)
    {
        foreach (TownSource town in Towns ?? [])
        {
            Point position = new(town.X, town.Y);
            double reachedAt = DistanceAlong(points, lengths, position);
            if (distance + 0.5 < reachedAt)
            {
                continue;
            }

            Point screen = camera.ToScreen(position);
            context.DrawEllipse(DotRingBrush, null, screen, 7, 7);
            context.DrawEllipse(DotBrush, null, screen, 4.5, 4.5);

            double labelOpacity = town.Keep ? 1 : 1 - zoomOut;
            if (labelOpacity > 0.02)
            {
                DrawLabel(context, town.Name, screen, labelOpacity);
            }
        }
    }

    /// <summary>
    /// Draw one town name on a small backing, to the right of its dot (or to the left near the right edge).
    /// </summary>
    /// <param name="context">Where to draw.</param>
    /// <param name="name">The town's name.</param>
    /// <param name="dot">The dot's position on screen.</param>
    /// <param name="opacity">How visible the name is, 0 to 1.</param>
    private void DrawLabel(DrawingContext context, string name, Point dot, double opacity)
    {
        Typeface typeface = new(LabelFontFamily ?? FontFamily.Default);
        FormattedText text = new(name, System.Globalization.CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            typeface, 14, LabelBrush ?? Brushes.Black);

        // Padding around the name, in screen pixels.
        const double PadX = 5;
        const double PadY = 1;
        bool leftOfDot = dot.X + 12 + text.Width + (2 * PadX) > Bounds.Width;
        double x = leftOfDot ? dot.X - 12 - text.Width - (2 * PadX) : dot.X + 12;
        Rect backing = new(x, dot.Y - (text.Height / 2) - PadY, text.Width + (2 * PadX), text.Height + (2 * PadY));

        using (context.PushOpacity(opacity))
        {
            context.DrawRectangle(LabelBackground, null, backing, 4, 4);
            context.DrawText(text, new Point(x + PadX, backing.Y + PadY));
        }
    }

    /// <summary>
    /// How far along the route a town lies: the distance to the route point nearest to it.
    /// </summary>
    /// <param name="points">The route's points.</param>
    /// <param name="lengths">The distances from <see cref="CumulativeLengths"/>.</param>
    /// <param name="town">The town's position in map pixels.</param>
    /// <returns>The distance along the route, in map pixels.</returns>
    private static double DistanceAlong(List<Point> points, double[] lengths, Point town)
    {
        int nearest = 0;
        double best = double.MaxValue;
        for (int i = 0; i < points.Count; i++)
        {
            double gap = Distance(points[i], town);
            if (gap < best)
            {
                best = gap;
                nearest = i;
            }
        }

        return lengths[nearest];
    }

    /// <summary>
    /// The window of the map on screen, and how map pixels become screen positions.
    /// </summary>
    /// <param name="Source">The part of the map picture shown, in map pixels.</param>
    /// <param name="Scale">Screen pixels per map pixel.</param>
    private readonly record struct Camera(Rect Source, double Scale)
    {
        /// <summary>
        /// Work out the window for one frame.
        /// </summary>
        /// <param name="map">The map picture's size in pixels.</param>
        /// <param name="screen">The control's size on screen.</param>
        /// <param name="pen">Where the route's end is, in map pixels.</param>
        /// <param name="zoomOut">How far the zoom-out has come, 0 (following the pen) to 1 (whole map).</param>
        /// <returns>The camera for this frame, kept inside the map.</returns>
        public static Camera For(PixelSize map, Size screen, Point pen, double zoomOut)
        {
            Point mapCentre = new(map.Width / 2.0, map.Height / 2.0);
            Point centre = pen + ((mapCentre - pen) * zoomOut);
            double width = NearWidth + ((map.Width - NearWidth) * zoomOut);
            double height = width * screen.Height / screen.Width;
            if (height > map.Height)
            {
                height = map.Height;
                width = height * screen.Width / screen.Height;
            }

            double left = Math.Clamp(centre.X - (width / 2), 0, map.Width - width);
            double top = Math.Clamp(centre.Y - (height / 2), 0, map.Height - height);
            return new Camera(new Rect(left, top, width, height), screen.Width / width);
        }

        /// <summary>
        /// Turn a position in map pixels into a position on screen.
        /// </summary>
        /// <param name="mapPoint">The position in map pixels.</param>
        /// <returns>The position on screen.</returns>
        public Point ToScreen(Point mapPoint)
        {
            return new Point((mapPoint.X - Source.X) * Scale, (mapPoint.Y - Source.Y) * Scale);
        }
    }
}
