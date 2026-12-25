// FEEDBACK FORM TESTS: the form opens from Instellings, will not go on with a required box empty, shows exactly
// what will be sent, and closes back to Instellings: with a thank-you once sent, or without when the person leaves.
// No test sends to the real relay: sending goes to a stand-in that answers like it.

using Avalonia.Headless.XUnit;
using Berea.App.Feed;
using Berea.App.Resources;
using Berea.App.Services;
using Berea.App.ViewModels;
using Berea.Core.Feedback;
using Microsoft.Extensions.DependencyInjection;

namespace Berea.App.Tests;

/// <summary>
/// Tests for <see cref="FeedbackViewModel"/> and how the shell opens it.
/// </summary>
public sealed class FeedbackFormTests
{
    /// <summary>
    /// A problem report: area and text are required, the preview holds the area, text, how often and device, and
    /// without a relay the GitHub address carries it. Back keeps what was typed; from step 1 it closes the form.
    /// </summary>
    [AvaloniaFact]
    public void ReportGoesFromSettingsThroughCheckAndBack()
    {
        using ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        ShellViewModel shell = services.GetRequiredService<ShellViewModel>();
        shell.ShowSettingsCommand.Execute(null);
        shell.Settings.OpenFeedbackCommand.Execute(FeedbackKind.Problem);
        FeedbackViewModel form = Assert.IsType<FeedbackViewModel>(shell.CurrentPage);
        Assert.True(shell.IsSettingsShown);

        // Nothing marked before Volgende; after it, each empty required field is marked at its own place.
        Assert.False(form.IsAreaMissing);
        form.NextCommand.Execute(null);
        Assert.True(form.ShowMissing);
        Assert.True(form.IsAreaMissing);
        Assert.True(form.IsTextMissing);
        Assert.True(form.IsFilling);

        // Choosing the area clears its mark at once, while the empty text stays marked.
        form.AreaIndex = 0;
        Assert.False(form.IsAreaMissing);
        Assert.True(form.IsTextMissing);

        form.AreaIndex = form.Areas.Count - 1;
        form.Text = "Wys meer wys die antwoord twee keer.";
        form.NextCommand.Execute(null);
        Assert.True(form.IsChecking);
        Assert.StartsWith("[" + form.Areas[^1] + "] Wys meer", form.Preview, StringComparison.Ordinal);
        Assert.DoesNotContain("Area_", form.Preview, StringComparison.Ordinal);
        Assert.Contains(form.Frequencies[0], form.Preview, StringComparison.Ordinal);
        Assert.Contains(form.DeviceText, form.Preview, StringComparison.Ordinal);

        form.BackCommand.Execute(null);
        Assert.True(form.IsFilling);
        Assert.Equal("Wys meer wys die antwoord twee keer.", form.Text);
        form.BackCommand.Execute(null);
        Assert.Same(shell.Settings, shell.CurrentPage);
    }

    /// <summary>
    /// A suggestion needs a name and the idea; the optional reason only appears when filled in.
    /// </summary>
    [AvaloniaFact]
    public void SuggestionLeavesOutAnEmptyReason()
    {
        using ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        ShellViewModel shell = services.GetRequiredService<ShellViewModel>();
        shell.Settings.OpenFeedbackCommand.Execute(FeedbackKind.Suggestion);
        FeedbackViewModel form = Assert.IsType<FeedbackViewModel>(shell.CurrentPage);

        form.Text = "Engels en Afrikaans langs mekaar.";
        form.NextCommand.Execute(null);
        Assert.True(form.ShowMissing);

        form.Title = "Twee tale langs mekaar";
        form.NextCommand.Execute(null);
        Assert.StartsWith("Twee tale langs mekaar\n\n" + Strings.Suggest_HeadingIdea + ":\n", form.Preview, StringComparison.Ordinal);
        Assert.DoesNotContain("help", form.Preview, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Once sent, the form closes by itself with "sent"; a failed send keeps it open and says why.
    /// </summary>
    /// <returns>A task that finishes when the test is done.</returns>
    [AvaloniaFact]
    public async Task SentFormClosesFailedFormStaysAsync()
    {
        using ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        using StandInRelay relay = new("""{"ok":true,"url":"https://example.test/1"}""");
        using HttpClient http = new(relay);
        FeedbackViewModel form = new(
            FeedbackKind.Suggestion,
            services.GetRequiredService<FeedbackFile>(),
            new FeedbackSender(http, new Uri("https://example.test/relay")),
            services.GetRequiredService<AppVersion>());
        bool? closedAsSent = null;
        form.Closed += (_, sent) => closedAsSent = sent;
        form.Title = "Twee tale";
        form.Text = "Langs mekaar.";
        form.NextCommand.Execute(null);

        relay.Answer = """{"ok":false,"error":"busy"}""";
        await form.SendCommand.ExecuteAsync(null);
        Assert.Null(closedAsSent);
        Assert.Equal(Resources.Strings.Feedback_FailedBusy, form.Status);

        relay.Answer = """{"ok":true,"url":"https://example.test/1"}""";
        await form.SendCommand.ExecuteAsync(null);
        Assert.True(closedAsSent);
    }

    /// <summary>
    /// A stand-in for the relay: answers every request with the given JSON.
    /// </summary>
    /// <param name="answer">The first answer.</param>
    private sealed class StandInRelay(string answer) : HttpMessageHandler
    {
        /// <summary>Gets or sets the JSON the next request gets back.</summary>
        public string Answer { get; set; } = answer;

        /// <inheritdoc />
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent(Answer, System.Text.Encoding.UTF8, "application/json"),
            });
        }
    }
}
