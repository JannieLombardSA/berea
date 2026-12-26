// EXILE READING: an old man reading the Bible at a table by a tall window while rain runs down the panes, as Kruger
// spent his days in exile in the Netherlands: the rain falls, the lamp glows, and now and then he turns a page.
// For cards about reading Scripture in hard times.

namespace Berea.App.Controls.Scenes;

/// <summary>
/// An old man reading the Bible by a rainy window.
/// </summary>
internal sealed class ExileReadingScene : Scene
{
    /// <inheritdoc />
    public override double Period => 8;

    /// <inheritdoc />
    public override void Draw(SceneCanvas canvas, double seconds)
    {
        // The room: a panelled wall and a tall window with a grey sky.
        canvas.Box("#D9CBB0", 0, 0, SceneCanvas.Width, SceneCanvas.Height, false);
        canvas.Box("#B79F7A", 0, 120, SceneCanvas.Width, 90, false);
        canvas.Box("#8C9AA6", 230, 20, 100, 110);

        // Rain running down the window: short streaks falling, each lane a little out of step.
        for (int lane = 0; lane < 9; lane++)
        {
            double fall = ((seconds / 0.9) + (lane * 0.37)) % 1;
            double x = 238 + (lane * 10.5);
            double y = 22 + (fall * 100);
            using (canvas.Fade(0.7))
            {
                canvas.Line("#DCE4EA", 1.4, x, y, x - 2, y + 9);
            }
        }

        canvas.Line("#6B4A2A", 4, 280, 20, 280, 130);
        canvas.Line("#6B4A2A", 4, 230, 75, 330, 75);
        canvas.Box("#6B4A2A", 224, 128, 112, 6, false);

        // The lamp's glow, breathing a little.
        using (canvas.Fade(0.3 + (0.05 * Sway(seconds, 1.1))))
        {
            canvas.Oval("#F5D98A", 120, 118, 90, 60, false);
        }

        // The old man in his dark coat, his hair grey, behind the table.
        canvas.Person(150, 165, "#2B2A2E", "#CFC8BA");

        // The table, the lamp, and the open Bible.
        canvas.Box("#5A3A1E", 40, 165, 230, 45, false);
        canvas.Box("#4A2E18", 40, 165, 230, 5, false);
        canvas.Box("#8A6A3A", 70, 140, 6, 25);
        canvas.Oval("#F5D98A", 73, 135, 9, 10);
        canvas.Shape("#3A2414", "M118,177 L150,173 L182,177 L182,185 L150,182 L118,185 Z");
        canvas.Shape("#F7EEDC", "M122,175 L150,171 L150,180 L122,183 Z");
        canvas.Shape("#F7EEDC", "M150,171 L178,175 L178,183 L150,180 Z");

        double phase = Phase(seconds);
        double turned = Keys(phase, (0.75, 1), (0.88, -1));
        using (canvas.Fade(phase > 0.9 ? 1 - ((phase - 0.9) / 0.08) : 1))
        using (canvas.Stretch(turned, 1, 150, 175))
        {
            canvas.Shape("#FBF6EA", "M150,171 L176,174.5 L176,182 L150,180 Z");
        }
    }
}
