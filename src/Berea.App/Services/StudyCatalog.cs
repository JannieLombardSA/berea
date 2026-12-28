// STUDY CATALOGUE (Ondersoek): the studies made from the works already on the shelf. Nothing new is written for
// them: a study is one section of a work (a Sondag of the Heidelberg, a chapter of Dordt, a part of a Luther work),
// with only the passages that carry Scripture references, so the person reads those in their own Bible. A work
// becomes a study path when at least MinimumPassages of its passages carry references; a new pack that does so
// appears here by itself.

using Berea.Core.Packs;

namespace Berea.App.Services;

/// <summary>
/// The study paths, built once from the works.
/// </summary>
public sealed class StudyCatalog
{
    /// <summary>The fewest passages with references a work needs to become a study path.</summary>
    public const int MinimumPassages = 20;

    /// <summary>Every study, by its key, for quick look-up.</summary>
    private readonly Dictionary<string, StudyUnit> _units = [];

    /// <summary>
    /// Build the catalogue from the works, in the shelf's order.
    /// </summary>
    /// <param name="works">Every installed work.</param>
    public StudyCatalog(WorksFile works)
    {
        ArgumentNullException.ThrowIfNull(works);
        List<StudyPath> paths = [];
        foreach (WorkSource work in works.All)
        {
            List<Passage> referenced = [.. work.Passages.Where(passage => passage.ScriptureRefs.Count > 0)];
            if (referenced.Count < MinimumPassages)
            {
                continue;
            }

            // Sections in the order the work has them; each keeps only its passages with references.
            List<StudyUnit> units = [.. referenced
                .GroupBy(passage => passage.Section)
                .Select(group => new StudyUnit(KeyOf(work.PackId, group.Key), work.PackId, work.Title, group.Key, [.. group]))];
            foreach (StudyUnit unit in units)
            {
                _units[unit.Key] = unit;
            }

            paths.Add(new StudyPath(work.PackId, work.Title, units));
        }

        Paths = paths;
    }

    /// <summary>Gets the study paths, one per work.</summary>
    public IReadOnlyList<StudyPath> Paths { get; }

    /// <summary>
    /// A study's key: the pack and the section, e.g. "heidelberg|Sondag 1". The section's name stays the same when a
    /// pack is corrected, so marks and notes survive pack updates.
    /// </summary>
    /// <param name="packId">The work's pack id.</param>
    /// <param name="section">The section.</param>
    /// <returns>The key.</returns>
    public static string KeyOf(string packId, string section)
    {
        return packId + "|" + section;
    }

    /// <summary>
    /// Find a study.
    /// </summary>
    /// <param name="key">Its key.</param>
    /// <returns>The study, or null when there is none (for example a section without references).</returns>
    public StudyUnit? Find(string key)
    {
        return _units.GetValueOrDefault(key);
    }

    /// <summary>
    /// The study that follows one in its work.
    /// </summary>
    /// <param name="unit">The study.</param>
    /// <returns>The next study, or null after the last.</returns>
    public StudyUnit? Next(StudyUnit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        StudyPath? path = Paths.FirstOrDefault(candidate => candidate.PackId == unit.PackId);
        if (path is null)
        {
            return null;
        }

        int index = path.Units.ToList().FindIndex(candidate => candidate.Key == unit.Key);
        return index >= 0 && index + 1 < path.Units.Count ? path.Units[index + 1] : null;
    }
}

/// <summary>
/// A study asked for from elsewhere (a card's Bestudeer button): the work and the section.
/// </summary>
/// <param name="PackId">The work's pack id.</param>
/// <param name="Section">The section.</param>
public sealed record StudyTarget(string PackId, string Section);

/// <summary>
/// One work's studies.
/// </summary>
/// <param name="PackId">The work's pack id.</param>
/// <param name="Title">The work's title.</param>
/// <param name="Units">Its studies, in order.</param>
public sealed record StudyPath(string PackId, string Title, IReadOnlyList<StudyUnit> Units);

/// <summary>
/// One study: a section of a work, with its passages that carry Scripture references.
/// </summary>
/// <param name="Key">The study's key (StudyCatalog.KeyOf).</param>
/// <param name="PackId">The work's pack id.</param>
/// <param name="WorkTitle">The work's title.</param>
/// <param name="Section">The section, e.g. "Sondag 1".</param>
/// <param name="Passages">The passages, in order.</param>
public sealed record StudyUnit(string Key, string PackId, string WorkTitle, string Section, IReadOnlyList<Passage> Passages);
