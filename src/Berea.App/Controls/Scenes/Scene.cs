// SCENE: one small, gentle cartoon that stands at the top of a card whose words it fits (Controls/SceneView): a
// printing shop for a book that came from the press, a synod at its table, an ox-wagon on the veld. The figures are
// faceless, as in the period's woodcuts; nobody is mocked; God and Christ are never drawn (Heidelberg Catechism,
// questions 96 to 98). A scene shows only what its card's source says.
//
// A scene draws one frame for a moment in time. It repeats every Period seconds, and with animations off it shows the
// frame at StillTime, chosen so the picture tells its story standing still.

namespace Berea.App.Controls.Scenes;

/// <summary>
/// One card scene.
/// </summary>
internal abstract class Scene
{
    /// <summary>Gets how long one round of the scene lasts, in seconds.</summary>
    public virtual double Period => 4;

    /// <summary>Gets the moment shown when animations are off, in seconds.</summary>
    public virtual double StillTime => 1.6;

    /// <summary>
    /// Find a scene by the name a card gives it.
    /// </summary>
    /// <param name="name">The name, e.g. "drukpers"; null or unknown for none.</param>
    /// <returns>The scene; null for none.</returns>
    public static Scene? Named(string? name) => name switch
    {
        "drukpers" => new PrintingPressScene(),
        "gemeente" => new CongregationScene(),
        "sinode" => new SynodScene(),
        "ossewa" => new OxWagonScene(),
        "skepe" => new ShipsScene(),
        "huisgodsdiens" => new HomeWorshipScene(),
        "ballingskap" => new ExileReadingScene(),
        _ => null,
    };

    /// <summary>
    /// Draw the frame for a moment in the scene's round.
    /// </summary>
    /// <param name="canvas">Where to draw, in scene units.</param>
    /// <param name="seconds">The moment, in seconds since the scene began.</param>
    public abstract void Draw(SceneCanvas canvas, double seconds);

    /// <summary>
    /// How far through its round the scene is.
    /// </summary>
    /// <param name="seconds">The moment, in seconds.</param>
    /// <returns>From 0 at the round's start to just under 1 at its end.</returns>
    protected double Phase(double seconds) => (seconds % Period) / Period;

    /// <summary>
    /// A value that moves smoothly through key values at key points of the round, as an animator's keyframes do.
    /// </summary>
    /// <param name="phase">How far through the round, from 0 to 1.</param>
    /// <param name="keys">The key points and their values, in order of point.</param>
    /// <returns>The value at this point: eased between the keys on either side, held before the first and after the last.</returns>
    protected static double Keys(double phase, params (double At, double Value)[] keys)
    {
        ArgumentNullException.ThrowIfNull(keys);
        if (phase <= keys[0].At)
        {
            return keys[0].Value;
        }

        for (int i = 1; i < keys.Length; i++)
        {
            if (phase <= keys[i].At)
            {
                double span = keys[i].At - keys[i - 1].At;
                double x = span <= 0 ? 1 : (phase - keys[i - 1].At) / span;
                double eased = x * x * (3 - (2 * x));
                return keys[i - 1].Value + ((keys[i].Value - keys[i - 1].Value) * eased);
            }
        }

        return keys[^1].Value;
    }

    /// <summary>
    /// A gentle swing between -1 and 1.
    /// </summary>
    /// <param name="seconds">The moment, in seconds.</param>
    /// <param name="period">How long one swing lasts, in seconds.</param>
    /// <param name="offset">Where in its swing it starts, from 0 to 1, so things side by side do not move as one.</param>
    /// <returns>The swing's position.</returns>
    protected static double Sway(double seconds, double period, double offset = 0) =>
        Math.Sin(2 * Math.PI * ((seconds / period) + offset));
}
