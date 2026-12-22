// COVER GEOMETRY TESTS: the words on a book's angled cover land where they should. A flat box mapped onto four
// corners must put each of its corners exactly on them, and its middle inside the shape.

using Berea.App.Feed;
using Berea.App.Library;

namespace Berea.App.Tests;

/// <summary>
/// Tests for <see cref="CoverGeometry"/>.
/// </summary>
public sealed class CoverGeometryTests
{
    /// <summary>The Dordt book's gilt frame, as measured on its shelf picture.</summary>
    private static readonly CoverFrameSource DordtFrame = new(75, 370, 25, 45, 615, 598);

    /// <summary>
    /// The band follows the cover's slope: it is lower on the right where the top edge is, and scaled to the size
    /// the picture is shown at.
    /// </summary>
    [Fact]
    public void TheBandFollowsTheSlopingCover()
    {
        double[] band = CoverGeometry.Band(DordtFrame, 0.08, 0.27, CoverGeometry.PictureWidth);

        Assert.Equal(75 + 14, band[0], 6);
        Assert.Equal(370 - 14, band[2], 6);
        Assert.True(band[3] > band[1], "the top edge slopes down to the right");
        Assert.True(band[5] > band[1], "the band's bottom lies below its top");

        double[] shown = CoverGeometry.Band(DordtFrame, 0.08, 0.27, 110);
        Assert.Equal(band[0] * 110 / 390, shown[0], 6);
    }

    /// <summary>
    /// Each corner of the flat box lands exactly on its corner of the band.
    /// </summary>
    [Fact]
    public void TheBoxCornersLandOnTheBandCorners()
    {
        double[] band = CoverGeometry.Band(DordtFrame, 0.08, 0.27, 110);
        double[] h = CoverGeometry.BoxTo(150, 76, band);

        (double x, double y)[] box = [(0, 0), (150, 0), (0, 76), (150, 76)];
        for (int i = 0; i < 4; i++)
        {
            (double x, double y) = CoverGeometry.Map(h, box[i].x, box[i].y);
            Assert.Equal(band[2 * i], x, 6);
            Assert.Equal(band[(2 * i) + 1], y, 6);
        }
    }

    /// <summary>
    /// Four corners are needed; anything else is refused rather than drawn wrongly.
    /// </summary>
    [Fact]
    public void FewerThanFourCornersAreRefused()
    {
        Assert.Throws<ArgumentException>(() => CoverGeometry.BoxTo(150, 76, [0, 0, 1, 1]));
    }
}
