// TEST PACK: a small pack built for the tests, with exactly the Afrikaans features search must handle:
// circumflexes and diaereses (sê, geloof/gelóóf), the ’n apostrophe, and an English source.

using Berea.Core.Packs;

namespace Berea.Core.Tests;

/// <summary>
/// Builds small packs in a temporary folder for the tests.
/// </summary>
internal static class TestPack
{
    /// <summary>
    /// A work with three passages chosen to test search.
    /// </summary>
    public static readonly PackSource Source = new(
        Id: "toets",
        Version: "1.0.0",
        TitleAf: "Toetswerk",
        EnglishSource: "Made up for the tests.",
        Licence: "Test only.",
        Passages:
        [
            new PassageSource(1, "Deel 1", "Wat sê die wet?", "Die wet sê ons moet God liefhê.",
                "What does the law say?", "The law says we must love God.", "p. 1", null),
            new PassageSource(2, "Deel 1", "Is daar ’n troos?", "Ja, ’n enigste troos in lewe en sterwe.",
                "Is there a comfort?", "Yes, an only comfort in life and death.", "p. 2", "’n Toetsnota.",
                ["Rom. 14:7–8", "1 Kor. 6:19"]),
            new PassageSource(3, "Deel 2", "Wat is genade?", "Genade is onverdiende guns van God.",
                "What is grace?", "Grace is undeserved favour of God.", "p. 3", null),
        ]);

    /// <summary>
    /// Write the test work to a new pack file in a new temporary folder.
    /// </summary>
    /// <returns>The full path of the pack file.</returns>
    public static string Write() => Write(Source);

    /// <summary>
    /// Write a work to a new pack file in a new temporary folder.
    /// </summary>
    /// <param name="source">The work to write.</param>
    /// <returns>The full path of the pack file.</returns>
    public static string Write(PackSource source)
    {
        string folder = Path.Combine(Path.GetTempPath(), "berea-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, source.Id + "-" + source.Version + PackLibrary.PackExtension);
        PackWriter.Write(source, path);
        return path;
    }
}
