// QUAD DECORATOR: lays its content, a flat box of words, onto four corners in perspective, so a title sits on a book's
// angled cover the way gold tooling would. The corners and the transform come from Library/CoverGeometry; this control
// only turns them into Avalonia's transform. Code, not XAML: XAML has no way to compute a projective transform.
// The decorator takes no room of its own; it is laid over the picture it writes on, at the picture's top left.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Berea.App.Library;

namespace Berea.App.Controls;

/// <summary>
/// Shows its content in perspective on four corners.
/// </summary>
public sealed class QuadDecorator : Decorator
{
    /// <summary>Defines the <see cref="Corners"/> property.</summary>
    public static readonly StyledProperty<IReadOnlyList<double>?> CornersProperty =
        AvaloniaProperty.Register<QuadDecorator, IReadOnlyList<double>?>(nameof(Corners));

    /// <summary>Defines the <see cref="BoxWidth"/> property.</summary>
    public static readonly StyledProperty<double> BoxWidthProperty =
        AvaloniaProperty.Register<QuadDecorator, double>(nameof(BoxWidth), 150);

    /// <summary>Defines the <see cref="BoxHeight"/> property.</summary>
    public static readonly StyledProperty<double> BoxHeightProperty =
        AvaloniaProperty.Register<QuadDecorator, double>(nameof(BoxHeight), 76);

    static QuadDecorator()
    {
        AffectsMeasure<QuadDecorator>(BoxWidthProperty, BoxHeightProperty);
        AffectsArrange<QuadDecorator>(CornersProperty);
    }

    /// <summary>Gets or sets where the box's corners land: top left, top right, bottom left, bottom right, as x, y pairs.</summary>
    public IReadOnlyList<double>? Corners
    {
        get => GetValue(CornersProperty);
        set => SetValue(CornersProperty, value);
    }

    /// <summary>Gets or sets the width of the flat box the words are laid out in, before the perspective.</summary>
    public double BoxWidth
    {
        get => GetValue(BoxWidthProperty);
        set => SetValue(BoxWidthProperty, value);
    }

    /// <summary>Gets or sets the height of the flat box.</summary>
    public double BoxHeight
    {
        get => GetValue(BoxHeightProperty);
        set => SetValue(BoxHeightProperty, value);
    }

    /// <summary>
    /// Lay the words out in the flat box; the decorator itself takes no room.
    /// </summary>
    /// <param name="availableSize">The room offered.</param>
    /// <returns>No size: the words are drawn over the picture.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        Child?.Measure(new Size(BoxWidth, BoxHeight));
        return default;
    }

    /// <summary>
    /// Place the box at the top left and give it the perspective transform.
    /// </summary>
    /// <param name="finalSize">The room given.</param>
    /// <returns>The room given.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Child is { } child)
        {
            child.Arrange(new Rect(0, 0, BoxWidth, BoxHeight));
            child.RenderTransformOrigin = new RelativePoint(0, 0, RelativeUnit.Absolute);
            child.RenderTransform = Corners is { Count: 8 } corners ? ToTransform(CoverGeometry.BoxTo(BoxWidth, BoxHeight, corners)) : null;
        }

        return finalSize;
    }

    /// <summary>
    /// Turn the nine numbers into Avalonia's matrix, which takes them column by column (it multiplies a row vector).
    /// </summary>
    /// <param name="h">The transform from CoverGeometry, row by row.</param>
    /// <returns>The transform.</returns>
    private static MatrixTransform ToTransform(double[] h)
    {
        return new MatrixTransform(new Matrix(h[0], h[3], h[6], h[1], h[4], h[7], h[2], h[5], h[8]));
    }
}
