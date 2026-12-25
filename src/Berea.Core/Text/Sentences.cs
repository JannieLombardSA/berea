// SENTENCES: splits a paragraph into its sentences, so a reader can choose whole sentences to copy or share (a long
// press on a sentence in the app). Afrikaans and English texts of the Reformation are full of abbreviations ("vgl.",
// "bv.", "Ps.", "d.w.s.") and initials ("J. Calvyn"), which must not end a sentence; and in Afrikaans a sentence can
// start with the lower-case "’n", which must.

namespace Berea.Core.Text;

/// <summary>
/// Where one sentence stands in its paragraph.
/// </summary>
/// <param name="Start">The index of its first character.</param>
/// <param name="Length">How many characters it has, its closing stop and quotation marks included.</param>
public readonly record struct SentenceSpan(int Start, int Length)
{
    /// <summary>Gets the index just past its last character.</summary>
    public int End => Start + Length;

    /// <summary>
    /// Whether the character at the given index belongs to this sentence.
    /// </summary>
    /// <param name="index">The character's index in the paragraph.</param>
    /// <returns>True when the index lies inside the sentence.</returns>
    public bool Contains(int index) => index >= Start && index < End;
}

/// <summary>
/// Splits paragraphs into sentences.
/// </summary>
public static class Sentences
{
    /// <summary>
    /// Abbreviations that end in a full stop without ending the sentence, compared without case and without their
    /// inner full stops ("d.w.s." is listed as "dws"): Afrikaans, English and Latin ones, and the names of the books of
    /// the Bible as references write them.
    /// </summary>
    private static readonly HashSet<string> Abbreviations = new(StringComparer.OrdinalIgnoreCase)
    {
        "bv", "vgl", "dws", "ds", "dr", "mnr", "mev", "nr", "hfst", "art", "bl", "ens", "ea", "oa", "nc", "vc",
        "ad", "p", "pp", "vol", "ed", "cap", "c", "ie", "eg", "viz", "cf", "st", "ibid", "id", "sc", "lib", "ca",
        "gen", "eks", "ex", "lev", "num", "deut", "jos", "rig", "sam", "kon", "kron", "neh", "est", "ps", "spr", "pred",
        "jes", "jer", "klaagl", "eseg", "dan", "hos", "mal", "mt", "matt", "mk", "lk", "luk", "joh", "hand", "rom",
        "kor", "gal", "ef", "fil", "kol", "tess", "tim", "tit", "heb", "jak", "pet", "op", "openb",
    };

    /// <summary>Characters that may close a sentence after its stop: quotation marks and brackets.</summary>
    private const string Closers = "\"'’”»)]";

    /// <summary>
    /// Split a paragraph into its sentences, in order. A new line always ends a sentence, so the lines of a list are
    /// sentences of their own. Spaces between sentences belong to none.
    /// </summary>
    /// <param name="paragraph">The paragraph. May be empty; must not be null.</param>
    /// <returns>The sentences; none for an empty paragraph or one of spaces only.</returns>
    public static IReadOnlyList<SentenceSpan> Split(string paragraph)
    {
        ArgumentNullException.ThrowIfNull(paragraph);
        List<SentenceSpan> sentences = [];
        int start = SkipSpaces(paragraph, 0);
        int index = start;
        while (index < paragraph.Length)
        {
            char letter = paragraph[index];
            if (letter == '\n')
            {
                Add(sentences, paragraph, start, index);
                start = SkipSpaces(paragraph, index + 1);
                index = start;
                continue;
            }

            if (letter is '.' or '?' or '!' && EndsSentence(paragraph, index, out int end))
            {
                Add(sentences, paragraph, start, end);
                start = SkipSpaces(paragraph, end);
                index = start;
                continue;
            }

            index++;
        }

        Add(sentences, paragraph, start, paragraph.Length);
        return sentences;
    }

    /// <summary>
    /// Decide whether the stop at the given index ends its sentence.
    /// </summary>
    /// <param name="text">The paragraph.</param>
    /// <param name="stop">The index of a full stop, question mark or exclamation mark.</param>
    /// <param name="end">Where the sentence ends: just past the stop and any closing quotation marks.</param>
    /// <returns>True when a sentence ends here.</returns>
    private static bool EndsSentence(string text, int stop, out int end)
    {
        end = stop + 1;
        while (end < text.Length && Closers.Contains(text[end], StringComparison.Ordinal))
        {
            end++;
        }

        // The paragraph's end always closes a sentence; anything else needs a space after the stop ("3.5" and
        // "d.w.s." do not end one in the middle).
        if (end >= text.Length)
        {
            return true;
        }

        if (!char.IsWhiteSpace(text[end]))
        {
            return false;
        }

        if (text[stop] == '.' && IsAbbreviation(text, stop))
        {
            return false;
        }

        // The next sentence starts with a capital, a digit, a quotation mark or bracket, or Afrikaans's "’n".
        int next = SkipSpaces(text, end);
        if (next >= text.Length)
        {
            return true;
        }

        char first = text[next];
        return char.IsUpper(first) || char.IsDigit(first) || "\"'‘’“«([".Contains(first, StringComparison.Ordinal);
    }

    /// <summary>
    /// Whether the word before a full stop is an abbreviation or an initial, which the stop belongs to.
    /// </summary>
    /// <param name="text">The paragraph.</param>
    /// <param name="stop">The index of the full stop.</param>
    /// <returns>True for "vgl.", "Ps.", "d.w.s." or a single letter such as the "J." of "J. Calvyn".</returns>
    private static bool IsAbbreviation(string text, int stop)
    {
        int begin = stop;
        while (begin > 0 && (char.IsLetter(text[begin - 1]) || text[begin - 1] == '.'))
        {
            begin--;
        }

        string word = text[begin..stop].Replace(".", string.Empty, StringComparison.Ordinal);
        return word.Length == 1 && char.IsLetter(word[0]) || Abbreviations.Contains(word);
    }

    /// <summary>
    /// Add the sentence from start to end, without spaces at its end; nothing when it is empty.
    /// </summary>
    /// <param name="sentences">The sentences so far.</param>
    /// <param name="text">The paragraph.</param>
    /// <param name="start">The sentence's first character.</param>
    /// <param name="end">Just past its last character.</param>
    private static void Add(List<SentenceSpan> sentences, string text, int start, int end)
    {
        while (end > start && char.IsWhiteSpace(text[end - 1]))
        {
            end--;
        }

        if (end > start)
        {
            sentences.Add(new SentenceSpan(start, end - start));
        }
    }

    /// <summary>
    /// The index of the first character at or after the given one that is not a space.
    /// </summary>
    /// <param name="text">The paragraph.</param>
    /// <param name="index">Where to start looking.</param>
    /// <returns>That index; the text's length when only spaces follow.</returns>
    private static int SkipSpaces(string text, int index)
    {
        while (index < text.Length && char.IsWhiteSpace(text[index]))
        {
            index++;
        }

        return index;
    }
}
