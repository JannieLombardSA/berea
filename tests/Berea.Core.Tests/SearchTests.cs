// SEARCH TESTS: the rules from docs/STANDARD.md, section 9, checked against a real pack file.

using Berea.Core.Packs;
using Berea.Core.Search;

namespace Berea.Core.Tests;

/// <summary>
/// Tests for full-text search over packs.
/// </summary>
public sealed class SearchTests : IDisposable
{
    /// <summary>The test pack, opened for each test.</summary>
    private readonly ContentPack _pack;

    /// <summary>The search service over the test pack.</summary>
    private readonly SearchService _search;

    /// <summary>
    /// Build and open a fresh test pack.
    /// </summary>
    public SearchTests()
    {
        _pack = ContentPack.Open(TestPack.Write());
        _search = new SearchService([_pack]);
    }

    /// <summary>
    /// Close the test pack.
    /// </summary>
    public void Dispose()
    {
        _pack.Dispose();
    }

    /// <summary>
    /// "se" without the circumflex finds "sê": nobody should fail to find a word for want of a circumflex.
    /// </summary>
    [Fact]
    public void PlainLettersFindWordsWithCircumflex()
    {
        IReadOnlyList<SearchHit> hits = _search.Search("se");
        Assert.Contains(hits, hit => hit.Passage.Number == 1);
    }

    /// <summary>
    /// Typing the circumflex finds the same passage.
    /// </summary>
    [Fact]
    public void CircumflexFindsTheSamePassage()
    {
        IReadOnlyList<SearchHit> hits = _search.Search("sê");
        Assert.Contains(hits, hit => hit.Passage.Number == 1);
    }

    /// <summary>
    /// Every form of the apostrophe in "’n" searches the same way.
    /// </summary>
    /// <param name="query">The search text, with a different apostrophe each time.</param>
    [Theory]
    [InlineData("’n troos")]
    [InlineData("'n troos")]
    [InlineData("`n troos")]
    public void EveryApostropheFormFindsTheSamePassage(string query)
    {
        IReadOnlyList<SearchHit> hits = _search.Search(query);
        Assert.Single(hits);
        Assert.Equal(2, hits[0].Passage.Number);
    }

    /// <summary>
    /// The start of a word is enough: "genad" finds "genade".
    /// </summary>
    [Fact]
    public void StartOfAWordIsEnough()
    {
        IReadOnlyList<SearchHit> hits = _search.Search("genad");
        Assert.Single(hits);
        Assert.Equal(3, hits[0].Passage.Number);
    }

    /// <summary>
    /// An English word finds the passage and says it was found in the English.
    /// </summary>
    [Fact]
    public void EnglishWordsAreFoundAndMarkedAsEnglish()
    {
        IReadOnlyList<SearchHit> hits = _search.Search("grace");
        Assert.Single(hits);
        Assert.Equal(SearchLanguage.English, hits[0].Language);
    }

    /// <summary>
    /// The snippet marks the matched word and keeps the proper ’n.
    /// </summary>
    [Fact]
    public void SnippetMarksTheMatchAndKeepsTheApostrophe()
    {
        SearchHit hit = Assert.Single(_search.Search("enigste"));
        Assert.Contains($"{SearchHit.MarkStart}enigste{SearchHit.MarkEnd}", hit.Snippet, StringComparison.Ordinal);
        Assert.Contains("’n", hit.Snippet, StringComparison.Ordinal);
    }

    /// <summary>
    /// A match in the question is marked in the whole question, and the snippet then shows the answer.
    /// </summary>
    [Fact]
    public void QuestionMatchIsMarkedInTheQuestion()
    {
        SearchHit hit = Assert.Single(_search.Search("genade"));
        Assert.Equal($"Wat is {SearchHit.MarkStart}genade{SearchHit.MarkEnd}?", hit.MarkedQuestion);
        Assert.Contains("onverdiende guns", hit.Snippet, StringComparison.Ordinal);
    }

    /// <summary>
    /// Text with no words, or words that match nothing, gives no results and no error.
    /// </summary>
    /// <param name="query">The search text.</param>
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("?!")]
    [InlineData("olifant")]
    public void NothingToFindGivesNoResults(string query)
    {
        Assert.Empty(_search.Search(query));
    }

    /// <summary>
    /// Characters that mean something to SQLite's search syntax are searched as plain text, not run as commands.
    /// </summary>
    /// <param name="query">The search text.</param>
    [Theory]
    [InlineData("\"troos")]
    [InlineData("troos OR wet")]
    [InlineData("wet:sê")]
    [InlineData("-troos")]
    public void SearchSyntaxCannotBreakTheQuery(string query)
    {
        Exception? error = Record.Exception(() => _search.Search(query));
        Assert.Null(error);
    }
}
