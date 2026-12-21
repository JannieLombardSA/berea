// CONTENT LOADER: reads the bundled data files for the daily feed, the Persone gallery, feedback, the tutorial, the
// questions on the search screen and the notes on what changed.

using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Avalonia.Platform;
using Berea.App.Feed;

namespace Berea.App.Services;

/// <summary>
/// Reads the bundled content files.
/// </summary>
public sealed class ContentLoader
{
    /// <summary>The folder inside the app's own files that holds the data files.</summary>
    private readonly Uri _assets = new("avares://Berea.App/Assets/");

    /// <summary>
    /// Read the feed content.
    /// </summary>
    /// <returns>The map, timelines and facts.</returns>
    public FeedContent LoadFeed()
    {
        return Load("Feed/feed.json", ContentJsonContext.Default.FeedContent);
    }

    /// <summary>
    /// Read the Persone profiles.
    /// </summary>
    /// <returns>The profiles and the note that goes with them.</returns>
    public PeopleFile LoadPeople()
    {
        return Load("People/persone.json", ContentJsonContext.Default.PeopleFile);
    }

    /// <summary>
    /// Read where feedback goes.
    /// </summary>
    /// <returns>The relay's address, GitHub's "new issue" page and the areas a problem can be reported on.</returns>
    public FeedbackFile LoadFeedback()
    {
        return Load("Feedback/feedback.json", ContentJsonContext.Default.FeedbackFile);
    }

    /// <summary>
    /// Read the first-start tutorial.
    /// </summary>
    /// <returns>Its steps.</returns>
    public TutorialFile LoadTutorial()
    {
        return Load("Tutorial/tutorial.json", ContentJsonContext.Default.TutorialFile);
    }

    /// <summary>
    /// Read the questions people often ask.
    /// </summary>
    /// <returns>The questions and where the Catechism answers them.</returns>
    public QuestionsFile LoadQuestions()
    {
        return Load("Search/questions.json", ContentJsonContext.Default.QuestionsFile);
    }

    /// <summary>
    /// Read the notes on what changed in each build.
    /// </summary>
    /// <returns>The notes.</returns>
    public NotesFile LoadNotes()
    {
        return Load("Notes/notes.json", ContentJsonContext.Default.NotesFile);
    }

    /// <summary>
    /// Read one data file.
    /// </summary>
    /// <typeparam name="T">The file's shape.</typeparam>
    /// <param name="file">The file's path under Assets.</param>
    /// <param name="shape">The file's generated JSON shape.</param>
    /// <returns>The file's contents.</returns>
    /// <exception cref="InvalidDataException">The file is empty: a build fault, caught by the tests.</exception>
    private T Load<T>(string file, JsonTypeInfo<T> shape)
    {
        using Stream stream = AssetLoader.Open(new Uri(_assets, file));
        return JsonSerializer.Deserialize(stream, shape) ?? throw new InvalidDataException(file + " is empty.");
    }
}
