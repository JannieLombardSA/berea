// PACK TESTS: building, opening, refusing and installing content packs, and the real Heidelberg pack.

using Berea.Core.Packs;
using Berea.Core.Search;
using Microsoft.Data.Sqlite;

namespace Berea.Core.Tests;

/// <summary>
/// Tests for content packs and the pack library.
/// </summary>
public sealed class PackTests
{
    /// <summary>
    /// A pack written by PackWriter opens with its details and passages intact.
    /// </summary>
    [Fact]
    public void WrittenPackOpensWithItsContent()
    {
        using ContentPack pack = ContentPack.Open(TestPack.Write());
        Assert.Equal("toets", pack.Id);
        Assert.Equal("1.0.0", pack.Version);
        IReadOnlyList<Passage> passages = pack.ReadPassages();
        Assert.Equal(3, passages.Count);
        Assert.Equal("Is daar ’n troos?", passages[1].QuestionAf);
        Assert.Equal("Is there a comfort?", passages[1].QuestionEn);
    }

    /// <summary>
    /// A pack built for a newer app is refused with a clear error, not read wrongly.
    /// </summary>
    [Fact]
    public void PackFromANewerAppIsRefused()
    {
        string path = TestPack.Write();
        SqliteConnectionStringBuilder builder = new() { DataSource = path, Pooling = false };
        using (SqliteConnection connection = new(builder.ToString()))
        {
            connection.Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "UPDATE pack_info SET value = '99' WHERE key = 'schema';";
            command.ExecuteNonQuery();
        }

        Assert.Throws<PackTooNewException>(() => ContentPack.Open(path));
    }

    /// <summary>
    /// A missing pack file gives a clear error.
    /// </summary>
    [Fact]
    public void MissingPackIsReported()
    {
        Assert.Throws<FileNotFoundException>(() => ContentPack.Open("/nowhere/none.berea"));
    }

    /// <summary>
    /// Installing a bundled pack twice copies it only once, and the library opens it.
    /// </summary>
    [Fact]
    public void BundledPackIsInstalledOnce()
    {
        string source = TestPack.Write();
        string folder = Path.Combine(Path.GetTempPath(), "berea-library-" + Guid.NewGuid().ToString("N"));
        int copies = 0;
        using PackLibrary library = new(folder);

        for (int i = 0; i < 2; i++)
        {
            library.InstallBundled("toets-1.0.0.berea", () =>
            {
                copies++;
                return File.OpenRead(source);
            });
        }

        library.OpenAll();
        Assert.Equal(1, copies);
        Assert.Single(library.Packs);
        Assert.Empty(Directory.GetFiles(folder, "*.part"));
    }

    /// <summary>
    /// Scripture references and the editorial note come back out of a pack exactly as they went in.
    /// </summary>
    [Fact]
    public void ReferencesAndNotesRoundTrip()
    {
        using ContentPack pack = ContentPack.Open(TestPack.Write());
        Passage second = pack.ReadPassages()[1];
        Assert.Equal(["Rom. 14:7–8", "1 Kor. 6:19"], second.ScriptureRefs);
        Assert.Equal("’n Toetsnota.", second.NoteAf);
        Assert.Empty(pack.ReadPassages()[0].ScriptureRefs);
        Assert.Null(pack.ReadPassages()[0].NoteAf);
    }

    /// <summary>
    /// The real Heidelberg pack holds the whole Catechism, all 129 questions in 52 Sondae, and "troos" finds the
    /// questions about comfort, among them questions 1 and 2.
    /// </summary>
    [Fact]
    public void HeidelbergPackHasItsQuestions()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Packs", "heidelberg-1.0.0.berea");
        using ContentPack pack = ContentPack.Open(path);
        IReadOnlyList<Passage> passages = pack.ReadPassages();
        Assert.Equal(129, passages.Count);
        Assert.Equal(Enumerable.Range(1, 129), passages.Select(passage => passage.Number));
        Assert.Equal("Sondag 52", passages[^1].Section);
        Assert.Equal(52, passages.Select(passage => passage.Section).Distinct().Count());
        Assert.Equal(["Rom. 3:20"], passages[2].ScriptureRefs);

        SearchService search = new([pack]);
        int[] found = search.Search("troos").Select(hit => hit.Passage.Number).ToArray();
        Assert.Contains(1, found);
        Assert.Contains(2, found);
    }
}
