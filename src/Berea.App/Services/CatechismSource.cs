// CATECHISM SOURCE: the Heidelberg Catechism as the feed and the reader use it, read once from its pack.

using Berea.Core.Packs;

namespace Berea.App.Services;

/// <summary>
/// The Catechism's title and passages.
/// </summary>
/// <param name="Title">The title, e.g. "Die Heidelbergse Kategismus (1563)".</param>
/// <param name="Passages">The questions and answers in reading order.</param>
public sealed record CatechismSource(string Title, IReadOnlyList<Passage> Passages)
{
    /// <summary>The pack the Catechism comes from.</summary>
    public const string PackId = "heidelberg";

    /// <summary>
    /// Read the Catechism from the installed packs.
    /// </summary>
    /// <param name="library">The installed packs.</param>
    /// <returns>The Catechism; empty if its pack is missing, so the app still opens.</returns>
    public static CatechismSource From(PackLibrary library)
    {
        ArgumentNullException.ThrowIfNull(library);
        ContentPack? pack = library.Packs.FirstOrDefault(p => p.Id == PackId);
        return pack is null ? new CatechismSource(string.Empty, []) : new CatechismSource(pack.TitleAf, pack.ReadPassages());
    }
}
