// LETTER: one passage of a scroll written as an old letter, which is what a scroll's Deel button shares (Views/LetterView
// draws it). Only scrolls have letters; a card is shared as it looks. Also the short caption that goes with the
// picture: the letter already carries the passage's words, so the caption only says what it is.

using System.Text;
using Berea.App.Feed;
using Berea.App.Resources;

namespace Berea.App.ViewModels;

/// <summary>
/// One passage of a scroll, ready to be written as a letter.
/// </summary>
public sealed class LetterViewModel : ViewModelBase
{
    /// <summary>The shortest text, in characters, that is written smaller so it stays on the page.</summary>
    private const int MediumLength = 170;

    /// <summary>The shortest text, in characters, that is written smallest; the page then grows with it.</summary>
    private const int LongLength = 300;

    /// <summary>The work's title, kept for a letter with other words (WithText).</summary>
    private readonly string _workTitle;

    /// <summary>The work's place, date and name, kept for a letter with other words (WithText).</summary>
    private readonly LetterSource? _look;

    /// <summary>
    /// Prepare a letter.
    /// </summary>
    /// <param name="workTitle">The work's title, e.g. "Luther: Die 95 Stellings (1517)".</param>
    /// <param name="label">The passage's label, e.g. "Stelling 27".</param>
    /// <param name="text">The passage's text.</param>
    /// <param name="look">The work's place, date and name for the letter; null if the shelf file has none.</param>
    public LetterViewModel(string workTitle, string label, string text, LetterSource? look)
    {
        ArgumentNullException.ThrowIfNull(text);
        _workTitle = workTitle;
        _look = look;
        Label = label;
        Text = text;
        PlaceAndDate = look?.PlaceAndDate ?? string.Empty;
        Source = look?.Source ?? workTitle;
        Caption = new StringBuilder()
            .Append('*').Append(label).Append("*\n")
            .Append(workTitle).Append('\n')
            .Append(Strings.Share_Attribution).ToString();
    }

    /// <summary>Gets the label, e.g. "Stelling 27".</summary>
    public string Label { get; }

    /// <summary>Gets the passage's text.</summary>
    public string Text { get; }

    /// <summary>Gets where and when the work was written, e.g. "Wittenberg, 31 Oktober 1517"; empty when not given.</summary>
    public string PlaceAndDate { get; }

    /// <summary>Gets the work the letter quotes, e.g. "Luther: Die 95 Stellings".</summary>
    public string Source { get; }

    /// <summary>Gets the text that goes with the shared picture, formatted for WhatsApp.</summary>
    public string Caption { get; }

    /// <summary>Gets a value indicating whether the text is written a size smaller.</summary>
    public bool IsMedium => Text.Length is >= MediumLength and < LongLength;

    /// <summary>Gets a value indicating whether the text is written smallest.</summary>
    public bool IsLong => Text.Length >= LongLength;

    /// <summary>
    /// The same letter with other words: the sentences chosen from this passage (TextSelection), shared as a letter.
    /// </summary>
    /// <param name="text">The words.</param>
    /// <returns>A letter with this one's label, place, date and source, and the given words.</returns>
    public LetterViewModel WithText(string text) => new(_workTitle, Label, text, _look);
}
