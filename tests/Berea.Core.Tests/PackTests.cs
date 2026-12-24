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
    /// Two works whose ids share a first part (luther-stellings, luther-kategismus) are both opened, and of one
    /// work's packs the newest version is opened, comparing versions as numbers: 1.10.0 is newer than 1.9.0.
    /// </summary>
    [Fact]
    public void NewestPackOfEachWorkIsOpened()
    {
        string folder = Path.Combine(Path.GetTempPath(), "berea-library-" + Guid.NewGuid().ToString("N"));
        using PackLibrary library = new(folder);
        foreach ((string id, string version) in new[]
        {
            ("luther-stellings", "1.9.0"), ("luther-stellings", "1.10.0"), ("luther-stellings", "1.0.0"),
            ("luther-kategismus", "1.0.0"),
        })
        {
            string source = TestPack.Write(TestPack.Source with { Id = id, Version = version });
            library.InstallBundled($"{id}-{version}.berea", () => File.OpenRead(source));
        }

        library.OpenAll();
        Assert.Equal(2, library.Packs.Count);
        Assert.Equal("1.10.0", library.Packs.Single(pack => pack.Id == "luther-stellings").Version);
        Assert.Contains(library.Packs, pack => pack.Id == "luther-kategismus");
    }

    /// <summary>
    /// A work's common questions come back out of its pack as they went in; a pack built without any has none.
    /// </summary>
    [Fact]
    public void CommonQuestionsRoundTrip()
    {
        CommonQuestionSource question = new("Waar vind ek troos?", "Where do I find comfort?", "troos", "", 1);
        using (ContentPack pack = ContentPack.Open(TestPack.Write(TestPack.Source with { CommonQuestions = [question] })))
        {
            Assert.Equal([question], pack.CommonQuestions);
        }

        using ContentPack plain = ContentPack.Open(TestPack.Write());
        Assert.Empty(plain.CommonQuestions);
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
        string path = Path.Combine(AppContext.BaseDirectory, "Packs", "heidelberg-1.1.2.berea");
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

    /// <summary>
    /// A passage's own label (such as "Artikel 3") and the work's description and place in the library come back
    /// out of a pack exactly as they went in; a passage written without a label reads back as an empty one.
    /// </summary>
    [Fact]
    public void LabelsDescriptionAndOrderRoundTrip()
    {
        PackSource source = TestPack.Source with
        {
            DescriptionAf = "’n Toetsbeskrywing.",
            Order = 2,
            Passages = [TestPack.Source.Passages[0] with { LabelAf = "Artikel 1" }, TestPack.Source.Passages[1]],
        };
        using ContentPack pack = ContentPack.Open(TestPack.Write(source));
        Assert.Equal("’n Toetsbeskrywing.", pack.DescriptionAf);
        Assert.Equal(2, pack.Order);
        Assert.Equal("Artikel 1", pack.ReadPassages()[0].LabelAf);
        Assert.Equal(string.Empty, pack.ReadPassages()[1].LabelAf);
    }

    /// <summary>
    /// The Heidelberg pack in the app is still the older schema 2 file (packs are copied to a phone once, by file
    /// name); it must open in this app with empty labels and no place in the library order.
    /// </summary>
    [Fact]
    public void OlderSchemaPackStillOpens()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "heidelberg-schema1.berea");
        using ContentPack pack = ContentPack.Open(path);
        Assert.All(pack.ReadPassages(), passage => Assert.Equal(string.Empty, passage.LabelAf));
        Assert.Equal(int.MaxValue, pack.Order);
        Assert.Empty(pack.CommonQuestions);
    }

    /// <summary>
    /// The Dordt pack holds all five Heads, every article and every rejection (93 passages), each with its own
    /// label and a source reference that no other passage in the pack shares (bookmarks are keyed by it).
    /// </summary>
    [Fact]
    public void DordtPackHasEveryArticleAndRejection()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Packs", "dordt-1.1.0.berea");
        using ContentPack pack = ContentPack.Open(path);
        IReadOnlyList<Passage> passages = pack.ReadPassages();
        Assert.Equal(93, passages.Count);
        Assert.Equal(59, passages.Count(passage => passage.LabelAf.StartsWith("Artikel ", StringComparison.Ordinal)));
        Assert.Equal(34, passages.Count(passage => passage.LabelAf.StartsWith("Verwerping ", StringComparison.Ordinal)));
        Assert.Equal(passages.Count, passages.Select(passage => passage.SourceRef).Distinct().Count());
    }
}
