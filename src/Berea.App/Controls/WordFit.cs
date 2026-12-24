// WORD FIT: holds a heading's text block and makes it a little smaller only when one of its words is too long for
// the line. Afrikaans joins words into long ones ("geloofsgeskiedenis", "Privaatheidsbeleid"); on a narrow phone at
// Groot or Groter such a word did not fit its line, and the text block broke it in the middle of the word. Inside a
// WordFit the text still wraps between words as before; only when a word would be broken is the whole heading drawn
// smaller, just enough for its longest word to fit. Everything else is left exactly as it was.
//
// How: the text is laid out at the width it has; if a line ends inside a word, it is laid out again a little wider
// and drawn scaled down to the same width, step by step, until every line ends between words (or the smallest size,
// SmallestScale, is reached). Used around the headings of cards and pages.

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;

namespace Berea.App.Controls;

/// <summary>
/// Shrinks its text block just enough that no word is broken across lines.
/// </summary>
public sealed class WordFit : Decorator
{
    /// <summary>The smallest the text is drawn: 65 % of its size, so it stays readable.</summary>
    private const double SmallestScale = 0.65;

    /// <summary>How much smaller each try is.</summary>
    private const double Step = 0.05;

    /// <summary>The scale the text is drawn at, from the last layout; 1 when it fits as it is.</summary>
    private double _scale = 1;

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        if (Child is not TextBlock text || double.IsInfinity(availableSize.Width))
        {
            _scale = 1;
            return base.MeasureOverride(availableSize);
        }

        double scale = 1;
        text.Measure(availableSize);
        while (BreaksAWord(text) && scale - Step >= SmallestScale)
        {
            scale -= Step;
            text.Measure(new Size(availableSize.Width / scale, double.PositiveInfinity));
        }

        _scale = scale;
        return new Size(Math.Min(text.DesiredSize.Width * scale, availableSize.Width), text.DesiredSize.Height * scale);
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Child is not TextBlock text)
        {
            return base.ArrangeOverride(finalSize);
        }

        text.RenderTransformOrigin = RelativePoint.TopLeft;
        text.RenderTransform = _scale < 1 ? new ScaleTransform(_scale, _scale) : null;
        text.Arrange(new Rect(0, 0, finalSize.Width / _scale, finalSize.Height / _scale));
        return finalSize;
    }

    /// <summary>
    /// Whether a line of the laid-out text ends inside a word (not at a space, a hyphen or a dash).
    /// </summary>
    /// <param name="text">The text block, measured.</param>
    /// <returns>True when a word is broken.</returns>
    internal static bool BreaksAWord(TextBlock text)
    {
        string words = text.Text ?? string.Empty;
        if (text.TextWrapping == TextWrapping.NoWrap || words.Length == 0)
        {
            return false;
        }

        IReadOnlyList<TextLine> lines = text.TextLayout.TextLines;
        for (int index = 0; index < lines.Count - 1; index++)
        {
            int end = lines[index].FirstTextSourceIndex + lines[index].Length;
            if (end > 0 && end < words.Length && !IsBreak(words[end - 1]) && !char.IsWhiteSpace(words[end]))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Whether a line may end after this character.
    /// </summary>
    /// <param name="character">The last character on the line.</param>
    /// <returns>True for a space, a hyphen, a dash or a slash.</returns>
    private static bool IsBreak(char character) =>
        char.IsWhiteSpace(character) || character is '-' or '\u2010' or '\u2013' or '\u2014' or '/';
}
