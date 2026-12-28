// SETTINGS: the user's own choices, kept on the device only. Nothing here ever leaves the device.

using System.Text.Json.Serialization;

namespace Berea.Core.Settings;

/// <summary>
/// The language of Berea's buttons and messages. The texts themselves are always Afrikaans, with the English
/// source alongside; this only changes the words around them.
/// </summary>
public enum LanguageChoice
{
    /// <summary>Afrikaans, the app's own language and the default, whatever language the device uses.</summary>
    Afrikaans,

    /// <summary>English.</summary>
    English,
}

/// <summary>
/// Whether Berea animates (the setting "Animasies").
/// </summary>
public enum MotionChoice
{
    /// <summary>Follow the device's own animation setting (the default).</summary>
    FollowSystem,

    /// <summary>Always animate.</summary>
    On,

    /// <summary>Never animate: cards appear in their final state.</summary>
    Off,
}

/// <summary>
/// How large Berea draws its text and everything with it (the setting "Teksgrootte").
/// </summary>
public enum TextSizeChoice
{
    /// <summary>The designed size (the default).</summary>
    Normal,

    /// <summary>About a sixth larger.</summary>
    Large,

    /// <summary>About a third larger.</summary>
    Larger,
}

/// <summary>
/// Berea's colours (the setting "Tema"). Both themes keep the old-book look: parchment by day, the same book by
/// candlelight at night.
/// </summary>
public enum ThemeChoice
{
    /// <summary>Follow the device's own light or dark setting (the default).</summary>
    FollowSystem,

    /// <summary>Always light: parchment.</summary>
    Light,

    /// <summary>Always dark: the book by candlelight.</summary>
    Dark,
}

/// <summary>
/// Everything the user can set. A new setting is added with a default, so older settings files still load.
/// </summary>
/// <param name="Language">The language of buttons and messages.</param>
/// <param name="Motion">Whether to animate.</param>
/// <param name="TextSize">How large to draw the text.</param>
/// <param name="Bookmarks">The marked passages' keys, the most recently marked first; null before any.</param>
/// <param name="GuideSeen">
/// Whether the first-start step-by-step guide has been finished or skipped. Stored under its earlier name,
/// "tutorialSeen", so nobody who has seen it gets it again.
/// </param>
/// <param name="Theme">Light, dark, or the device's own setting.</param>
/// <param name="NotesSeen">The newest "what changed" note already shown; 0 before any.</param>
/// <param name="CatechismSection">The Sondag the reader had open last, e.g. "Sondag 3"; null before any reading.</param>
/// <param name="ReadingPlaces">
/// For every other work, the section its reader had open last, by the work's pack id, e.g.
/// <c>dordt</c> → <c>Hoofstuk 2</c>; null before any reading. (The Catechism keeps its own setting above.)
/// </param>
/// <param name="ReadingPassages">
/// The page a book was open at last, by pack id: the passage's place in the section read last (0 is its first
/// passage); null before any reading.
/// </param>
/// <param name="CardsSeen">
/// For each kind of feed card (facts, people, timelines, and each work's passages), the cards already shown in the
/// current round, by their keys, so the shuffled feed shows every card once before any comes round again; null before
/// the feed has been opened.
/// </param>
/// <param name="StudiesDone">The studies (Ondersoek) marked done, by key, e.g. <c>heidelberg|Sondag 1</c>.</param>
/// <param name="ReferencesRead">
/// For each study, the Scripture references the person ticked off as read in their own Bible. Only the references
/// are kept here; the person's notes are kept apart, encrypted (Berea.Core/Notes/NoteBook).
/// </param>
/// <param name="LastStudy">The study opened last, so Ondersoek can offer to carry on with it; null before any.</param>
/// <param name="LockWithPhone">
/// Whether Waterpoort asks for the phone's own lock (PIN, pattern, password or fingerprint) when it opens or comes
/// back; off unless the person switches it on.
/// </param>
public sealed record AppSettings(
    LanguageChoice Language = LanguageChoice.Afrikaans,
    MotionChoice Motion = MotionChoice.FollowSystem,
    string? CatechismSection = null,
    TextSizeChoice TextSize = TextSizeChoice.Normal,
    IReadOnlyList<string>? Bookmarks = null,
    [property: JsonPropertyName("tutorialSeen")] bool GuideSeen = false,
    ThemeChoice Theme = ThemeChoice.FollowSystem,
    int NotesSeen = 0,
    IReadOnlyDictionary<string, string>? ReadingPlaces = null,
    IReadOnlyDictionary<string, int>? ReadingPassages = null,
    IReadOnlyDictionary<string, IReadOnlyList<string>>? CardsSeen = null,
    IReadOnlyList<string>? StudiesDone = null,
    IReadOnlyDictionary<string, IReadOnlyList<string>>? ReferencesRead = null,
    string? LastStudy = null,
    bool LockWithPhone = false);
