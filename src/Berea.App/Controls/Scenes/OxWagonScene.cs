// OX-WAGON: an ox-wagon with its canvas tent travels across the veld, to the left, the oxen in front pulling it: the
// oxen walk, the wheels turn, a Boer walks beside them with his whip, dust rises behind the wagon, and thorn trees pass
// by from left to right, as the veld seems to move past someone travelling left. For cards about journeys by ox-wagon (the
// Voortrekkers, ds. Van der Hoff's travels through the Transvaal).

namespace Berea.App.Controls.Scenes;

/// <summary>
/// An ox-wagon on the veld.
/// </summary>
internal sealed class OxWagonScene : Scene
{
    /// <summary>How fast the veld passes, in scene units a second.</summary>
    private const double Speed = 28;

    /// <summary>Where the oxen walk, from the front.</summary>
    private static readonly double[] Oxen = [58, 104, 150];

    /// <inheritdoc />
    public override double Period => 1.2;

    /// <inheritdoc />
    public override void Draw(SceneCanvas canvas, double seconds)
    {
        // The sky, the sun, the far hills and the veld.
        canvas.Box("#F2E3C0", 0, 0, SceneCanvas.Width, SceneCanvas.Height, false);
        canvas.Oval("#F2C46A", 330, 38, 16, 16, false);
        canvas.Shape("#D8C08A", "M0,120 C60,96 110,104 160,112 C220,94 290,98 380,116 V150 H0 Z", false);
        canvas.Box("#C9A56B", 0, 146, SceneCanvas.Width, 64, false);

        // Thorn trees and grass passing by.
        double passed = seconds * Speed;
        for (int tree = 0; tree < 3; tree++)
        {
            double x = (((tree * 160) + passed) % 480) - 60;
            using (canvas.Move(x, 0))
            {
                canvas.Line("#5A3A1E", 3, 40, 150, 44, 118);
                canvas.Shape("#7D8B4A", "M14,118 C20,106 66,104 76,116 C60,122 30,122 14,118 Z");
            }
        }

        for (int tuft = 0; tuft < 8; tuft++)
        {
            double x = (((tuft * 60) + (passed * 1.2)) % 480) - 20;
            using (canvas.Move(x, 0))
            {
                canvas.Shape(null, "M0,192 L4,182 M4,192 L6,180 M8,192 L12,184");
            }
        }

        // Dust rising behind the wagon.
        for (int puff = 0; puff < 3; puff++)
        {
            double age = ((seconds / 1.5) + (puff / 3.0)) % 1;
            using (canvas.Fade(0.5 * (1 - age)))
            {
                canvas.Oval("#E6D3A8", 344 + (age * 26), 168 - (age * 18), 6 + (age * 10), 4 + (age * 6), false);
            }
        }

        // The draught pole and the oxen, their legs moving in step, pair by pair.
        canvas.Line("#5A3A1E", 3, 40, 150, 232, 150);
        for (int i = 0; i < Oxen.Length; i++)
        {
            Ox(canvas, Oxen[i], Sway(seconds, Period, i * 0.33));
        }

        // The wagon: its bed, the canvas tent with its hoops, and the two wheels turning.
        canvas.Shape("#F7F0DC", "M234,132 C234,92 330,92 330,132 Z");
        canvas.Shape(null, "M258,132 C258,102 262,98 266,97 M282,132 V96 M306,132 C306,102 302,98 298,97");
        canvas.Box("#7A5230", 228, 132, 108, 20);
        // Rolling left, the wheels turn against the clock.
        double turn = -seconds * Speed / 16 * 180 / Math.PI;
        Wheel(canvas, 250, 160, 13, turn * 1.2);
        Wheel(canvas, 314, 156, 18, turn);

        // The Boer walking beside the oxen in his shirt, long trousers and leather hat, his whip raised.
        double step = Sway(seconds, Period);
        using (canvas.Move(0, -1.2 * Math.Abs(step)))
        {
            canvas.Boer(196, 188, step);
            canvas.Shape(null, "M212,114 C218,86 192,72 160,80");
        }
    }

    /// <summary>
    /// Draw one ox, seen from the side, walking.
    /// </summary>
    /// <param name="canvas">Where to draw.</param>
    /// <param name="x">The ox's middle.</param>
    /// <param name="stride">How far its legs are swung, from -1 to 1.</param>
    private static void Ox(SceneCanvas canvas, double x, double stride)
    {
        double swing = 5 * stride;
        canvas.Line("#3B2410", 3, x - 12, 150, x - 12 + swing, 170);
        canvas.Line("#3B2410", 3, x + 12, 150, x + 12 - swing, 170);
        canvas.Oval("#6B4A2A", x, 142, 21, 12);
        canvas.Oval("#6B4A2A", x - 24, 136, 7, 6);
        canvas.Shape(null, "M" + (x - 28) + ",130 C" + (x - 34) + ",124 " + (x - 32) + ",120 " + (x - 26) + ",121");
        canvas.Line("#3B2410", 3, x - 8, 150, x - 8 - swing, 170);
        canvas.Line("#3B2410", 3, x + 16, 150, x + 16 + swing, 170);
    }

    /// <summary>
    /// Draw a wooden wheel with its spokes, turned.
    /// </summary>
    /// <param name="canvas">Where to draw.</param>
    /// <param name="x">The hub's left position.</param>
    /// <param name="y">The hub's height.</param>
    /// <param name="radius">The wheel's radius.</param>
    /// <param name="degrees">How far it has turned.</param>
    private static void Wheel(SceneCanvas canvas, double x, double y, double radius, double degrees)
    {
        canvas.Oval("#8A6236", x, y, radius, radius);
        using (canvas.Turn(degrees, x, y))
        {
            canvas.Line("#3B2410", 2, x - radius, y, x + radius, y);
            canvas.Line("#3B2410", 2, x, y - radius, x, y + radius);
            canvas.Line("#3B2410", 2, x - (radius * 0.7), y - (radius * 0.7), x + (radius * 0.7), y + (radius * 0.7));
            canvas.Line("#3B2410", 2, x - (radius * 0.7), y + (radius * 0.7), x + (radius * 0.7), y - (radius * 0.7));
        }

        canvas.Oval("#5A3A1E", x, y, 3, 3, false);
    }
}
