// SEARCH QUERY: turns what a user typed into a safe FTS5 MATCH expression.

using Berea.Core.Text;

namespace Berea.Core.Search;

/// <summary>
/// Builds full-text search expressions from user input.
/// </summary>
/// <remarks>
/// Every word is quoted, so characters such as <c>-</c>, <c>:</c> or <c>"</c> in what a user types can never be
/// read as FTS5 operators. Every word also becomes a prefix search, so "genad" finds "genade" and "genadig".
/// All words must appear (FTS5 joins quoted terms with AND).
/// </remarks>
public static class SearchQuery
{
    /// <summary>
    /// The shortest word that is searched as a prefix; shorter words must match whole, or "n" would match
    /// every word starting with n.
    /// </summary>
    private const int MinimumPrefixLength = 3;

    /// <summary>
    /// Build an FTS5 MATCH expression from what the user typed.
    /// </summary>
    /// <param name="userText">The search box text, as typed. May contain apostrophes, punctuation or nothing.</param>
    /// <returns>
    /// For example <c>"genade"* "troos"*</c> for "genade troos", or null if the text holds no word to search for.
    /// </returns>
    public static string? Build(string userText)
    {
        ArgumentNullException.ThrowIfNull(userText);

        string[] words = SearchText.Normalise(userText)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(StripPunctuation)
            .Where(word => word.Length > 0)
            .ToArray();
        if (words.Length == 0)
        {
            return null;
        }

        // Inside FTS5 quotes a double quote is written twice.
        return string.Join(' ', words.Select(word =>
        {
            string quoted = "\"" + word.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
            return word.Length >= MinimumPrefixLength ? quoted + "*" : quoted;
        }));
    }

    /// <summary>
    /// Remove punctuation from the start and end of a word, keeping letters and digits inside it.
    /// </summary>
    /// <param name="word">One word, already free of spaces and apostrophes.</param>
    /// <returns>
    /// The word without anything but letters and digits at its ends, e.g. "troos?" becomes "troos" and "…" becomes
    /// empty. Letters with diacritics (ê, ë, ô) count as letters.
    /// </returns>
    private static string StripPunctuation(string word)
    {
        int start = 0;
        int end = word.Length;
        while (start < end && !char.IsLetterOrDigit(word[start]))
        {
            start++;
        }

        while (end > start && !char.IsLetterOrDigit(word[end - 1]))
        {
            end--;
        }

        return word[start..end];
    }
}
