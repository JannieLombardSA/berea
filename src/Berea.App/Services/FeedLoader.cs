// FEED LOADER: reads the day's cards from a feed file bundled with the app.
// In the trial build there is one fixed feed; from the alpha, feeds come from content packs.

using System.Text.Json;
using Avalonia.Platform;
using Berea.App.Feed;

namespace Berea.App.Services;

/// <summary>
/// Loads feed files.
/// </summary>
public sealed class FeedLoader
{
    /// <summary>
    /// The feed shown in the trial build.
    /// </summary>
    private readonly Uri _feed = new("avares://Berea.App/Assets/Feed/feed-trial.json");

    /// <summary>
    /// Read the current feed.
    /// </summary>
    /// <returns>The feed's cards in order.</returns>
    /// <exception cref="InvalidDataException">The feed file is empty or not valid feed JSON.</exception>
    public FeedSource Load()
    {
        using Stream stream = AssetLoader.Open(_feed);
        return JsonSerializer.Deserialize(stream, FeedJsonContext.Default.FeedSource)
            ?? throw new InvalidDataException("The feed file is empty.");
    }
}
