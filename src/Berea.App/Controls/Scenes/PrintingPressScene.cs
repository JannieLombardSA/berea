// PRINTING PRESS: a printer pulls the bar of a wooden hand press; the platen comes down on the paper and goes up
// again; the printed sheet is carried to the pile on the table, and his helper nods. For cards about a book or paper
// that came from the press (Calvin's Institusie at Basel, the Kerkbode).

namespace Berea.App.Controls.Scenes;

/// <summary>
/// A printing shop at work.
/// </summary>
internal sealed class PrintingPressScene : Scene
{
    /// <inheritdoc />
    public override double StillTime => 1.7;

    /// <inheritdoc />
    public override void Draw(SceneCanvas canvas, double seconds)
    {
        double phase = Phase(seconds);
        double press = Keys(phase, (0.2, 0), (0.35, 1), (0.5, 1), (0.65, 0));

        // The room: a plastered wall, a wooden floor, and a window whose light falls across the press.
        canvas.Box("#EAD9B6", 0, 0, SceneCanvas.Width, SceneCanvas.Height, false);
        canvas.Box("#C7A574", 0, 176, SceneCanvas.Width, 34, false);
        canvas.Shape("#F7EBCD", "M150,30 A26,26 0 0 1 202,30 V80 H150 Z");
        canvas.Shape(null, "M176,4 V80 M150,48 H202");
        using (canvas.Fade(0.4 + (0.1 * Sway(seconds, 5))))
        {
            canvas.Shape("#FFF6DC", "M150,80 L202,80 L250,176 L120,176 Z", false);
        }

        // The table with the printed pile, which grows as each sheet arrives.
        canvas.Box("#8A6236", 50, 150, 90, 8);
        canvas.Line("#3B2410", 1.6, 58, 158, 58, 176);
        canvas.Line("#3B2410", 1.6, 132, 158, 132, 176);
        double pile = Keys(phase, (0.88, 10), (0.92, 12));
        canvas.Box("#FFFDF5", 68, 150 - pile, 46, pile);

        // The helper beside the table, who nods as the sheet is laid down.
        using (canvas.Turn(Keys(phase, (0.8, 0), (0.88, 6), (1, 0)), 96, 118))
        {
            canvas.Person(96, 176, "#2F4F46", "#3B2410");
        }

        // The press: two posts, the head, the screw, the bed with its sheet, and the platen that comes down.
        canvas.Box("#7A5230", 212, 40, 10, 136);
        canvas.Box("#7A5230", 294, 40, 10, 136);
        canvas.Box("#6A4626", 204, 32, 108, 12);
        canvas.Box("#9C7A4C", 252, 44, 12, 40);
        canvas.Box("#6A4626", 216, 150, 84, 10);
        canvas.Box("#FFFDF5", 224, 144, 68, 6);
        using (canvas.Move(0, 16 * press))
        {
            canvas.Box("#9C7A4C", 254, 74, 8, 12, false);
            canvas.Box("#8A6236", 226, 84, 64, 12);
        }

        // The printer, and the bar he pulls, turning on the screw.
        canvas.Person(336, 176, "#5A3A1E", "#2B1A0C");
        canvas.Box("#D8C49A", 324, 128, 24, 44);
        using (canvas.Turn(28 * press, 258, 62))
        {
            canvas.Line("#5A3A1E", 5, 258, 62, 330, 62);
            canvas.Oval("#5A3A1E", 258, 62, 5, 5, false);
            canvas.Line("#5A3A1E", 4, 326, 120, 330, 64);
        }

        // The printed sheet, carried from the press to the pile.
        double carried = Keys(phase, (0.64, 0), (0.9, -150));
        double shown = Keys(phase, (0.6, 0), (0.64, 1), (0.9, 1), (0.97, 0));
        using (canvas.Fade(shown))
        using (canvas.Move(carried, carried < 0 ? -6 : 0))
        {
            canvas.Box("#FFFDF5", 226, 132, 46, 12);
            canvas.Line("#3B2410", 0.8, 230, 136, 268, 136);
            canvas.Line("#3B2410", 0.8, 230, 140, 260, 140);
        }
    }
}
