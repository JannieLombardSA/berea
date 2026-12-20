// SEARCH QUERY TESTS: how typed text becomes a safe search expression.

using Berea.Core.Search;
using Berea.Core.Text;

namespace Berea.Core.Tests;

/// <summary>
/// Tests for SearchQuery and SearchText.
/// </summary>
public sealed class SearchQueryTests
{
    /// <summary>
    /// Words of three letters or more become quoted prefix searches; shorter words must match whole.
    /// </summary>
    [Fact]
    public void LongWordsArePrefixesShortWordsAreWhole()
    {
        Assert.Equal("\"n\" \"troos\"*", SearchQuery.Build("’n troos"));
    }

    /// <summary>
    /// A double quote typed by the user is doubled inside the quotes, so it stays plain text.
    /// </summary>
    [Fact]
    public void TypedQuotesStayPlainText()
    {
        Assert.Equal("\"wet\"*", SearchQuery.Build("\"wet\""));
    }

    /// <summary>
    /// Text with no words gives no query at all.
    /// </summary>
    /// <param name="text">The search text.</param>
    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("… ?")]
    public void NoWordsGivesNoQuery(string text)
    {
        Assert.Null(SearchQuery.Build(text));
    }

    /// <summary>
    /// Every apostrophe form becomes a single space, and runs of spaces collapse.
    /// </summary>
    [Fact]
    public void ApostrophesBecomeSingleSpaces()
    {
        Assert.Equal("n mens n kind", SearchText.Normalise("’n  mens 'n kind"));
    }
}
