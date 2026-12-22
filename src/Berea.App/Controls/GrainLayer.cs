// GRAIN LAYER: the paper or leather grain over the whole page, behind everything else (ShellView). It draws through
// GrainPainter, tile by tile, rather than as a Border's tiled background, which Android drew only in patches.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Berea.App.Controls;

/// <summary>
/// A layer that shows the grain over its whole area and lets every touch through.
/// </summary>
public sealed class GrainLayer : Control
{
    /// <summary>Defines the <see cref="Brush"/> property.</summary>
    public static readonly StyledProperty<IBrush?> BrushProperty =
        AvaloniaProperty.Register<GrainLayer, IBrush?>(nameof(Brush));

    /// <summary>
    /// Redraw when the grain changes (the light and dark themes have their own).
    /// </summary>
    static GrainLayer()
    {
        AffectsRender<GrainLayer>(BrushProperty);
        IsHitTestVisibleProperty.OverrideDefaultValue<GrainLayer>(false);
    }

    /// <summary>Gets or sets the grain: the style file's GrainBrush.</summary>
    public IBrush? Brush
    {
        get => GetValue(BrushProperty);
        set => SetValue(BrushProperty, value);
    }

    /// <summary>
    /// Draw the grain over the layer.
    /// </summary>
    /// <param name="context">Where to draw.</param>
    public override void Render(DrawingContext context)
    {
        base.Render(context);
        GrainPainter.Paint(context, Brush, new RoundedRect(new Rect(Bounds.Size)));
    }
}
