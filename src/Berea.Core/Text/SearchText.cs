// TEXT RULES FOR SEARCH: how what a user types is prepared before it becomes a search query.

using System.Text;

namespace Berea.Core.Text;

/// <summary>
/// Prepares search text typed by a user.
/// </summary>
/// <remarks>
/// SQLite's <c>unicode61</c> tokeniser (with <c>remove_diacritics 2</c>) folds ê, ë, ô, î and û to their plain
/// letters and treats apostrophes as separators, so the packs are indexed exactly as written. A user's query is
/// split into quoted words before it reaches SQLite, so here every apostrophe form becomes a space first: "’n",
/// "'n" and "`n" then all search for the word "n" (docs/STANDARD.md, section 9).
/// </remarks>
public static class SearchText
{
    /// <summary>
    /// Every character that is used as an apostrophe in Afrikaans or English text.
    /// </summary>
    /// <remarks>
    /// U+2019 right single quotation mark (the correct ’ in ’n), U+2018 left single quotation mark,
    /// U+02BC modifier letter apostrophe, U+0027 typewriter apostrophe and U+0060 grave accent,
    /// which some keyboards produce instead of an apostrophe.
    /// </remarks>
    private static readonly char[] Apostrophes = ['\u2019', '\u2018', '\u02BC', '\'', '`'];

    /// <summary>
    /// Change every apostrophe in the text to a space, and collapse runs of spaces.
    /// </summary>
    /// <param name="text">The text to prepare. May be empty; must not be null.</param>
    /// <returns>
    /// The text with apostrophes replaced, for example "’n Mens se troos" becomes "n Mens se troos".
    /// An empty string stays empty.
    /// </returns>
    public static string Normalise(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        StringBuilder result = new(text.Length);
        bool lastWasSpace = false;
        foreach (char c in text)
        {
            bool isSpace = char.IsWhiteSpace(c) || Array.IndexOf(Apostrophes, c) >= 0;
            if (isSpace)
            {
                // One space for any run of spaces and apostrophes, so "’n  mens" and "'n mens" index the same.
                if (!lastWasSpace && result.Length > 0)
                {
                    result.Append(' ');
                }

                lastWasSpace = true;
                continue;
            }

            result.Append(c);
            lastWasSpace = false;
        }

        return result.ToString().TrimEnd();
    }
}
