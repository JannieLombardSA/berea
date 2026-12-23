// WORKS FILE: every installed work, read once from the packs, in the order the library shows them.

using Berea.App.Resources;
using Berea.Core.Packs;

namespace Berea.App.Services;

/// <summary>
/// Every installed work, in the order the library shows them.
/// </summary>
/// <param name="All">The works: the Catechism first, then the others by their pack's order.</param>
public sealed record WorksFile(IReadOnlyList<WorkSource> All)
{
    /// <summary>
    /// Read every work from the installed packs.
    /// </summary>
    /// <param name="library">The installed packs.</param>
    /// <returns>The works; the Catechism always first, because the feed and the guide lead to it.</returns>
    /// <remarks>
    /// The Catechism's pack was built before packs carried an order, so it is put first by its id rather than by
    /// a number it does not have. A work whose pack has no passages is left out: there would be nothing to read.
    /// </remarks>
    public static WorksFile From(PackLibrary library)
    {
        ArgumentNullException.ThrowIfNull(library);
        List<WorkSource> works = [.. library.Packs
            .OrderBy(pack => pack.Id == CatechismSource.PackId ? 0 : 1)
            .ThenBy(pack => pack.Order)
            .Select(pack => new WorkSource(
                pack.Id, pack.TitleAf, DescriptionOf(pack), pack.ReadPassages(), pack.CommonQuestions))
            .Where(work => work.Passages.Count > 0)];
        return new WorksFile(works);
    }

    /// <summary>
    /// The line about a work on its tile: the pack's own, or the words file's for the Catechism, whose pack was
    /// built before packs carried one.
    /// </summary>
    /// <param name="pack">The work's pack.</param>
    /// <returns>The line; empty when there is none.</returns>
    private static string DescriptionOf(ContentPack pack)
    {
        return pack.DescriptionAf.Length == 0 && pack.Id == CatechismSource.PackId
            ? Strings.Library_CatechismHint
            : pack.DescriptionAf;
    }

    /// <summary>
    /// Find a work by its pack id.
    /// </summary>
    /// <param name="packId">The pack id, e.g. <c>heidelberg</c>.</param>
    /// <returns>The work, or null if it is not installed.</returns>
    public WorkSource? Find(string packId)
    {
        return All.FirstOrDefault(work => work.PackId == packId);
    }
}
