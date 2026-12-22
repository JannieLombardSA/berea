// COVER GEOMETRY: lays words onto a book's cover in the picture's own perspective. The shelf pictures show each book
// at an angle, so its cover is not a rectangle but a four-sided shape whose top and bottom slope. A flat box of text
// is mapped onto a band of that shape (for the title, the band near the top of the gilt frame; for the year, the band
// under the ornament) with a projective transform, the same mapping a camera makes of a flat page. Plain arithmetic,
// no Avalonia, so it is unit-tested; Controls/QuadDecorator turns the result into a transform.

using Berea.App.Feed;

namespace Berea.App.Library;

/// <summary>
/// Where words go on an angled cover, and the transform that puts them there.
/// </summary>
public static class CoverGeometry
{
    /// <summary>The shelf pictures' width in their own pixels; the frame is measured on this.</summary>
    public const double PictureWidth = 390;

    /// <summary>How far in from the gilt frame's sides the words stay, in the picture's pixels.</summary>
    private const double Inset = 14;

    /// <summary>
    /// The four corners of a band across the cover, where a box of words is to lie.
    /// </summary>
    /// <param name="frame">The gilt frame on the picture.</param>
    /// <param name="from">Where the band starts, as a share of the frame's height (0 is its top).</param>
    /// <param name="to">Where the band ends, as a share of the frame's height.</param>
    /// <param name="shownWidth">The width the picture is shown at, so the corners come out in the shown units.</param>
    /// <returns>The corners as x, y pairs: top left, top right, bottom left, bottom right.</returns>
    public static double[] Band(CoverFrameSource frame, double from, double to, double shownWidth)
    {
        ArgumentNullException.ThrowIfNull(frame);
        double scale = shownWidth / PictureWidth;
        double left = frame.Left + Inset;
        double right = frame.Right - Inset;

        // How far across the frame each side of the band lies, so its height follows the sloping edges.
        double leftShare = (left - frame.Left) / (frame.Right - frame.Left);
        double rightShare = (right - frame.Left) / (frame.Right - frame.Left);

        return
        [
            left * scale, HeightAt(frame, from, leftShare) * scale,
            right * scale, HeightAt(frame, from, rightShare) * scale,
            left * scale, HeightAt(frame, to, leftShare) * scale,
            right * scale, HeightAt(frame, to, rightShare) * scale,
        ];
    }

    /// <summary>
    /// The projective transform that maps a flat box onto four corners.
    /// </summary>
    /// <param name="width">The box's width.</param>
    /// <param name="height">The box's height.</param>
    /// <param name="corners">Where the box's corners must land: top left, top right, bottom left, bottom right, as x, y pairs.</param>
    /// <returns>
    /// The nine numbers h0 to h8 of the transform, row by row, scaled so h8 is 1. A point (x, y) lands at
    /// ((h0·x + h1·y + h2) / w, (h3·x + h4·y + h5) / w), where w = h6·x + h7·y + h8.
    /// </returns>
    /// <remarks>
    /// The usual construction: find the transform from the unit square's basis to each set of corners, then chain
    /// one with the other's inverse (the adjugate serves, as the scale cancels out).
    /// </remarks>
    public static double[] BoxTo(double width, double height, IReadOnlyList<double> corners)
    {
        ArgumentNullException.ThrowIfNull(corners);
        if (corners.Count != 8)
        {
            throw new ArgumentException("Four corners, as eight numbers, are needed.", nameof(corners));
        }

        double[] box = [0, 0, width, 0, 0, height, width, height];
        double[] h = Multiply(Basis(corners), Adjugate(Basis(box)));
        return [.. h.Select(value => value / h[8])];
    }

    /// <summary>
    /// Map a point through a transform from <see cref="BoxTo"/>.
    /// </summary>
    /// <param name="h">The transform.</param>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    /// <returns>Where the point lands.</returns>
    public static (double X, double Y) Map(IReadOnlyList<double> h, double x, double y)
    {
        ArgumentNullException.ThrowIfNull(h);
        double w = (h[6] * x) + (h[7] * y) + h[8];
        return (((h[0] * x) + (h[1] * y) + h[2]) / w, ((h[3] * x) + (h[4] * y) + h[5]) / w);
    }

    /// <summary>
    /// The height of a line across the frame at a point along it.
    /// </summary>
    /// <param name="frame">The gilt frame.</param>
    /// <param name="down">How far down the frame the line is, as a share of its height.</param>
    /// <param name="across">How far across the frame the point is, as a share of its width.</param>
    /// <returns>The height in the picture's pixels.</returns>
    private static double HeightAt(CoverFrameSource frame, double down, double across)
    {
        double atLeft = frame.TopLeft + ((frame.BottomLeft - frame.TopLeft) * down);
        double atRight = frame.TopRight + ((frame.BottomRight - frame.TopRight) * down);
        return atLeft + ((atRight - atLeft) * across);
    }

    /// <summary>
    /// The transform from the unit square's basis to four points: the first three as columns, scaled so the
    /// fourth is their sum.
    /// </summary>
    /// <param name="p">The four points as x, y pairs.</param>
    /// <returns>The 3 x 3 matrix, row by row.</returns>
    private static double[] Basis(IReadOnlyList<double> p)
    {
        double[] m = [p[0], p[2], p[4], p[1], p[3], p[5], 1, 1, 1];
        double[] adj = Adjugate(m);
        double s0 = (adj[0] * p[6]) + (adj[1] * p[7]) + adj[2];
        double s1 = (adj[3] * p[6]) + (adj[4] * p[7]) + adj[5];
        double s2 = (adj[6] * p[6]) + (adj[7] * p[7]) + adj[8];
        return Multiply(m, [s0, 0, 0, 0, s1, 0, 0, 0, s2]);
    }

    /// <summary>
    /// A 3 x 3 matrix's adjugate: its inverse times its determinant.
    /// </summary>
    /// <param name="m">The matrix, row by row.</param>
    /// <returns>The adjugate, row by row.</returns>
    private static double[] Adjugate(double[] m)
    {
        return
        [
            (m[4] * m[8]) - (m[5] * m[7]), (m[2] * m[7]) - (m[1] * m[8]), (m[1] * m[5]) - (m[2] * m[4]),
            (m[5] * m[6]) - (m[3] * m[8]), (m[0] * m[8]) - (m[2] * m[6]), (m[2] * m[3]) - (m[0] * m[5]),
            (m[3] * m[7]) - (m[4] * m[6]), (m[1] * m[6]) - (m[0] * m[7]), (m[0] * m[4]) - (m[1] * m[3]),
        ];
    }

    /// <summary>
    /// Multiply two 3 x 3 matrices.
    /// </summary>
    /// <param name="a">The left matrix, row by row.</param>
    /// <param name="b">The right matrix, row by row.</param>
    /// <returns>The product, row by row.</returns>
    private static double[] Multiply(double[] a, double[] b)
    {
        double[] c = new double[9];
        for (int row = 0; row < 3; row++)
        {
            for (int col = 0; col < 3; col++)
            {
                c[(3 * row) + col] = (a[3 * row] * b[col]) + (a[(3 * row) + 1] * b[3 + col]) + (a[(3 * row) + 2] * b[6 + col]);
            }
        }

        return c;
    }
}
