// FEEDBACK TESTS: a message reaches the relay in the agreed shape, every outcome is reported without throwing, and
// the GitHub fallback address carries the message.

using System.Text;
using System.Text.Json;
using Berea.Core.Feedback;

namespace Berea.Core.Tests;

/// <summary>
/// Tests for <see cref="FeedbackSender"/> and <see cref="FeedbackMessage"/>.
/// </summary>
public sealed class FeedbackTests : IDisposable
{
    /// <summary>The test relay.</summary>
    private static readonly Uri Relay = new("https://example.test/relay");

    /// <summary>A report as the app would send it.</summary>
    private static readonly FeedbackMessage Report =
        new(FeedbackKind.Problem, "[Soek] Wys meer wys die antwoord twee keer", "### Waar\n\nSoek\n", "0.1.0-proef.9");

    /// <summary>The fake network the tests' client talks to.</summary>
    private readonly FakeHttpHandler _network = new();

    /// <summary>The client every test uses.</summary>
    private readonly HttpClient _http;

    /// <summary>
    /// Set up the client on the fake network.
    /// </summary>
    public FeedbackTests()
    {
        _http = new HttpClient(_network);
    }

    /// <summary>
    /// Close the client.
    /// </summary>
    public void Dispose()
    {
        _http.Dispose();
        _network.Dispose();
    }

    /// <summary>
    /// A sent report reaches the relay as kind, title, body and version, and the issue's address comes back.
    /// </summary>
    /// <returns>A task that finishes when the test is done.</returns>
    [Fact]
    public async Task ReportIsSentInTheRelaysShapeAsync()
    {
        _network.Serve(Relay, Encoding.UTF8.GetBytes("""{"ok":true,"url":"https://github.com/o/r/issues/7"}"""));

        FeedbackResult result = await new FeedbackSender(_http, Relay).SendAsync(Report);

        Assert.Equal(new FeedbackResult(true, "https://github.com/o/r/issues/7"), result);
        using JsonDocument posted = JsonDocument.Parse(_network.LastPosted!);
        Assert.Equal("problem", posted.RootElement.GetProperty("kind").GetString());
        Assert.Equal(Report.Title, posted.RootElement.GetProperty("title").GetString());
        Assert.Equal(Report.Body, posted.RootElement.GetProperty("body").GetString());
        Assert.Equal("0.1.0-proef.9", posted.RootElement.GetProperty("version").GetString());
    }

    /// <summary>
    /// The relay's refusal, an unreadable answer and no connection each come back as a reason, never an exception.
    /// </summary>
    /// <returns>A task that finishes when the test is done.</returns>
    [Fact]
    public async Task EveryFailureIsAReasonAsync()
    {
        FeedbackSender sender = new(_http, Relay);
        _network.Serve(Relay, Encoding.UTF8.GetBytes("""{"ok":false,"error":"busy"}"""));
        Assert.Equal(new FeedbackResult(false, "busy"), await sender.SendAsync(Report));

        _network.Serve(Relay, Encoding.UTF8.GetBytes("<html>not json</html>"));
        Assert.Equal(new FeedbackResult(false, "answer"), await sender.SendAsync(Report));

        _network.Offline = true;
        Assert.Equal(new FeedbackResult(false, "network"), await sender.SendAsync(Report));
    }

    /// <summary>
    /// Only an https relay counts; without one, sending is not available.
    /// </summary>
    [Fact]
    public void OnlyAnHttpsRelayCounts()
    {
        Assert.True(new FeedbackSender(_http, Relay).IsAvailable);
        Assert.False(new FeedbackSender(_http, new Uri("http://example.test/relay")).IsAvailable);
        Assert.False(new FeedbackSender(_http, null).IsAvailable);
    }

    /// <summary>
    /// Titles become one line, cut with "…" when too long.
    /// </summary>
    [Fact]
    public void TitlesAreOneShortLine()
    {
        Assert.Equal("[Soek] Een twee", FeedbackMessage.ShortTitle("[Soek] Een\ntwee  "));
        string longTitle = FeedbackMessage.ShortTitle(new string('a', 200));
        Assert.Equal(FeedbackMessage.TitleLength, longTitle.Length);
        Assert.EndsWith("…", longTitle, StringComparison.Ordinal);
    }

    /// <summary>
    /// Without a relay, GitHub's "new issue" page opens with the title, text and label filled in.
    /// </summary>
    [Fact]
    public void IssueLinkCarriesTheMessage()
    {
        Uri link = Report.ToIssueLink(new Uri("https://github.com/o/r/issues/new"));
        string decoded = Uri.UnescapeDataString(link.AbsoluteUri);
        Assert.StartsWith("https://github.com/o/r/issues/new?title=[Soek] Wys meer", decoded, StringComparison.Ordinal);
        Assert.Contains("&body=### Waar", decoded, StringComparison.Ordinal);
        Assert.EndsWith("&labels=bug", decoded, StringComparison.Ordinal);
    }
}
