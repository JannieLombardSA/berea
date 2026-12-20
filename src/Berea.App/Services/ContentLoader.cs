// CONTENT LOADER: reads the bundled data files for the daily feed and the Persone gallery.

using System.Text.Json;
using Avalonia.Platform;
using Berea.App.Feed;

namespace Berea.App.Services;

/// <summary>
/// Reads the bundled content files.
/// </summary>
public sealed class ContentLoader
{
    /// <summary>The feed content inside the app's own files.</summary>
    private readonly Uri _feedFile = new("avares://Berea.App/Assets/Feed/feed.json");

    /// <summary>The Persone profiles inside the app's own files.</summary>
    private readonly Uri _peopleFile = new("avares://Berea.App/Assets/People/persone.json");

    /// <summary>
    /// Read the feed content.
    /// </summary>
    /// <returns>The map, timelines and facts.</returns>
    /// <exception cref="InvalidDataException">The file is empty: a build fault, caught by the tests.</exception>
    public FeedContent LoadFeed()
    {
        using Stream stream = AssetLoader.Open(_feedFile);
        return JsonSerializer.Deserialize(stream, ContentJsonContext.Default.FeedContent)
            ?? throw new InvalidDataException("The feed file is empty.");
    }

    /// <summary>
    /// Read the Persone profiles.
    /// </summary>
    /// <returns>The profiles and the note that goes with them.</returns>
    /// <exception cref="InvalidDataException">The file is empty: a build fault, caught by the tests.</exception>
    public PeopleFile LoadPeople()
    {
        using Stream stream = AssetLoader.Open(_peopleFile);
        return JsonSerializer.Deserialize(stream, ContentJsonContext.Default.PeopleFile)
            ?? throw new InvalidDataException("The Persone file is empty.");
    }
}
