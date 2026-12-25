// QUOTE CARD: the sentences a reader chose from a passage of a book (TextSelection), drawn as a card of their own
// when shared as a picture (Views/QuoteCardView). A scroll's chosen words become a letter instead (LetterViewModel).

namespace Berea.App.ViewModels;

/// <summary>
/// Chosen words and where they come from, ready to be drawn as a card.
/// </summary>
/// <param name="text">The chosen words.</param>
/// <param name="source">Where they come from, e.g. "Calvyn: Institusie …, Boek 1, hoofstuk 1 · Afdeling 1".</param>
public sealed class QuoteCardViewModel(string text, string source) : ViewModelBase
{
    /// <summary>Gets the chosen words.</summary>
    public string Text { get; } = text;

    /// <summary>Gets where they come from.</summary>
    public string Source { get; } = source;
}
