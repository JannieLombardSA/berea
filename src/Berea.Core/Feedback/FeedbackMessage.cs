// FEEDBACK MESSAGE: one problem report or suggestion, exactly as the person checked it before sending. The relay
// files it as an issue on Berea's public project page; the person needs no account and never leaves the app.

namespace Berea.Core.Feedback;

/// <summary>
/// The two kinds of feedback. The relay gives each kind GitHub's usual label ("bug", "enhancement").
/// </summary>
public enum FeedbackKind
{
    /// <summary>Something does not work, or a text is wrong.</summary>
    Problem,

    /// <summary>An idea for Berea.</summary>
    Suggestion,
}

/// <summary>
/// One report or suggestion.
/// </summary>
/// <param name="Kind">Problem or suggestion.</param>
/// <param name="Title">The issue's title, already shortened with <see cref="ShortTitle"/>.</param>
/// <param name="Body">The issue's text, in Markdown.</param>
/// <param name="Version">The app version it was sent from, e.g. "0.1.0-proef.9".</param>
public sealed record FeedbackMessage(FeedbackKind Kind, string Title, string Body, string Version)
{
    /// <summary>The longest title GitHub shows comfortably in its list of issues, in characters.</summary>
    public const int TitleLength = 70;

    /// <summary>
    /// Make a title: one line, cut to <see cref="TitleLength"/> characters with "…" when it is longer.
    /// </summary>
    /// <param name="text">The text the title is made from.</param>
    /// <returns>The title.</returns>
    public static string ShortTitle(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        string line = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return line.Length <= TitleLength ? line : line[..(TitleLength - 1)].TrimEnd() + "…";
    }
}
