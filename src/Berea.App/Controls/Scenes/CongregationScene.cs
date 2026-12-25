// CONGREGATION: a congregation, seen from behind, singing in a church: candles flicker, light falls through the
// middle window, the people sway a little as they sing, and notes rise. For cards about singing.

namespace Berea.App.Controls.Scenes;

/// <summary>
/// A congregation singing.
/// </summary>
internal sealed class CongregationScene : Scene
{
    /// <summary>The coats of the people, in turn.</summary>
    private static readonly string[] Coats = ["#2F3A44", "#4A2E22", "#2F4F46", "#3B2B4A", "#5A3A1E"];

    /// <inheritdoc />
    public override double Period => 3.2;

    /// <inheritdoc />
    public override void Draw(SceneCanvas canvas, double seconds)
    {
        // The church: its wall, three arched windows, the light from the middle one, and the floor.
        canvas.Box("#E4D2AC", 0, 0, SceneCanvas.Width, SceneCanvas.Height, false);
        canvas.Shape("#F3E4C2", "M60,150 V70 A30,30 0 0 1 120,70 V150 M160,150 V60 A30,30 0 0 1 220,60 V150 M260,150 V70 A30,30 0 0 1 320,70 V150");
        using (canvas.Fade(0.45 + (0.12 * Sway(seconds, 5))))
        {
            canvas.Shape("#FFF6DC", "M160,60 L220,60 L260,200 L120,200 Z", false);
        }

        canvas.Box("#B99466", 0, 160, SceneCanvas.Width, 50, false);

        // A candle at either side, their flames never quite still.
        Candle(canvas, 28, seconds, 0);
        Candle(canvas, 352, seconds, 0.4);

        // Notes rising from the singing, each a little after the last.
        for (int note = 0; note < 4; note++)
        {
            double rise = ((seconds / Period) + (note * 0.25)) % 1;
            double x = 110 + (note * 46) + (14 * rise);
            double y = 140 - (70 * rise);
            using (canvas.Fade(rise < 0.15 ? rise / 0.15 : 1 - rise))
            {
                canvas.Oval("#7A2E22", x, y, 4, 3, false);
                canvas.Line("#7A2E22", 1.4, x + 3.5, y, x + 3.5, y - 14);
                canvas.Line("#7A2E22", 1.4, x + 3.5, y - 14, x + 8, y - 10);
            }
        }

        // The people, in two rows, swaying a little out of step.
        int person = 0;
        for (int row = 0; row < 2; row++)
        {
            for (int seat = 0; seat < 7; seat++)
            {
                double x = 48 + (seat * 48) + (row == 1 ? 24 : 0);
                double y = row == 1 ? 182 : 164;
                double sway = -1.6 * (0.5 + (0.5 * Sway(seconds, 1.6, person * 0.14)));
                using (canvas.Move(0, sway))
                {
                    canvas.Shape(Coats[(seat + row) % Coats.Length], $"M{x - 18},{y + 20} C{x - 18},{y - 4} {x + 18},{y - 4} {x + 18},{y + 20}Z");
                    canvas.Oval(row == 1 ? "#5A3A1E" : "#6B4A2A", x, y - 12, 10, 10);
                }

                person++;
            }
        }
    }

    /// <summary>
    /// Draw a candle with its flickering flame.
    /// </summary>
    /// <param name="canvas">Where to draw.</param>
    /// <param name="x">The candle's middle.</param>
    /// <param name="seconds">The moment, in seconds.</param>
    /// <param name="offset">Where its flicker starts, so two candles do not flicker as one.</param>
    internal static void Candle(SceneCanvas canvas, double x, double seconds, double offset)
    {
        canvas.Box("#F7EEDC", x - 4, 120, 8, 40);
        double flicker = Sway(seconds, 0.7, offset);
        using (canvas.Stretch(1 - (0.12 * flicker), 1 + (0.15 * flicker), x, 121))
        {
            canvas.Oval("#F2A43A", x, 113, 4, 8, false);
        }
    }
}
