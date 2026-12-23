// PACK WRITER: builds a .berea content pack from a PackSource.
// Used by tools/Berea.PackBuilder and by the tests; the app itself never builds packs.

using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace Berea.Core.Packs;

/// <summary>
/// Writes a content pack file: the schema, the pack details, the passages, the notes and both search indexes.
/// </summary>
public static class PackWriter
{
    /// <summary>
    /// Build a pack from its source and write it to a file, replacing any file already there.
    /// </summary>
    /// <param name="source">The work to write.</param>
    /// <param name="path">Full path of the <c>.berea</c> file to create.</param>
    /// <remarks>
    /// Everything is written in one transaction, then the file is compacted (<c>VACUUM</c>) so the pack is as small
    /// as possible. The search indexes are built here, when the pack is built, and never on the phone
    /// (docs/STANDARD.md, section 9).
    /// </remarks>
    public static void Write(PackSource source, string path)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentException.ThrowIfNullOrEmpty(path);

        SqliteStore.EnsureInitialised();
        if (File.Exists(path))
        {
            File.Delete(path);
        }

        // Pooling off: the file must be fully closed when this method returns, so it can be copied or renamed.
        SqliteConnectionStringBuilder builder = new() { DataSource = path, Pooling = false };
        using SqliteConnection connection = new(builder.ToString());
        connection.Open();

        using (SqliteTransaction transaction = connection.BeginTransaction())
        {
            Execute(connection, PackSchema.CreateSql);
            WriteInfo(connection, source);
            WritePassages(connection, source.Passages);
            transaction.Commit();
        }

        Execute(connection, "VACUUM;");
    }

    /// <summary>
    /// Write the pack's details into <c>pack_info</c>.
    /// </summary>
    /// <param name="connection">An open connection inside the build transaction.</param>
    /// <param name="source">The work whose details are written.</param>
    private static void WriteInfo(SqliteConnection connection, PackSource source)
    {
        Dictionary<string, string> info = new()
        {
            ["id"] = source.Id,
            ["version"] = source.Version,
            ["schema"] = PackSchema.CurrentVersion.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["title_af"] = source.TitleAf,
            ["english_source"] = source.EnglishSource,
            ["licence"] = source.Licence,
            ["description_af"] = source.DescriptionAf,
            ["order"] = source.Order.ToString(System.Globalization.CultureInfo.InvariantCulture),
        };

        // A work's common questions travel as one detail in JSON, so the pack's tables stay as they are: older
        // apps ignore it, and older packs simply have none.
        if (source.CommonQuestions is { Count: > 0 } questions)
        {
            info[PackSchema.CommonQuestionsKey] = JsonSerializer.Serialize(
                questions.ToList(), PackJsonContext.Default.ListCommonQuestionSource);
        }

        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "INSERT INTO pack_info (key, value) VALUES ($key, $value);";
        SqliteParameter key = command.Parameters.Add("$key", SqliteType.Text);
        SqliteParameter value = command.Parameters.Add("$value", SqliteType.Text);
        foreach (KeyValuePair<string, string> pair in info)
        {
            key.Value = pair.Key;
            value.Value = pair.Value;
            command.ExecuteNonQuery();
        }
    }

    /// <summary>
    /// Write every passage, its note, and its rows in both search indexes.
    /// </summary>
    /// <param name="connection">An open connection inside the build transaction.</param>
    /// <param name="passages">The passages in reading order.</param>
    /// <remarks>
    /// The commands are prepared once, outside the loop, and only their values change per passage
    /// (LL coding standard: be suspicious of logic inside loops). The search rows use the passage id as their
    /// <c>rowid</c>, so a search hit leads straight back to its passage. The text is indexed exactly as written:
    /// the <c>unicode61</c> tokeniser already treats every apostrophe as a separator, so "’n" is indexed as "n",
    /// and the snippets shown to users keep the proper ’n.
    /// </remarks>
    private static void WritePassages(SqliteConnection connection, IReadOnlyList<PassageSource> passages)
    {
        using SqliteCommand passage = connection.CreateCommand();
        passage.CommandText = """
            INSERT INTO passages
                (id, number, section, question_af, answer_af, question_en, answer_en, source_ref, scripture_refs,
                 label_af)
            VALUES ($id, $number, $section, $qaf, $aaf, $qen, $aen, $ref, $refs, $label);
            """;
        using SqliteCommand note = connection.CreateCommand();
        note.CommandText = "INSERT INTO notes (passage_id, text_af) VALUES ($id, $text);";
        using SqliteCommand searchAf = connection.CreateCommand();
        searchAf.CommandText = "INSERT INTO search_af (rowid, question, answer) VALUES ($id, $q, $a);";
        using SqliteCommand searchEn = connection.CreateCommand();
        searchEn.CommandText = "INSERT INTO search_en (rowid, question, answer) VALUES ($id, $q, $a);";

        for (int i = 0; i < passages.Count; i++)
        {
            PassageSource p = passages[i];
            int id = i + 1;

            SetValues(passage, ("$id", id), ("$number", p.Number), ("$section", p.Section),
                ("$qaf", p.QuestionAf), ("$aaf", p.AnswerAf), ("$qen", p.QuestionEn), ("$aen", p.AnswerEn),
                ("$ref", p.SourceRef),
                ("$refs", string.Join(PackSchema.ScriptureRefSeparator, p.ScriptureRefs ?? [])),
                ("$label", p.LabelAf ?? string.Empty));
            passage.ExecuteNonQuery();

            SetValues(searchAf, ("$id", id), ("$q", p.QuestionAf), ("$a", p.AnswerAf));
            searchAf.ExecuteNonQuery();

            SetValues(searchEn, ("$id", id), ("$q", p.QuestionEn), ("$a", p.AnswerEn));
            searchEn.ExecuteNonQuery();

            if (!string.IsNullOrWhiteSpace(p.NoteAf))
            {
                SetValues(note, ("$id", id), ("$text", p.NoteAf));
                note.ExecuteNonQuery();
            }
        }
    }

    /// <summary>
    /// Replace all parameters of a command with the given names and values.
    /// </summary>
    /// <param name="command">The command whose parameters are set.</param>
    /// <param name="values">Pairs of parameter name (with its <c>$</c>) and value.</param>
    private static void SetValues(SqliteCommand command, params (string Name, object Value)[] values)
    {
        command.Parameters.Clear();
        foreach ((string name, object value) in values)
        {
            command.Parameters.AddWithValue(name, value);
        }
    }

    /// <summary>
    /// Run SQL that returns no rows.
    /// </summary>
    /// <param name="connection">An open connection.</param>
    /// <param name="sql">One or more SQL statements.</param>
    private static void Execute(SqliteConnection connection, string sql)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }
}
