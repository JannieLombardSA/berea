// SENTENCE TESTS: how a paragraph is split into the sentences a reader can choose with a long press.

using Berea.Core.Text;

namespace Berea.Core.Tests;

/// <summary>
/// Tests for Sentences.Split.
/// </summary>
public sealed class SentenceTests
{
    /// <summary>
    /// Full stops, question marks and exclamation marks end sentences; the spaces between them belong to none.
    /// </summary>
    [Fact]
    public void StopsEndSentences()
    {
        Assert.Equal(["Een.", "Twee?", "Drie!"], Texts("Een. Twee?  Drie!"));
    }

    /// <summary>
    /// Calvin's own opening (Institusie 1.1.1, Johann Snyman's draft): two sentences, the colon inside the first.
    /// </summary>
    [Fact]
    public void CalvinsOpeningIsTwoSentences()
    {
        const string Text = "Ons wysheid bestaan byna geheel en al uit twee dele: die kennis van God en die kennis van "
            + "onsself. Maar aangesien hierdie twee deur baie bande met mekaar verbind is, is dit nie maklik om te bepaal "
            + "watter een die ander voorafgaan nie.";
        IReadOnlyList<string> sentences = Texts(Text);
        Assert.Equal(2, sentences.Count);
        Assert.StartsWith("Maar aangesien", sentences[1], StringComparison.Ordinal);
    }

    /// <summary>
    /// Abbreviations, Bible references and initials keep their full stop inside the sentence.
    /// </summary>
    [Fact]
    public void AbbreviationsDoNotEndSentences()
    {
        Assert.Equal(
            ["Dit staan in Ps. 145 en vgl. Hand. 17:27, d.w.s. Paulus se woorde by J. Calvyn.", "Nog een."],
            Texts("Dit staan in Ps. 145 en vgl. Hand. 17:27, d.w.s. Paulus se woorde by J. Calvyn. Nog een."));
    }

    /// <summary>
    /// An Afrikaans sentence may start with the lower-case "’n"; a lower-case word after a stop otherwise does not
    /// start a new sentence.
    /// </summary>
    [Fact]
    public void AfrikaansIndefiniteArticleStartsASentence()
    {
        Assert.Equal(["Dit is so.", "’n Mens weet dit."], Texts("Dit is so. ’n Mens weet dit."));
        Assert.Single(Texts("Sien bl. drie hieronder."));
    }

    /// <summary>
    /// Closing quotation marks and brackets belong to the sentence they close.
    /// </summary>
    [Fact]
    public void ClosingQuotesStayWithTheirSentence()
    {
        Assert.Equal(["Hy sê: “Dit is genoeg.”", "(Só lees ons.)", "Einde."],
            Texts("Hy sê: “Dit is genoeg.” (Só lees ons.) Einde."));
    }

    /// <summary>
    /// A new line ends a sentence, so each line of a list stands alone; a paragraph without a stop is one sentence.
    /// </summary>
    [Fact]
    public void NewLinesEndSentencesAndEmptyTextHasNone()
    {
        Assert.Equal(["Eerstens die wet", "Tweedens die evangelie"], Texts("Eerstens die wet\nTweedens die evangelie"));
        Assert.Empty(Sentences.Split("   "));
        Assert.Equal(["Sonder punt"], Texts("Sonder punt"));
    }

    /// <summary>
    /// The text of each sentence of a paragraph.
    /// </summary>
    /// <param name="paragraph">The paragraph.</param>
    /// <returns>The sentences' text, in order.</returns>
    private static IReadOnlyList<string> Texts(string paragraph) =>
        [.. Sentences.Split(paragraph).Select(span => paragraph.Substring(span.Start, span.Length))];
}
