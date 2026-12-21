// SETTINGS: the user's own choices, kept on the device only. Nothing here ever leaves the device.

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
/// Everything the user can set. A new setting is added with a default, so older settings files still load.
/// </summary>
/// <param name="Language">The language of buttons and messages.</param>
/// <param name="Motion">Whether to animate.</param>
/// <param name="TextSize">How large to draw the text.</param>
/// <param name="Bookmarks">The marked passages' keys, the most recently marked first; null before any.</param>
/// <param name="TutorialSeen">Whether the first-start tutorial has been finished or skipped.</param>
/// <param name="CatechismSection">The Sondag the reader had open last, e.g. "Sondag 3"; null before any reading.</param>
public sealed record AppSettings(
    LanguageChoice Language = LanguageChoice.Afrikaans,
    MotionChoice Motion = MotionChoice.FollowSystem,
    string? CatechismSection = null,
    TextSizeChoice TextSize = TextSizeChoice.Normal,
    IReadOnlyList<string>? Bookmarks = null,
    bool TutorialSeen = false);
