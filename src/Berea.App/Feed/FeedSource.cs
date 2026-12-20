// CONTENT FILES: the shapes of the bundled data files the daily feed, the Persone gallery and feedback are built
// from (Assets/Feed/feed.json, Assets/People/persone.json and Assets/Feedback/feedback.json). Content lives in data
// files, never in code or the words files (docs/STANDARD.md, section 8).

using System.Text.Json.Serialization;

namespace Berea.App.Feed;

/// <summary>
/// Everything the daily feed draws on, apart from the content packs.
/// </summary>
/// <param name="Map">The journey drawn on an old map.</param>
/// <param name="Timelines">Timelines of key years; one is shown each day, in turn.</param>
/// <param name="Facts">Short, sourced facts for the "Weet jy?" cards; two are shown each day, in turn.</param>
public sealed record FeedContent(CardSource Map, IReadOnlyList<CardSource> Timelines, IReadOnlyList<FactSource> Facts);

/// <summary>
/// The content of a map or timeline card.
/// </summary>
/// <param name="Heading">The small heading above the card, e.g. <c>April 1521</c>.</param>
/// <param name="Title">For a map: its title.</param>
/// <param name="Caption">For a map: the text under it.</param>
/// <param name="Credit">For a map: the source and licence of the image.</param>
/// <param name="Image">For a map: the image file in Assets/Images.</param>
/// <param name="ImageWidth">For a map: the image's width in pixels; route and towns use these pixels.</param>
/// <param name="ImageHeight">For a map: the image's height in pixels.</param>
/// <param name="Route">For a map: the route's points, as [x, y] pairs in image pixels.</param>
/// <param name="Towns">For a map: the towns along the route.</param>
/// <param name="Entries">For a timeline: the years and what happened.</param>
public sealed record CardSource(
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
/// A town on a map.
/// </summary>
/// <param name="Name">The town's name.</param>
/// <param name="X">Its position across the image, in image pixels.</param>
/// <param name="Y">Its position down the image, in image pixels.</param>
/// <param name="Keep">Whether its name stays when the map zooms out at the end.</param>
public sealed record TownSource(string Name, double X, double Y, bool Keep);

/// <summary>
/// One line of a timeline.
/// </summary>
/// <param name="Year">The year, e.g. <c>1563</c> or <c>1618–19</c>.</param>
/// <param name="Text">What happened.</param>
public sealed record TimelineEntrySource(string Year, string Text);

/// <summary>
/// One "Weet jy?" fact.
/// </summary>
/// <param name="Text">The fact, in Afrikaans.</param>
/// <param name="Source">Where it comes from.</param>
public sealed record FactSource(string Text, string Source);

/// <summary>
/// The Persone file.
/// </summary>
/// <param name="Note">A note about the profiles as a whole, shown at the top of the gallery.</param>
/// <param name="People">The people, in the order the gallery shows them.</param>
public sealed record PeopleFile(string Note, IReadOnlyList<PersonSource> People);

/// <summary>
/// One person's profile: factual and serious (docs/STANDARD.md, section 11, rule 10).
/// </summary>
/// <param name="Id">Stable identifier, e.g. <c>calvyn</c>.</param>
/// <param name="Name">The short name the gallery shows, e.g. <c>Calvyn</c>.</param>
/// <param name="FullName">The full name, e.g. <c>Johannes Calvyn</c>.</param>
/// <param name="Dates">Birth and death years, e.g. <c>1509–1564</c>.</param>
/// <param name="Born">Date and place of birth.</param>
/// <param name="Died">Date and place of death.</param>
/// <param name="Role">One line saying who they were.</param>
/// <param name="Summary">A short, factual paragraph.</param>
/// <param name="Highlights">Key years, each "year – what happened".</param>
public sealed record PersonSource(
    string Id,
    string Name,
    string FullName,
    string Dates,
    string Born,
    string Died,
    string Role,
    string Summary,
    IReadOnlyList<string> Highlights);

/// <summary>
/// Where feedback goes (Assets/Feedback/feedback.json).
/// </summary>
/// <param name="RelayUrl">The feedback relay's https address; empty when there is none.</param>
/// <param name="NewIssuePage">The project's GitHub "new issue" page, used when there is no relay.</param>
/// <param name="Areas">The parts of Berea a problem can be reported on: names of words in the words files.</param>
public sealed record FeedbackFile(string RelayUrl, Uri NewIssuePage, IReadOnlyList<string> Areas);

/// <summary>
/// The content files' JSON shapes, generated at build time so Android trimming keeps them working.
/// </summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(FeedContent))]
[JsonSerializable(typeof(PeopleFile))]
[JsonSerializable(typeof(FeedbackFile))]
internal sealed partial class ContentJsonContext : JsonSerializerContext
{
}
