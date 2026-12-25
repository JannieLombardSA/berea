// SYNOD: ministers in black with white ruffs sit at a long table covered in green cloth; one stands at the lectern and
// speaks, his hand rising as he makes his point; the clerk writes; the candles burn. For cards about a synod or a
// confession drawn up together (Dordrecht 1618-1619, the Scots Confession of 1560).

namespace Berea.App.Controls.Scenes;

/// <summary>
/// A synod at its table.
/// </summary>
internal sealed class SynodScene : Scene
{
    /// <summary>Where the seated ministers sit.</summary>
    private static readonly double[] Seats = [96, 146, 196, 246];

    /// <inheritdoc />
    public override double Period => 5;

    /// <inheritdoc />
    public override double StillTime => 2.5;

    /// <inheritdoc />
    public override void Draw(SceneCanvas canvas, double seconds)
    {
        double phase = Phase(seconds);

        // The hall: panelled wall and a tall window with its light.
        canvas.Box("#E2D0A8", 0, 0, SceneCanvas.Width, SceneCanvas.Height, false);
        canvas.Box("#CDB386", 0, 118, SceneCanvas.Width, 92, false);
        canvas.Shape("#F5E8C8", "M170,100 V40 A20,20 0 0 1 210,40 V100 Z");
        canvas.Shape(null, "M190,20 V100 M170,60 H210");

        // The clerk at the table's end, writing.
        canvas.Person(46, 170, "#262626", "#4A4A4A", ruff: true);

        // The seated ministers, each nodding now and then.
        for (int i = 0; i < Seats.Length; i++)
        {
            double nod = Keys((phase + (i * 0.23)) % 1, (0.6, 0), (0.68, 5), (0.78, 0));
            using (canvas.Turn(nod, Seats[i], 116))
            {
                canvas.Person(Seats[i], 170, "#262626", i % 2 == 0 ? "#4A4A4A" : "#8C8C8C", ruff: true);
            }
        }

        // The table, its cloth, the papers, and two candles.
        canvas.Box("#3E5B3A", 20, 158, 270, 52);
        canvas.Line("#2B3F28", 2, 20, 158, 290, 158);
        canvas.Box("#FFFDF5", 36, 150, 26, 8);
        canvas.Box("#FFFDF5", 182, 151, 22, 7);
        CongregationScene.Candle(canvas, 122, seconds, 0);
        CongregationScene.Candle(canvas, 222, seconds, 0.5);

        // The clerk's quill, moving across his page.
        double writing = Sway(seconds, 0.6);
        canvas.Line("#3B2410", 1.4, 50 + (4 * writing), 150, 60 + (4 * writing), 132);

        // The speaker at the lectern, his hand rising and falling as he speaks.
        canvas.Person(334, 204, "#262626", "#4A4A4A", ruff: true);
        canvas.Box("#7A5230", 300, 182, 36, 28);
        canvas.Box("#6A4626", 296, 178, 44, 6);
        double hand = Keys(phase, (0.1, 0), (0.3, 1), (0.55, 1), (0.75, 0));
        using (canvas.Turn(-50 * hand, 322, 160))
        {
            canvas.Line("#262626", 5, 322, 160, 306, 180);
            canvas.Oval("#E9C9A0", 305, 182, 4, 4, false);
        }
    }
}
