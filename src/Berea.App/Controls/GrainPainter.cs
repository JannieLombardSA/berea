// GRAIN PAINTER: lays the paper or leather grain over an area by drawing its small picture tile after tile. The
// grain could be a tiled ImageBrush on its own, but on Android a tiled ImageBrush draws only some of its tiles, which
// left lone squares of grain on a smooth page. Drawing the tiles one by one looks the same everywhere. The page's
// grain layer (GrainLayer) and every card (CardFrame) use this, so the grain is drawn in one place only.

using Avalonia;
using Avalonia.Media;

namespace Berea.App.Controls;

/// <summary>
/// Draws the grain over an area, tile by tile.
/// </summary>
public static class GrainPainter
{
    /// <summary>
    /// Lay the grain over an area. A tiled image brush (the style file's GrainBrush) is drawn tile by tile at the
    /// tile size its DestinationRect gives; any other brush simply fills the area.
    /// </summary>
    /// <param name="context">Where to draw.</param>
    /// <param name="brush">The grain; nothing is drawn when it is null.</param>
    /// <param name="area">The area to cover, with its rounded corners.</param>
    public static void Paint(DrawingContext context, IBrush? brush, RoundedRect area)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (brush is null || area.Rect.Width <= 0 || area.Rect.Height <= 0)
        {
            return;
        }

        if (brush is not ImageBrush { Source: IImage picture } grain)
        {
            context.DrawRectangle(brush, null, area);
            return;
        }

        Size tile = grain.DestinationRect.Unit == RelativeUnit.Absolute
            ? grain.DestinationRect.Rect.Size
            : picture.Size;
        if (tile.Width <= 0 || tile.Height <= 0)
        {
            return;
        }

        Rect source = new(picture.Size);
        Rect rect = area.Rect;

        // Tiles start on the same grid wherever the area lies, so neighbouring areas line up.
        double left = Math.Floor(rect.X / tile.Width) * tile.Width;
        double top = Math.Floor(rect.Y / tile.Height) * tile.Height;
        using (context.PushClip(area))
        using (context.PushOpacity(grain.Opacity))
        {
            for (double y = top; y < rect.Bottom; y += tile.Height)
            {
                for (double x = left; x < rect.Right; x += tile.Width)
                {
                    context.DrawImage(picture, source, new Rect(x, y, tile.Width, tile.Height));
                }
            }
        }
    }
}
