// FEEDBACK SENDER: posts one report or suggestion to Berea's feedback relay, which files it as a GitHub issue with the
// project's own key. People need no GitHub account, and the key never leaves the relay, so it cannot be copied out
// of the open-source app. Nothing is sent but the message itself: no identifier, no settings, no reading history.
//
// What the app posts (JSON):    { "app": "berea", "kind": "problem" | "suggestion", "title": "…", "body": "…",
//                                 "version": "…" }
// What the relay answers:       { "ok": true, "url": "<issue address>" }  or  { "ok": false, "error": "<code>" }
// The relay is the one Leadwood uses (relay/feedback-relay.gs); "app" tells it to file in Berea's repository.

using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Berea.Core.Feedback;

/// <summary>
/// How sending went.
/// </summary>
/// <param name="Sent">True when the issue was created.</param>
/// <param name="Detail">
/// When sent: the issue's web address. When not: a reason code, "network" (no connection or no answer), "answer"
/// (an answer that could not be read), "unavailable" (no relay set up), or the relay's own code such as "busy".
/// </param>
public sealed record FeedbackResult(bool Sent, string Detail);

/// <summary>
/// Sends feedback through the relay.
/// </summary>
/// <param name="http">The app's one HTTP client.</param>
/// <param name="relay">The relay's https address; null when this copy of Berea has no relay set up.</param>
public sealed class FeedbackSender(HttpClient http, Uri? relay)
{
    /// <summary>
    /// The longest a send may take. The relay can be slow to wake up when it has not been used for a while.
    /// </summary>
    private static readonly TimeSpan SendTimeLimit = TimeSpan.FromSeconds(30);

    /// <summary>The name this app gives the relay, so the message goes to Berea's repository.</summary>
    private const string AppName = "berea";

    /// <summary>
    /// Gets a value indicating whether there is a relay to send to. Only an https address counts, so the text never
    /// travels in the clear.
    /// </summary>
    public bool IsAvailable => relay?.Scheme == Uri.UriSchemeHttps;

    /// <summary>
    /// Send one message.
    /// </summary>
    /// <param name="message">The report or suggestion.</param>
    /// <returns>How it went. Never throws for network or format problems.</returns>
    public async Task<FeedbackResult> SendAsync(FeedbackMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);
        if (!IsAvailable)
        {
            return new FeedbackResult(false, "unavailable");
        }

        RelayRequest request = new(
            AppName,
            message.Kind == FeedbackKind.Problem ? "problem" : "suggestion", message.Title, message.Body, message.Version);
        using CancellationTokenSource limit = new(SendTimeLimit);
        RelayAnswer? answer;
        try
        {
            // A relay that answers a POST with a redirect to its reply (as an Apps Script web app does) still works:
            // HttpClient follows the redirect with a GET.
            using HttpResponseMessage response = await http
                .PostAsJsonAsync(relay, request, FeedbackJsonContext.Default.RelayRequest, limit.Token)
                .ConfigureAwait(false);
            answer = await response.Content
                .ReadFromJsonAsync(FeedbackJsonContext.Default.RelayAnswer, limit.Token).ConfigureAwait(false);
        }
        catch (HttpRequestException)
        {
            return new FeedbackResult(false, "network");
        }
        catch (OperationCanceledException)
        {
            // The time limit ran out: to the person, the same as no connection.
            return new FeedbackResult(false, "network");
        }
        catch (JsonException)
        {
            return new FeedbackResult(false, "answer");
        }

        return answer is { Ok: true }
            ? new FeedbackResult(true, answer.Url ?? string.Empty)
            : new FeedbackResult(false, answer?.Error ?? "answer");
    }
}

/// <summary>
/// What is posted to the relay.
/// </summary>
/// <param name="App">Which app sent it: "berea".</param>
/// <param name="Kind">"problem" or "suggestion".</param>
/// <param name="Title">The issue's title.</param>
/// <param name="Body">The issue's text.</param>
/// <param name="Version">The app version.</param>
internal sealed record RelayRequest(string App, string Kind, string Title, string Body, string Version);

/// <summary>
/// The relay's answer.
/// </summary>
/// <param name="Ok">True when the issue was created.</param>
/// <param name="Url">The issue's address, when created.</param>
/// <param name="Error">The reason code, when refused.</param>
internal sealed record RelayAnswer(bool Ok, string? Url, string? Error);

/// <summary>
/// The relay's JSON, generated at build time so Android trimming keeps it working.
/// </summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(RelayRequest))]
[JsonSerializable(typeof(RelayAnswer))]
internal sealed partial class FeedbackJsonContext : JsonSerializerContext
{
}
