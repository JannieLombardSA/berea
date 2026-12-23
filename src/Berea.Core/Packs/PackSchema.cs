// PACK SCHEMA: the tables inside a content pack (.berea file), version 3.
// Version 2 added the Scripture references of each passage (passages.scripture_refs).
// Version 3 added each passage's own label (passages.label_af, e.g. "Artikel 7"), so works other than a
// catechism can say what their passages are called.
// A pack is a read-only SQLite file built by tools/Berea.PackBuilder; the app never writes to it.

namespace Berea.Core.Packs;

/// <summary>
/// The structure of a content pack, and the schema version this build of Berea understands.
/// </summary>
/// <remarks>
/// Raising <see cref="CurrentVersion"/> is a breaking change: older apps refuse newer packs
/// (<see cref="PackTooNewException"/>). Add columns or tables only together with a version change and a note
/// in CHANGELOG.md.
/// </remarks>
public static class PackSchema
{
    /// <summary>
    /// The highest pack schema version this build of the app can read.
    /// </summary>
    public const int CurrentVersion = 3;

    /// <summary>
    /// The <c>pack_info</c> key that holds the work's common questions as JSON (<see cref="CommonQuestionSource"/>);
    /// absent when the work has none. A detail, not a table, so it needed no new schema version.
    /// </summary>
    public const string CommonQuestionsKey = "common_questions";



    /// <summary>
    /// The first schema version with <c>passages.scripture_refs</c>. Older packs are still read, without references.
    /// </summary>
    public const int FirstWithScriptureRefs = 2;

    /// <summary>The first schema version whose passages have their own label (<c>passages.label_af</c>).</summary>
    public const int FirstWithLabels = 3;

    /// <summary>
    /// What separates the Scripture references inside <c>passages.scripture_refs</c>, e.g. <c>Rom. 3:20; Gal. 3:10</c>.
    /// </summary>
    public const string ScriptureRefSeparator = "; ";

    /// <summary>
    /// The SQL that creates an empty pack of <see cref="CurrentVersion"/>.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item><c>pack_info</c>: one row per key (id, title, version, schema, licence, attribution).</item>
    /// <item><c>passages</c>: the text, Afrikaans and English side by side, in reading order, with the passage's
    /// Scripture references (references only, never Bible text: docs/STANDARD.md, section 11).</item>
    /// <item><c>notes</c>: editorial notes, kept apart from the text (docs/STANDARD.md, section 11).</item>
    /// <item><c>search_af</c> and <c>search_en</c>: one full-text index per language, so each can be tuned on
    /// its own. <c>remove_diacritics 2</c> folds ê, ë, ô, î and û; <c>prefix='2 3'</c> makes "genade*" fast.</item>
    /// </list>
    /// </remarks>
    public const string CreateSql = """
        CREATE TABLE pack_info (
            key   TEXT PRIMARY KEY,
            value TEXT NOT NULL
        );

        CREATE TABLE passages (
            id          INTEGER PRIMARY KEY,
            number      INTEGER NOT NULL,
            section     TEXT    NOT NULL,
            question_af TEXT    NOT NULL,
            answer_af   TEXT    NOT NULL,
            question_en TEXT    NOT NULL,
            answer_en   TEXT    NOT NULL,
            source_ref  TEXT    NOT NULL,
            scripture_refs TEXT NOT NULL DEFAULT '',
            label_af    TEXT    NOT NULL DEFAULT ''
        );

        CREATE TABLE notes (
            id         INTEGER PRIMARY KEY,
            passage_id INTEGER NOT NULL REFERENCES passages(id),
            text_af    TEXT    NOT NULL
        );

        CREATE VIRTUAL TABLE search_af USING fts5(
            question, answer,
            tokenize = 'unicode61 remove_diacritics 2',
            prefix = '2 3'
        );

        CREATE VIRTUAL TABLE search_en USING fts5(
            question, answer,
            tokenize = 'unicode61 remove_diacritics 2',
            prefix = '2 3'
        );
        """;
}

/// <summary>
/// The JSON shapes stored inside a pack's details, generated at build time so Android's trimming keeps them working
/// (as for the settings and the feedback).
/// </summary>
[System.Text.Json.Serialization.JsonSourceGenerationOptions(
    PropertyNamingPolicy = System.Text.Json.Serialization.JsonKnownNamingPolicy.CamelCase)]
[System.Text.Json.Serialization.JsonSerializable(typeof(List<CommonQuestionSource>))]
internal sealed partial class PackJsonContext : System.Text.Json.Serialization.JsonSerializerContext;
