// HOME WORSHIP: a Boer family at the table at night, as Kruger tells it of his youth on the trek: the father reads
// from the open Bible by candlelight and the children listen; the candle flickers, the father turns a page now and
// then, and the children lean in a little. For cards about the Word taught at home.

namespace Berea.App.Controls.Scenes;

/// <summary>
/// A family reading the Bible at the table by candlelight.
/// </summary>
internal sealed class HomeWorshipScene : Scene
{
    /// <summary>The children's clothes, in turn.</summary>
    private static readonly string[] Clothes = ["#7A5A3A", "#4F5A3A", "#6A3A2E"];

    /// <inheritdoc />
    public override double Period => 6;

    /// <inheritdoc />
    public override void Draw(SceneCanvas canvas, double seconds)
    {
        // The room at night: a dark plastered wall, a small window with the night and a star, and the father's leather
        // hat on its peg.
        canvas.Box("#4A3A2C", 0, 0, SceneCanvas.Width, SceneCanvas.Height, false);
        canvas.Box("#1F2A3A", 40, 34, 46, 54);
        canvas.Line("#4A3A2C", 3, 63, 34, 63, 88);
        canvas.Line("#4A3A2C", 3, 40, 61, 86, 61);
        using (canvas.Fade(0.6 + (0.4 * Sway(seconds, 2.3))))
        {
            canvas.Oval("#F7EBC0", 52, 46, 1.8, 1.8, false);
        }

        canvas.Line("#2B1A0C", 3, 330, 40, 330, 48);
        canvas.Shape("#6B4423", "M318,62 C318,50 342,50 342,62 Z");
        canvas.Oval("#6B4423", 330, 62, 22, 4);

        // The warm light of the candle on the wall around it, breathing with the flame.
        using (canvas.Fade(0.28 + (0.06 * Sway(seconds, 0.7))))
        {
            canvas.Oval("#F2C46A", 190, 110, 120, 80, false);
        }

        // The children on either side, leaning in a little as they listen, then the father behind the table.
        double lean = 1.5 * Sway(seconds, Period / 2);
        Child(canvas, 92, 0, lean);
        Child(canvas, 128, 1, -lean);
        Child(canvas, 262, 2, lean);
        canvas.Person(190, 160, "#EFE6CF", "#5A3A1E");

        // The table, the candle on it, and the open Bible before the father.
        canvas.Box("#6B4A2A", 0, 160, SceneCanvas.Width, 50, false);
        canvas.Box("#5A3A1E", 0, 160, SceneCanvas.Width, 5, false);
        CongregationScene.Candle(canvas, 300, seconds, 0.2);
        Bible(canvas, seconds);
    }

    /// <summary>
    /// Draw a child seated at the table: smaller than a grown figure, leaning a little.
    /// </summary>
    /// <param name="canvas">Where to draw.</param>
    /// <param name="x">The child's middle.</param>
    /// <param name="turn">Which clothes the child wears.</param>
    /// <param name="lean">How far the child leans, in scene units.</param>
    private static void Child(SceneCanvas canvas, double x, int turn, double lean)
    {
        using (canvas.Move(lean, 0))
        using (canvas.Stretch(0.72, 0.72, x, 160))
        {
            canvas.Person(x, 160, Clothes[turn % Clothes.Length], turn == 1 ? "#C9A15A" : "#5A3A1E");
        }
    }

    /// <summary>
    /// Draw the open Bible, its right page turning over once in each round.
    /// </summary>
    /// <param name="canvas">Where to draw.</param>
    /// <param name="seconds">The moment, in seconds.</param>
    private void Bible(SceneCanvas canvas, double seconds)
    {
        canvas.Shape("#3A2414", "M158,172 L190,168 L222,172 L222,180 L190,177 L158,180 Z");
        canvas.Shape("#F7EEDC", "M162,170 L190,166 L190,175 L162,178 Z");
        canvas.Shape("#F7EEDC", "M190,166 L218,170 L218,178 L190,175 Z");

        // The page turns between 70% and 85% of the round: it folds over the spine from right to left.
        // The turned page then fades into the left one, and the next page shows on the right again.
        double phase = Phase(seconds);
        double turned = Keys(phase, (0.70, 1), (0.85, -1));
        using (canvas.Fade(phase > 0.88 ? 1 - ((phase - 0.88) / 0.1) : 1))
        using (canvas.Stretch(turned, 1, 190, 170))
        {
            canvas.Shape("#FBF6EA", "M190,166 L216,169.5 L216,177 L190,175 Z");
        }
    }
}
