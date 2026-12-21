// SEARCH HIT: one passage found by a search, with the snippet that shows why it matched.

using Berea.Core.Packs;

namespace Berea.Core.Search;

/// <summary>
/// Which language index a hit was found in.
/// </summary>
public enum SearchLanguage
{
    /// <summary>The Afrikaans text.</summary>
    Afrikaans,

    /// <summary>The English source text.</summary>
    English,
}

/// <summary>
/// One passage found by a search.
/// </summary>
/// <param name="PackId">The id of the pack the passage belongs to, e.g. "heidelberg".</param>
/// <param name="PackTitle">Title of the work the passage belongs to, in Afrikaans.</param>
/// <param name="Passage">The passage itself.</param>
/// <param name="MarkedQuestion">
/// The question in the language the match was found in, with each matched word between <see cref="MarkStart"/> and
/// <see cref="MarkEnd"/>.
/// </param>
/// <param name="Snippet">A few words of the answer around the match, marked the same way.</param>
/// <param name="Language">The language the match was found in.</param>
public sealed record SearchHit(
    string PackId, string PackTitle, Passage Passage, string MarkedQuestion, string Snippet, SearchLanguage Language)
{
    /// <summary>
    /// Marks the start of a matched word in <see cref="Snippet"/>. A control character, so it can never occur in a
    /// text itself.
    /// </summary>
    public const char MarkStart = '\u0001';

    /// <summary>
    /// Marks the end of a matched word in <see cref="Snippet"/>.
    /// </summary>
    public const char MarkEnd = '\u0002';
}
