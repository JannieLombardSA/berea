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
/// <param name="DescriptionAf">One line for the library's home page, e.g. "Vyf hoofstukke oor die genade"; empty
/// for none.</param>
/// <param name="Order">Where the work stands among the others in the library; lower comes first.</param>
/// <param name="CommonQuestions">Questions people often ask that this work answers, shown on the search screen
/// before anything is typed; none for a work that has none. They come with the pack, so a new work brings its
/// own questions and the search screen needs no change.</param>
public sealed record PackSource(
    string Id,
    string Version,
    string TitleAf,
    string EnglishSource,
    string Licence,
    IReadOnlyList<PassageSource> Passages,
    string DescriptionAf = "",
    int Order = 0,
    IReadOnlyList<CommonQuestionSource>? CommonQuestions = null);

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
/// <param name="LabelAf">
/// What the passage is called in the work, e.g. <c>Artikel 7</c> or <c>Verwerping 2</c>; null for a catechism,
/// whose passages the app calls <c>Vraag</c> with their number.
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
    IReadOnlyList<string>? ScriptureRefs = null,
    string? LabelAf = null);

/// <summary>
/// A question people often ask, answered by one passage of the work: tapping it on the search screen searches for
/// <paramref name="Search"/> and opens that passage first. Berea never answers in its own words; the answer is
/// always the work's.
/// </summary>
/// <param name="TextAf">The question in Afrikaans.</param>
/// <param name="TextEn">The question in English, for the English screens.</param>
/// <param name="Search">The words searched for; they must find the passage.</param>
/// <param name="Section">The section of the passage that answers it; empty where numbers do not repeat (the
/// Catechism).</param>
/// <param name="Number">The number of the passage that answers it, within its section.</param>
public sealed record CommonQuestionSource(string TextAf, string TextEn, string Search, string Section, int Number);
