// SEARCH SERVICE: searches every installed pack, in Afrikaans and English, and merges the results.
// It only finds and shows passages; it never writes an answer of its own (docs/STANDARD.md, section 9).

using Berea.Core.Packs;

namespace Berea.Core.Search;

/// <summary>
/// Searches the installed content packs.
/// </summary>
public sealed class SearchService
{
    /// <summary>
    /// The most hits taken from each language index of each pack.
    /// </summary>
    private const int HitsPerIndex = 50;

    /// <summary>
    /// The packs to search, in the order the library shows them.
    /// </summary>
    private readonly IReadOnlyList<ContentPack> _packs;

    /// <summary>
    /// Create a search service over the given packs.
    /// </summary>
    /// <param name="packs">The installed packs; the service does not own them and never closes them.</param>
    public SearchService(IReadOnlyList<ContentPack> packs)
    {
        ArgumentNullException.ThrowIfNull(packs);
        _packs = packs;
    }

    /// <summary>
    /// Search every pack for the words the user typed.
    /// </summary>
    /// <param name="userText">The search box text, as typed.</param>
    /// <returns>
    /// The hits, best first. A passage that matches in both languages appears once, with its Afrikaans snippet.
    /// An empty list when the text holds no words or nothing matches.
    /// </returns>
    public IReadOnlyList<SearchHit> Search(string userText)
    {
        string? match = SearchQuery.Build(userText);
        if (match is null)
        {
            return [];
        }

        List<(double Rank, SearchHit Hit)> found = [];
        foreach (ContentPack pack in _packs)
        {
            Dictionary<long, (double Rank, SearchHit Hit)> byPassage = [];
            AddHits(pack, match, SearchLanguage.Afrikaans, byPassage);
            AddHits(pack, match, SearchLanguage.English, byPassage);
            found.AddRange(byPassage.Values);
        }

        // bm25 gives lower numbers to better matches.
        return found.OrderBy(entry => entry.Rank).Select(entry => entry.Hit).ToList();
    }

    /// <summary>
    /// Search one language index of one pack and add its hits, keeping the first (Afrikaans) hit per passage.
    /// </summary>
    /// <param name="pack">The pack to search.</param>
    /// <param name="match">The FTS5 MATCH expression.</param>
    /// <param name="language">Which language index to search.</param>
    /// <param name="byPassage">Hits found so far for this pack, by passage id; added to.</param>
    private static void AddHits(
        ContentPack pack, string match, SearchLanguage language, Dictionary<long, (double, SearchHit)> byPassage)
    {
        foreach ((long passageId, double rank, string question, string snippet)
            in pack.SearchIndex(match, language, HitsPerIndex))
        {
            if (byPassage.ContainsKey(passageId))
            {
                continue;
            }

            Passage? passage = pack.ReadPassage(passageId);
            if (passage is null)
            {
                // An index row without its passage would mean a damaged pack; skip it rather than show nothing.
                continue;
            }

            byPassage[passageId] = (rank, new SearchHit(pack.Id, pack.TitleAf, passage, question, snippet, language));
        }
    }
}
