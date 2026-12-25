// SHIPS: three ships sail into a bay below a flat-topped mountain: the sea moves, the ships rise and rock on the
// waves, their flags blow, and gulls fly over. For the card on Van Riebeeck's arrival in Table Bay on 6 April 1652 with
// the Drommedaris, the Reijger and the Goede Hoop.

namespace Berea.App.Controls.Scenes;

/// <summary>
/// Three ships coming into a bay.
/// </summary>
internal sealed class ShipsScene : Scene
{
    /// <summary>Where the three ships ride, and how large each is drawn.</summary>
    private static readonly (double X, double Y, double Size)[] Ships = [(78, 150, 1.0), (178, 142, 0.8), (262, 136, 0.62)];

    /// <inheritdoc />
    public override double Period => 4;

    /// <inheritdoc />
    public override void Draw(SceneCanvas canvas, double seconds)
    {
        // The sky, the flat-topped mountain over the bay, and the sea.
        canvas.Box("#EFE2C4", 0, 0, SceneCanvas.Width, SceneCanvas.Height, false);
        canvas.Shape("#B8A57E", "M232,112 L262,74 H336 L372,112 Z", false);
        canvas.Shape(null, "M262,74 H336");
        canvas.Box("#6E8C8A", 0, 110, SceneCanvas.Width, 100, false);

        // Gulls crossing the sky.
        for (int gull = 0; gull < 3; gull++)
        {
            double x = ((seconds * 22) + (gull * 130)) % 440 - 30;
            double flap = 2 * Sway(seconds, 0.5, gull * 0.3);
            using (canvas.Move(x, 30 + (gull * 14)))
            {
                canvas.Line("#3B2410", 1.4, 0, 0, 6, -3 - flap);
                canvas.Line("#3B2410", 1.4, 6, -3 - flap, 12, 0);
            }
        }

        // The ships, each riding the waves a little out of step with the others.
        for (int i = Ships.Length - 1; i >= 0; i--)
        {
            (double x, double y, double size) = Ships[i];
            double bob = 2.5 * Sway(seconds, Period, i * 0.3);
            double rock = 3 * Sway(seconds, Period, (i * 0.3) + 0.25);
            using (canvas.Move(x, y + bob))
            using (canvas.Turn(rock, 0, 0))
            using (canvas.Stretch(size, size, 0, 0))
            {
                Ship(canvas, seconds + i);
            }
        }

        // The waves in front, moving towards the shore.
        canvas.Wave("#8FA9A4", 2, 166, 3, 40, seconds * 18);
        canvas.Wave("#A9BFB9", 2, 184, 3, 52, -seconds * 14);
        canvas.Wave("#8FA9A4", 2, 200, 3, 46, seconds * 22);
    }

    /// <summary>
    /// Draw one ship at the origin, its waterline at 0: the hull, three masts with their sails, and a flag.
    /// </summary>
    /// <param name="canvas">Where to draw.</param>
    /// <param name="seconds">The moment, for the flag's blowing.</param>
    private static void Ship(SceneCanvas canvas, double seconds)
    {
        canvas.Line("#3B2410", 2, -20, -2, -20, -62);
        canvas.Line("#3B2410", 2, 4, -2, 4, -74);
        canvas.Line("#3B2410", 2, 26, -2, 26, -54);
        canvas.Shape("#F7F0DC", "M-34,-56 C-22,-50 -22,-28 -34,-20 H-6 C-14,-28 -14,-50 -6,-56 Z");
        canvas.Shape("#F7F0DC", "M-12,-68 C2,-62 2,-34 -12,-24 H20 C10,-34 10,-62 20,-68 Z");
        canvas.Shape("#F7F0DC", "M14,-50 C24,-44 24,-28 14,-22 H38 C30,-28 30,-44 38,-50 Z");
        double blow = 1 + (0.15 * Sway(seconds, 0.8));
        using (canvas.Stretch(blow, 1, 4, -74))
        {
            canvas.Shape("#A32D2D", "M4,-74 L18,-71 L4,-67 Z", false);
        }

        canvas.Shape("#5A3A1E", "M-44,-4 H48 L38,12 H-36 Z");
        canvas.Line("#3B2410", 1.2, -38, 2, 42, 2);
    }
}
