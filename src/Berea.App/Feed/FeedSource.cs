// FEED SOURCE: the shape of a feed file (Assets/Feed/*.json), which lists the day's cards and their content.
// Card content lives in data files, never in code or the words files (docs/STANDARD.md, section 8).

using System.Text.Json.Serialization;

namespace Berea.App.Feed;

/// <summary>
/// One feed file: the cards in the order they are shown.
/// </summary>
/// <param name="Cards">The cards; the last should be an <c>end</c> card.</param>
public sealed record FeedSource(IReadOnlyList<CardSource> Cards);

/// <summary>
/// One card in a feed file. Which fields are used depends on <see cref="Kind"/>.
/// </summary>
/// <param name="Kind">
/// <c>catechism</c> (a question and answer from a pack), <c>map</c> (a journey drawn on an old map),
/// <c>timeline</c> (key years) or <c>end</c> (the end of the day's feed).
/// </param>
/// <param name="PackId">For <c>catechism</c>: the pack the question comes from.</param>
/// <param name="Number">For <c>catechism</c>: the question number.</param>
/// <param name="Heading">For <c>map</c> and <c>timeline</c>: the small heading, e.g. a date.</param>
/// <param name="Title">For <c>map</c>: the card's title.</param>
/// <param name="Caption">For <c>map</c>: the sentence under the map.</param>
/// <param name="Credit">For <c>map</c>: the map's source and licence.</param>
/// <param name="Image">For <c>map</c>: the file name in Assets/Images.</param>
/// <param name="ImageWidth">For <c>map</c>: the image's width in pixels; route and towns use these pixels.</param>
/// <param name="ImageHeight">For <c>map</c>: the image's height in pixels.</param>
/// <param name="Route">For <c>map</c>: the route as [x, y] points in image pixels, in travel order.</param>
/// <param name="Towns">For <c>map</c>: the places on the route, in travel order.</param>
/// <param name="Entries">For <c>timeline</c>: the years, oldest first.</param>
public sealed record CardSource(
    string Kind,
    string? PackId,
    int? Number,
    string? Heading,
    string? Title,
    string? Caption,
    string? Credit,
    string? Image,
    int? ImageWidth,
    int? ImageHeight,
    IReadOnlyList<double[]>? Route,
    IReadOnlyList<TownSource>? Towns,
    IReadOnlyList<TimelineEntrySource>? Entries);

/// <summary>
/// A place on a map card's route.
/// </summary>
/// <param name="Name">The place name as shown on the card.</param>
/// <param name="X">Horizontal position in image pixels.</param>
/// <param name="Y">Vertical position in image pixels.</param>
/// <param name="Keep">True if the label stays visible when the map zooms out at the end (start and end points).</param>
public sealed record TownSource(string Name, double X, double Y, bool Keep);

/// <summary>
/// One year on a timeline card.
/// </summary>
/// <param name="Year">The year or years as shown, e.g. <c>1618–19</c>.</param>
/// <param name="Text">What happened, in a few words.</param>
public sealed record TimelineEntrySource(string Year, string Text);

/// <summary>
/// Compile-time JSON reading for feed files, so trimming on Android cannot remove what the reader needs.
/// </summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(FeedSource))]
internal sealed partial class FeedJsonContext : JsonSerializerContext
{
}
