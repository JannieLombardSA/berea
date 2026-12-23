// WORK SOURCE: one work in the library (the Catechism, the Dordtse Leerreëls, a chapter of Calvin), read once from
// its pack. The library shows one tile per work, and each work opens in its own reader.

using Berea.Core.Packs;

namespace Berea.App.Services;

/// <summary>
/// One work's details and passages, as the library and its readers use them.
/// </summary>
/// <param name="PackId">The pack the work comes from, e.g. <c>dordt</c>.</param>
/// <param name="Title">The title, e.g. "Die Dordtse Leerreëls (1619)".</param>
/// <param name="Description">One line for the library's home page; empty when the pack has none.</param>
/// <param name="Passages">The passages in reading order.</param>
/// <param name="CommonQuestions">The questions people often ask that the work answers, from its pack; none when
/// it has none. The search screen gathers them from every work.</param>
public sealed record WorkSource(
    string PackId,
    string Title,
    string Description,
    IReadOnlyList<Passage> Passages,
    IReadOnlyList<CommonQuestionSource>? CommonQuestions = null);
