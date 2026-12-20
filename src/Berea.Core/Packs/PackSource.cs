// PACK SOURCE: the shape of the JSON files in content/ that packs are built from.
// Translators edit these files; tools/Berea.PackBuilder turns them into .berea packs.

namespace Berea.Core.Packs;

/// <summary>
/// One work as it is kept in <c>content/</c>: its details and its passages.
/// </summary>
/// <param name="Id">Stable identifier of the work, lower case with hyphens, e.g. <c>heidelberg</c>.</param>
/// <param name="Version">The pack's own version (Semantic Versioning), e.g. <c>0.1.0</c>.</param>
/// <param name="TitleAf">Title shown in the app, in Afrikaans.</param>
/// <param name="EnglishSource">The public-domain English edition the Afrikaans is translated from.</param>
/// <param name="Licence">Licence or permission under which the pack may be distributed.</param>
/// <param name="Passages">The passages in reading order.</param>
public sealed record PackSource(
    string Id,
    string Version,
    string TitleAf,
    string EnglishSource,
    string Licence,
    IReadOnlyList<PassageSource> Passages);

/// <summary>
/// One question and answer (or one paragraph) in both languages.
/// </summary>
/// <param name="Number">The number in the work itself, e.g. question 1.</param>
/// <param name="Section">The heading it falls under, in Afrikaans, e.g. <c>Sondag 1</c>.</param>
/// <param name="QuestionAf">The question in Afrikaans; empty for plain paragraphs.</param>
/// <param name="AnswerAf">The answer or paragraph in Afrikaans.</param>
/// <param name="QuestionEn">The question in the English source.</param>
/// <param name="AnswerEn">The answer or paragraph in the English source.</param>
/// <param name="SourceRef">Where the English is found, e.g. a page in the source edition.</param>
/// <param name="NoteAf">An editorial note in Afrikaans, kept apart from the text; null when there is none.</param>
/// <param name="ScriptureRefs">
/// The passage's Scripture references in Afrikaans abbreviations, e.g. <c>Rom. 3:20</c>; null when there are none.
/// </param>
public sealed record PassageSource(
    int Number,
    string Section,
    string QuestionAf,
    string AnswerAf,
    string QuestionEn,
    string AnswerEn,
    string SourceRef,
    string? NoteAf,
    IReadOnlyList<string>? ScriptureRefs = null);
