// CONTENT PACK: opens one .berea file read-only and reads its passages and search indexes.

using System.Globalization;
using Microsoft.Data.Sqlite;

namespace Berea.Core.Packs;

/// <summary>
/// One opened content pack. Always read-only: a fault in the app can never damage the texts.
/// </summary>
public sealed class ContentPack : IDisposable
{
    /// <summary>
    /// The open connection to the pack file; closed by <see cref="Dispose"/>.
    /// </summary>
    private readonly SqliteConnection _connection;

    /// <summary>
    /// The columns every passage query selects, in the order <see cref="ReadPassage(SqliteDataReader)"/> reads
    /// them. A pack older than <see cref="PackSchema.FirstWithScriptureRefs"/> has no references, so an empty
    /// text stands in for them. The note comes from the notes table (at most one note per passage).
    /// </summary>
    private readonly string _passageColumns;

    /// <summary>
    /// Create the object around a connection that has already been checked.
    /// </summary>
    /// <param name="connection">An open, read-only connection to a pack whose schema this app understands.</param>
    /// <param name="info">The pack's details from <c>pack_info</c>.</param>
    /// <param name="schema">The pack's schema version, which decides which columns it has.</param>
    private ContentPack(SqliteConnection connection, IReadOnlyDictionary<string, string> info, int schema)
    {
        _connection = connection;
        string references = schema >= PackSchema.FirstWithScriptureRefs ? "p.scripture_refs" : "''";
        string label = schema >= PackSchema.FirstWithLabels ? "p.label_af" : "''";
        _passageColumns = "p.id, p.number, p.section, p.question_af, p.answer_af, p.question_en, p.answer_en, "
            + "p.source_ref, " + references + ", n.text_af, " + label + " "
            + "FROM passages p LEFT JOIN notes n ON n.passage_id = p.id";
        Id = info["id"];
        Version = info["version"];
        TitleAf = info["title_af"];
        EnglishSource = info["english_source"];
        Licence = info["licence"];

        // Packs older than Alpha 2 have neither; a missing order puts the work after those that have one.
        DescriptionAf = info.GetValueOrDefault("description_af", string.Empty);
        Order = info.TryGetValue("order", out string? order)
            ? int.Parse(order, CultureInfo.InvariantCulture)
            : int.MaxValue;
        CommonQuestions = ReadQuestions(info);
    }

    /// <summary>Gets the work's stable identifier, e.g. <c>heidelberg</c>.</summary>
    public string Id { get; }

    /// <summary>Gets the pack's own version, e.g. <c>0.1.0</c>.</summary>
    public string Version { get; }

    /// <summary>Gets the work's title in Afrikaans.</summary>
    public string TitleAf { get; }

    /// <summary>Gets the public-domain English edition the Afrikaans was translated from.</summary>
    public string EnglishSource { get; }

    /// <summary>Gets the licence or permission under which the pack is distributed.</summary>
    public string Licence { get; }

    /// <summary>Gets one line about the work for the library's home page; empty when the pack has none.</summary>
    public string DescriptionAf { get; }

    /// <summary>Gets where the work stands in the library; lower comes first.</summary>
    public int Order { get; }

    /// <summary>Gets the questions people often ask that this work answers; empty when it has none.</summary>
    public IReadOnlyList<CommonQuestionSource> CommonQuestions { get; }

    /// <summary>
    /// Open a content pack read-only and check that this version of Berea can read it.
    /// </summary>
    /// <param name="path">Full path of the <c>.berea</c> file on this device.</param>
    /// <returns>The opened pack, ready for reading and searching.</returns>
    /// <exception cref="FileNotFoundException">There is no file at <paramref name="path"/>.</exception>
    /// <exception cref="PackTooNewException">
    /// The pack's schema is newer than this app understands; the user must update Berea.
    /// </exception>
    public static ContentPack Open(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("Content pack not found.", path);
        }

        SqliteStore.EnsureInitialised();
        SqliteConnectionStringBuilder builder = new() { DataSource = path, Mode = SqliteOpenMode.ReadOnly };
        SqliteConnection connection = new(builder.ToString());
        try
        {
            connection.Open();
            Dictionary<string, string> info = ReadInfo(connection);
            int schema = int.Parse(info["schema"], CultureInfo.InvariantCulture);
            if (schema > PackSchema.CurrentVersion)
            {
                throw new PackTooNewException(
                    $"Pack '{info["id"]}' has schema {schema}; this app reads up to {PackSchema.CurrentVersion}.");
            }

            return new ContentPack(connection, info, schema);
        }
        catch
        {
            // The connection must not leak when the pack is refused; the error itself goes on to the caller.
            connection.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Read every passage in reading order.
    /// </summary>
    /// <returns>All passages of the work; an empty list if the pack has none.</returns>
    public IReadOnlyList<Passage> ReadPassages()
    {
        using SqliteCommand command = _connection.CreateCommand();
        command.CommandText = "SELECT " + _passageColumns + " ORDER BY p.id;";
        using SqliteDataReader reader = command.ExecuteReader();
        List<Passage> passages = [];
        while (reader.Read())
        {
            passages.Add(ReadPassage(reader));
        }

        return passages;
    }

    /// <summary>
    /// Read one passage by its id.
    /// </summary>
    /// <param name="id">The passage's id in this pack.</param>
    /// <returns>The passage, or null if the pack has no passage with that id.</returns>
    public Passage? ReadPassage(long id)
    {
        using SqliteCommand command = _connection.CreateCommand();
        command.CommandText = "SELECT " + _passageColumns + " WHERE p.id = $id;";
        command.Parameters.AddWithValue("$id", id);
        using SqliteDataReader reader = command.ExecuteReader();
        return reader.Read() ? ReadPassage(reader) : null;
    }

    /// <summary>
    /// Search one language index of this pack.
    /// </summary>
    /// <param name="matchExpression">A complete FTS5 MATCH expression, built by <see cref="Search.SearchQuery"/>.</param>
    /// <param name="language">Which index to search.</param>
    /// <param name="limit">The most hits to return.</param>
    /// <returns>
    /// The hits, best first: passage id, rank (lower is better), the whole question, and a short snippet of the
    /// answer. In both, every matched word is wrapped in <see cref="Search.SearchHit.MarkStart"/> and
    /// <see cref="Search.SearchHit.MarkEnd"/>. When only the question matches, the snippet is the start of the answer.
    /// An empty list when nothing matches.
    /// </returns>
    public IReadOnlyList<(long PassageId, double Rank, string Question, string Snippet)> SearchIndex(
        string matchExpression, Search.SearchLanguage language, int limit)
    {
        // The table name is chosen from a fixed pair, never from user input, so it is safe to place in the SQL.
        string table = language == Search.SearchLanguage.Afrikaans ? "search_af" : "search_en";
        using SqliteCommand command = _connection.CreateCommand();

        // highlight(table, 0, ...): the whole question (column 0) with its matches marked.
        // snippet(table, 1, ..., 16): about 16 words of the answer (column 1) around its best match.
        command.CommandText = $"""
            SELECT rowid, bm25({table}),
                   highlight({table}, 0, $start, $end),
                   snippet({table}, 1, $start, $end, '…', 16)
            FROM {table} WHERE {table} MATCH $match
            ORDER BY bm25({table}) LIMIT $limit;
            """;
        command.Parameters.AddWithValue("$start", Search.SearchHit.MarkStart.ToString());
        command.Parameters.AddWithValue("$end", Search.SearchHit.MarkEnd.ToString());
        command.Parameters.AddWithValue("$match", matchExpression);
        command.Parameters.AddWithValue("$limit", limit);

        using SqliteDataReader reader = command.ExecuteReader();
        List<(long, double, string, string)> hits = [];
        while (reader.Read())
        {
            hits.Add((reader.GetInt64(0), reader.GetDouble(1), reader.GetString(2), reader.GetString(3)));
        }

        return hits;
    }

    /// <summary>
    /// Read the work's common questions. They were checked when the pack was built (tools/Berea.PackBuilder), so
    /// here they are only read; a pack without them, or one whose questions cannot be read, simply has none, and
    /// the work still opens.
    /// </summary>
    /// <param name="info">The pack's details.</param>
    /// <returns>The questions, in the pack's order.</returns>
    private static List<CommonQuestionSource> ReadQuestions(IReadOnlyDictionary<string, string> info)
    {
        if (!info.TryGetValue(PackSchema.CommonQuestionsKey, out string? json))
        {
            return [];
        }

        try
        {
            return System.Text.Json.JsonSerializer.Deserialize(json, PackJsonContext.Default.ListCommonQuestionSource) ?? [];
        }
        catch (System.Text.Json.JsonException)
        {
            return [];
        }
    }

    /// <summary>
    /// Close the pack file.
    /// </summary>
    public void Dispose()
    {
        _connection.Dispose();
    }

    /// <summary>
    /// Read all rows of <c>pack_info</c> into a dictionary.
    /// </summary>
    /// <param name="connection">An open connection to a pack.</param>
    /// <returns>Every key and value in <c>pack_info</c>.</returns>
    private static Dictionary<string, string> ReadInfo(SqliteConnection connection)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT key, value FROM pack_info;";
        using SqliteDataReader reader = command.ExecuteReader();
        Dictionary<string, string> info = new(StringComparer.Ordinal);
        while (reader.Read())
        {
            info[reader.GetString(0)] = reader.GetString(1);
        }

        return info;
    }

    /// <summary>
    /// Turn the current row of a passage query into a <see cref="Passage"/>.
    /// </summary>
    /// <param name="reader">A reader positioned on a row selected with the passage columns.</param>
    /// <returns>The passage in that row.</returns>
    private static Passage ReadPassage(SqliteDataReader reader)
    {
        return new Passage(
            reader.GetInt64(0),
            reader.GetInt32(1),
            reader.GetString(2),
            reader.GetString(3),
            reader.GetString(4),
            reader.GetString(5),
            reader.GetString(6),
            reader.GetString(7),
            reader.IsDBNull(9) ? null : reader.GetString(9),
            SplitReferences(reader.GetString(8)),
            reader.GetString(10));
    }

    /// <summary>
    /// Split the stored references into a list.
    /// </summary>
    /// <param name="stored">The references as stored, e.g. <c>Rom. 3:20; Gal. 3:10</c>; empty when none.</param>
    /// <returns>The references, e.g. <c>["Rom. 3:20", "Gal. 3:10"]</c>; empty when there are none.</returns>
    private static string[] SplitReferences(string stored)
    {
        return stored.Split(PackSchema.ScriptureRefSeparator, StringSplitOptions.RemoveEmptyEntries);
    }
}
