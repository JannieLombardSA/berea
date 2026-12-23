// PACK BUILDER: reads every content/<work>/<work>.json file and writes the matching .berea pack into the app's
// bundled assets. Run from the repository root:
//     dotnet run --project tools/Berea.PackBuilder
// Run it whenever a text in content/ changes, and commit the rebuilt pack together with the text.

using System.Text.Json;
using Berea.Core.Packs;

namespace Berea.PackBuilder;

/// <summary>
/// The pack builder's entry point.
/// </summary>
public static class Program
{
    /// <summary>
    /// Where the source texts are kept, relative to the repository root.
    /// </summary>
    private const string ContentFolder = "content";

    /// <summary>
    /// Where the built packs go, relative to the repository root: the app bundles every pack in this folder.
    /// </summary>
    private const string OutputFolder = "src/Berea.App/Assets/Packs";

    /// <summary>
    /// JSON settings for the source files, which use camelCase names (e.g. <c>titleAf</c>).
    /// </summary>
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    /// <summary>
    /// Build one pack per source file.
    /// </summary>
    /// <returns>0 when every pack was built; 1 when the content folder is missing or a source file is invalid.</returns>
    public static int Main()
    {
        if (!Directory.Exists(ContentFolder))
        {
            Console.Error.WriteLine($"No '{ContentFolder}' folder here. Run from the repository root.");
            return 1;
        }

        Directory.CreateDirectory(OutputFolder);
        foreach (string sourcePath in Directory.EnumerateFiles(ContentFolder, "*.json", SearchOption.AllDirectories))
        {
            PackSource? source = JsonSerializer.Deserialize<PackSource>(File.ReadAllText(sourcePath), JsonOptions);
            if (source is null || source.Passages.Count == 0)
            {
                Console.Error.WriteLine($"{sourcePath}: not a valid pack source.");
                return 1;
            }

            if (BadQuestion(source) is { } bad)
            {
                Console.Error.WriteLine($"{sourcePath}: common question '{bad}' is incomplete or answered by no passage.");
                return 1;
            }

            string packPath = Path.Combine(OutputFolder, $"{source.Id}-{source.Version}{PackLibrary.PackExtension}");
            PackWriter.Write(source, packPath);
            Console.WriteLine($"{sourcePath} -> {packPath} ({source.Passages.Count} passages)");
        }

        return 0;
    }

    /// <summary>
    /// Find a common question that would let the search screen down: one with a part missing, or whose section and
    /// number match no passage of the work. Checked here, once, so the app can trust what it reads.
    /// </summary>
    /// <param name="source">The pack source.</param>
    /// <returns>The first bad question's Afrikaans text; null when all are sound.</returns>
    private static string? BadQuestion(PackSource source)
    {
        foreach (CommonQuestionSource question in source.CommonQuestions ?? [])
        {
            bool complete = !string.IsNullOrWhiteSpace(question.TextAf)
                && !string.IsNullOrWhiteSpace(question.TextEn)
                && !string.IsNullOrWhiteSpace(question.Search);
            bool answered = source.Passages.Any(passage => passage.Number == question.Number
                && (question.Section.Length == 0 || passage.Section == question.Section));
            if (!complete || !answered)
            {
                return question.TextAf;
            }
        }

        return null;
    }
}
