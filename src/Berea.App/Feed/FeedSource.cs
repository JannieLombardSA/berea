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
/// <param name="Days">The dated entries for "Op hierdie dag", in calendar order.</param>
public sealed record FeedContent(
    CardSource Map, IReadOnlyList<CardSource> Timelines, IReadOnlyList<FactSource> Facts, IReadOnlyList<DaySource> Days);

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
/// <param name="Scene">The small cartoon at the top of its card (Controls/Scenes), e.g. "drukpers"; none for a plain
/// card. A scene shows only what the fact's source says.</param>
/// <param name="Id">The fact's lasting name, e.g. <c>luther-reis-worms</c>: what the shuffled feed remembers as seen,
/// and what Feed/seasons.json lists under a season. It stays the same when the fact's wording is improved.</param>
public sealed record FactSource(string Text, string Source, string? Scene = null, string? Id = null);

/// <summary>
/// One day in the faith history of the Christian Afrikaner, for the "Op hierdie dag" card. Every entry names its
/// source; a quotation, if any, is from a public-domain original and stays in its own spelling.
/// </summary>
/// <param name="Month">The month, 1 to 12.</param>
/// <param name="Day">The day of the month.</param>
/// <param name="Year">The year it happened.</param>
/// <param name="Title">A short title.</param>
/// <param name="Text">What happened, in a few sentences, in Berea's own words.</param>
/// <param name="Quote">A few words from the original, or null.</param>
/// <param name="Source">Where it comes from, with page numbers.</param>
public sealed record DaySource(int Month, int Day, int Year, string Title, string Text, string? Quote, string Source)
{
    /// <summary>
    /// Gets the date it happened. Used for showing it; 29 February does not occur in the entries.
    /// </summary>
    public DateOnly Date => new(Year, Month, Day);
}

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
/// <param name="Portrait">A period likeness in the public domain; null where none is known (the frame then shows the
/// person's initial, never an invented face).</param>
public sealed record PersonSource(
    string Id,
    string Name,
    string FullName,
    string Dates,
    string Born,
    string Died,
    string Role,
    string Summary,
    IReadOnlyList<string> Highlights,
    PortraitSource? Portrait = null);

/// <summary>
/// A person's portrait (Assets/People/Portraits), cropped to head and shoulders and toned sepia.
/// </summary>
/// <param name="File">The picture's file name, e.g. <c>calvyn.jpg</c>.</param>
/// <param name="Credit">What the picture is, who made it, when, where it is kept and its licence.</param>
public sealed record PortraitSource(string File, string Credit);

/// <summary>
/// Where feedback goes (Assets/Feedback/feedback.json).
/// </summary>
/// <param name="RelayUrl">The feedback relay's https address; empty when there is none.</param>
/// <param name="Areas">The parts of Berea a problem can be reported on: names of words in the words files.</param>
public sealed record FeedbackFile(string RelayUrl, IReadOnlyList<string> Areas);

/// <summary>
/// The first-start guide (Assets/Guide/guide.json).
/// </summary>
/// <param name="Steps">The steps, in order.</param>
public sealed record GuideFile(IReadOnlyList<GuideStepSource> Steps);

/// <summary>
/// One guide step.
/// </summary>
/// <param name="Icon">The name of the icon's geometry in the style file, e.g. "IconFeed".</param>
/// <param name="Words">The name of its words: "<c>Words</c>_Title" and "<c>Words</c>_Text" in the words file.</param>
/// <param name="Since">The number of the update note that brought what the step shows; 0 for the first guide's steps.
/// After an update only the steps newer than the notes already seen are offered.</param>
public sealed record GuideStepSource(string Icon, string Words, int Since = 0);

/// <summary>
/// What changed in each build (Assets/Notes/notes.json).
/// </summary>
/// <param name="Notes">One note per build that changed something.</param>
public sealed record NotesFile(IReadOnlyList<NoteSource> Notes);

/// <summary>
/// What changed in one build.
/// </summary>
/// <param name="Id">The note's number; each new note gets the next one.</param>
/// <param name="Af">The changes in Afrikaans, one line each.</param>
/// <param name="En">The same changes in English.</param>
public sealed record NoteSource(int Id, IReadOnlyList<string> Af, IReadOnlyList<string> En);

/// <summary>
/// Which cards belong to which season of the church year (Feed/seasons.json). The cards themselves carry no season:
/// a card is put in a season, moved or taken out here, in one place.
/// </summary>
/// <param name="Seasons">For each season's name (see SeasonCalendar), the cards that belong to it, as keys such as
/// <c>fact:luther-95-stellinge</c>, <c>person:luther</c> or <c>timeline:Sleuteljare van die Hervorming</c>.</param>
public sealed record SeasonsFile(IReadOnlyDictionary<string, IReadOnlyList<string>> Seasons);

/// <summary>
/// The content files' JSON shapes, generated at build time so Android trimming keeps them working.
/// </summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(FeedContent))]
[JsonSerializable(typeof(PeopleFile))]
[JsonSerializable(typeof(FeedbackFile))]
[JsonSerializable(typeof(GuideFile))]
[JsonSerializable(typeof(NotesFile))]
[JsonSerializable(typeof(ShelfFile))]
[JsonSerializable(typeof(CreditsFile))]
[JsonSerializable(typeof(PrivacyFile))]
[JsonSerializable(typeof(SeasonsFile))]
internal sealed partial class ContentJsonContext : JsonSerializerContext
{
}
