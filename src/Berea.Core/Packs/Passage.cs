// PASSAGE: one question and answer (or paragraph) as read from a pack.

namespace Berea.Core.Packs;

/// <summary>
/// One passage of a work, in Afrikaans with its English source.
/// </summary>
/// <param name="Id">The passage's row in its pack; also its row in the search indexes.</param>
/// <param name="Number">The number in the work itself, e.g. question 1.</param>
/// <param name="Section">The heading it falls under, e.g. <c>Sondag 1</c>.</param>
/// <param name="QuestionAf">The question in Afrikaans; empty for plain paragraphs.</param>
/// <param name="AnswerAf">The answer or paragraph in Afrikaans.</param>
/// <param name="QuestionEn">The question in the English source.</param>
/// <param name="AnswerEn">The answer or paragraph in the English source.</param>
/// <param name="SourceRef">Where the English is found in its source edition.</param>
/// <param name="NoteAf">The editorial note in Afrikaans, kept apart from the text; null when there is none.</param>
/// <param name="ScriptureRefs">The Scripture references, e.g. <c>Rom. 3:20</c>; empty when there are none.</param>
/// <param name="LabelAf">What the passage is called, e.g. <c>Artikel 7</c>; empty for a catechism's questions.</param>
public sealed record Passage(
    long Id,
    int Number,
    string Section,
    string QuestionAf,
    string AnswerAf,
    string QuestionEn,
    string AnswerEn,
    string SourceRef,
    string? NoteAf,
    IReadOnlyList<string> ScriptureRefs,
    string LabelAf = "");
