// COMMON QUESTION: one of the questions people often ask, on the search screen, in the chosen language. The questions
// come from the works' own packs, so every work brings its own; each is shown under its work's title.

using Berea.Core.Packs;

namespace Berea.App.ViewModels;

/// <summary>
/// A question on the search screen and the passage that answers it.
/// </summary>
/// <param name="Text">The question in the chosen language.</param>
/// <param name="PackId">The work that answers it, e.g. <c>dordt</c>.</param>
/// <param name="WorkTitle">That work's title, shown above its first question.</param>
/// <param name="IsFirstOfWork">True for a work's first question, which carries the work's title.</param>
/// <param name="Source">The question as its pack holds it: the search and the answering passage.</param>
public sealed record CommonQuestionViewModel(
    string Text, string PackId, string WorkTitle, bool IsFirstOfWork, CommonQuestionSource Source);
