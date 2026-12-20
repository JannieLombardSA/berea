// FEEDBACK FORM TESTS: the form opens from Instellings, will not go on with a required box empty, shows exactly
// what will be sent, and returns to Instellings when closed.

using Avalonia.Headless.XUnit;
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

        form.NextCommand.Execute(null);
        Assert.True(form.ShowMissing);
        Assert.True(form.IsFilling);

        form.AreaIndex = form.Areas.Count - 1;
        form.Text = "Wys meer wys die antwoord twee keer.";
        form.NextCommand.Execute(null);
        Assert.True(form.IsChecking);
        Assert.StartsWith("[" + form.Areas[^1] + "] Wys meer", form.Preview, StringComparison.Ordinal);
        Assert.Contains("`Area_Other`", form.Preview, StringComparison.Ordinal);
        Assert.Contains(form.Frequencies[0], form.Preview, StringComparison.Ordinal);
        Assert.Contains(form.DeviceText, form.Preview, StringComparison.Ordinal);
        Assert.True(form.OpensGitHub);
        Assert.StartsWith("https://github.com/JannieLombardSA/berea/issues/new?", form.IssueLink!.AbsoluteUri, StringComparison.Ordinal);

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
        Assert.StartsWith("Twee tale langs mekaar\n\n### ", form.Preview, StringComparison.Ordinal);
        Assert.DoesNotContain("help", form.Preview, StringComparison.OrdinalIgnoreCase);
        Assert.EndsWith("&labels=enhancement", form.IssueLink!.AbsoluteUri, StringComparison.Ordinal);
    }
}
