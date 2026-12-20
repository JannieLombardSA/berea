// FEEDBACK MESSAGE: one problem report or suggestion, exactly as it will be filed as a GitHub issue. The same message
// goes either to the feedback relay (no account needed) or, without a relay, into the address of GitHub's
// "new issue" page, so the text is put together once, in the app, and never twice.

using System.Text;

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
    /// GitHub refuses "new issue" addresses longer than about 8,000 characters; this leaves room for the rest of the
    /// address. A hand-typed message nearly always fits; if not, the text is cut and the person is told.
    /// </summary>
    private const int MaxLinkTextLength = 7000;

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

    /// <summary>
    /// Build the address of GitHub's "new issue" page with this message filled in, for when there is no relay.
    /// The person signs in to GitHub there and submits it; nothing is sent before that.
    /// </summary>
    /// <param name="newIssuePage">The project's "new issue" page, e.g. https://github.com/owner/repo/issues/new.</param>
    /// <returns>The address.</returns>
    public Uri ToIssueLink(Uri newIssuePage)
    {
        ArgumentNullException.ThrowIfNull(newIssuePage);
        string body = Body.Length <= MaxLinkTextLength ? Body : Body[..MaxLinkTextLength] + "…";
        StringBuilder address = new(newIssuePage.AbsoluteUri);
        address.Append("?title=").Append(Uri.EscapeDataString(Title));
        address.Append("&body=").Append(Uri.EscapeDataString(body));

        // GitHub applies the label only for people who may label issues; for everyone else it is ignored.
        address.Append("&labels=").Append(Kind == FeedbackKind.Problem ? "bug" : "enhancement");
        return new Uri(address.ToString());
    }
}
