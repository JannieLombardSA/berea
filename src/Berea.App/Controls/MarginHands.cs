// MARGIN HANDS: the margin around a paragraph whose sentences can be chosen (Controls/InitialTextBlock), where the
// pointing hands beside chosen sentences are drawn. A text block draws nothing outside its own text, so the hands are
// drawn by this margin instead. It takes the room on the text's left from the card or scroll it stands in (style file:
// a left padding, and a negative left margin of the same size), so the words stay exactly where they were.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Berea.App.Controls;

/// <summary>
/// A margin around a selectable paragraph that draws the pointing hands of its chosen sentences.
/// </summary>
public sealed class MarginHands : Decorator
{
    /// <summary>
    /// Draw the hands, through the paragraph, which knows where its sentences stand.
    /// </summary>
    /// <param name="context">Where to draw.</param>
    public override void Render(DrawingContext context)
    {
        base.Render(context);
        if (Child is not InitialTextBlock text)
        {
            return;
        }

        Rect place = text.Bounds;
        using (context.PushTransform(Matrix.CreateTranslation(place.X, place.Y)))
        {
            text.DrawHands(context, place.X);
        }
    }
}
