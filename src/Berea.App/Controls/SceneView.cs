// SCENE VIEW: shows a card's small cartoon (Controls/Scenes) at the card's full width, in the shape of the scene
// (380 by 210), with rounded corners and a thin gilt edge like an illustration pasted into the book. It moves only
// while it is on screen and animations are on: the style file turns IsAnimated off under "reduced-motion", and the
// scene then stands still at the moment that tells its story best. Off screen it stops asking for frames, so a scene
// on a card nobody sees costs no battery; it looks again a little later whether it has come back into view.

using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Berea.App.Controls.Scenes;

namespace Berea.App.Controls;

/// <summary>
/// A card's moving picture.
/// </summary>
public sealed class SceneView : Control
{
    /// <summary>Defines the <see cref="Scene"/> property.</summary>
    public static readonly StyledProperty<string?> SceneProperty =
        AvaloniaProperty.Register<SceneView, string?>(nameof(Scene));

    /// <summary>Defines the <see cref="IsAnimated"/> property.</summary>
    public static readonly StyledProperty<bool> IsAnimatedProperty =
        AvaloniaProperty.Register<SceneView, bool>(nameof(IsAnimated), defaultValue: true);

    /// <summary>Defines the <see cref="EdgeBrush"/> property.</summary>
    public static readonly StyledProperty<IBrush?> EdgeBrushProperty =
        AvaloniaProperty.Register<SceneView, IBrush?>(nameof(EdgeBrush));

    /// <summary>The fewest milliseconds between two frames: about 30 a second, smooth enough and kind to a battery.</summary>
    private const double FrameMilliseconds = 33;

    /// <summary>How long an unseen scene waits before looking again whether it is back on screen.</summary>
    private static readonly TimeSpan LookAgain = TimeSpan.FromMilliseconds(400);

    /// <summary>The scene's corners' radius, in scene units.</summary>
    private const double Corner = 10;

    /// <summary>Measures the scene's time from when it came on screen.</summary>
    private readonly Stopwatch _clock = new();

    /// <summary>The scene drawn; null for none (the view then takes no room).</summary>
    private Scene? _scene;

    /// <summary>Whether a frame has been asked for and not yet come.</summary>
    private bool _running;

    /// <summary>When the last frame was drawn, by the window's frame clock.</summary>
    private TimeSpan _lastFrame;

    /// <summary>Whether the view is in a window.</summary>
    private bool _attached;

    /// <summary>Gets or sets the scene's name, e.g. "drukpers"; empty or unknown for none.</summary>
    public string? Scene
    {
        get => GetValue(SceneProperty);
        set => SetValue(SceneProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the scene moves (off under "reduced-motion").</summary>
    public bool IsAnimated
    {
        get => GetValue(IsAnimatedProperty);
        set => SetValue(IsAnimatedProperty, value);
    }

    /// <summary>Gets or sets the colour of the thin edge round the scene.</summary>
    public IBrush? EdgeBrush
    {
        get => GetValue(EdgeBrushProperty);
        set => SetValue(EdgeBrushProperty, value);
    }

    /// <summary>
    /// Draw the scene's current frame, scaled to the view's width.
    /// </summary>
    /// <param name="context">Where to draw.</param>
    public override void Render(DrawingContext context)
    {
        base.Render(context);
        if (_scene is null || Bounds.Width <= 0)
        {
            return;
        }

        double scale = Bounds.Width / SceneCanvas.Width;
        double seconds = IsAnimated ? _clock.Elapsed.TotalSeconds : _scene.StillTime;
        Rect area = new(0, 0, Bounds.Width, SceneCanvas.Height * scale);
        RoundedRect edge = new(area, Corner * scale);
        using (context.PushClip(edge))
        using (context.PushTransform(Matrix.CreateScale(scale, scale)))
        {
            _scene.Draw(new SceneCanvas(context), seconds);
        }

        if (EdgeBrush is { } gilt)
        {
            context.DrawRectangle(null, new Pen(gilt, 1.2), edge);
        }
    }

    /// <summary>
    /// Take the card's whole width, and the scene's own height for it.
    /// </summary>
    /// <param name="availableSize">The room offered.</param>
    /// <returns>The room needed: none without a scene.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        if (_scene is null)
        {
            return default;
        }

        double width = double.IsInfinity(availableSize.Width) ? SceneCanvas.Width : availableSize.Width;
        return new Size(width, width * SceneCanvas.Height / SceneCanvas.Width);
    }

    /// <summary>
    /// Pick up a new scene, or start or stop moving.
    /// </summary>
    /// <param name="change">Which property changed.</param>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SceneProperty)
        {
            _scene = Controls.Scenes.Scene.Named(Scene);
            InvalidateMeasure();
            InvalidateVisual();
            Start();
        }
        else if (change.Property == IsAnimatedProperty)
        {
            InvalidateVisual();
            Start();
        }
    }

    /// <summary>
    /// Start the scene's clock and frames when the view comes into a window.
    /// </summary>
    /// <param name="e">Not used.</param>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _attached = true;
        _clock.Restart();
        Start();
    }

    /// <summary>
    /// Stop asking for frames when the view leaves its window.
    /// </summary>
    /// <param name="e">Not used.</param>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _attached = false;
        _clock.Stop();
    }

    /// <summary>
    /// Ask the window for frames, unless they are already coming or not wanted.
    /// </summary>
    private void Start()
    {
        if (_running || !_attached || !IsAnimated || _scene is null)
        {
            return;
        }

        if (TopLevel.GetTopLevel(this) is { } window)
        {
            _running = true;
            window.RequestAnimationFrame(OnFrame);
        }
    }

    /// <summary>
    /// A frame is due: draw it if the scene is on screen, and ask for the next; off screen, rest and look again later.
    /// </summary>
    /// <param name="now">The window's frame clock.</param>
    private void OnFrame(TimeSpan now)
    {
        _running = false;
        if (!_attached || !IsAnimated || _scene is null)
        {
            return;
        }

        if (!IsEffectivelyVisible)
        {
            _ = LookAgainLaterAsync();
            return;
        }

        if ((now - _lastFrame).TotalMilliseconds >= FrameMilliseconds)
        {
            _lastFrame = now;
            InvalidateVisual();
        }

        Start();
    }

    /// <summary>
    /// Wait a little, then start again if the scene has come back on screen.
    /// </summary>
    /// <returns>A task that finishes when it has looked.</returns>
    private async Task LookAgainLaterAsync()
    {
        await Task.Delay(LookAgain).ConfigureAwait(true);
        Start();
    }
}
