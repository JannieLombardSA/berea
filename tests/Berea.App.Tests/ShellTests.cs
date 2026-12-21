// SHELL TESTS: the first-start tutorial, the pop-ups after the start-up update check, and the phone's back moving
// back inside Berea. No test reaches the internet: the update channel is a stand-in that answers like it.

using System.Net;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Berea.App.Resources;
using Berea.App.Services;
using Berea.App.ViewModels;
using Berea.App.Views;
using Berea.Core.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace Berea.App.Tests;

/// <summary>
/// Tests for <see cref="ShellViewModel"/>.
/// </summary>
public sealed class ShellTests
{
    /// <summary>
    /// The tour goes step by step to "Begin", is remembered as seen, and opens again from Instellings.
    /// </summary>
    [AvaloniaFact]
    public void TutorialRunsOnceAndOpensAgain()
    {
        using ServiceProvider services = Build(null);
        SettingsStore store = services.GetRequiredService<SettingsStore>();
        store.Save(store.Load() with { TutorialSeen = false });
        ShellViewModel shell = services.GetRequiredService<ShellViewModel>();

        TutorialViewModel tour = Assert.IsType<TutorialViewModel>(shell.Tutorial);
        Assert.True(tour.IsFirst);
        Assert.True(Application.Current!.TryGetResource(tour.IconKey, null, out _));
        Assert.Equal(Strings.Tour_Welcome_Title, tour.Title);
        while (tour.NextLabel != Strings.Tour_Done)
        {
            tour.NextCommand.Execute(null);
        }

        tour.NextCommand.Execute(null);
        Assert.Null(shell.Tutorial);
        Assert.True(store.Load().TutorialSeen);

        shell.Settings.ShowTutorialCommand.Execute(null);
        Assert.NotNull(shell.Tutorial);
        shell.Tutorial!.SkipCommand.Execute(null);
        Assert.Null(shell.Tutorial);
    }

    /// <summary>
    /// A failed start-up check shows the notice in Jan's exact words, with "Meld aan" opening the problem report.
    /// </summary>
    /// <returns>A task that finishes when the test is done.</returns>
    [AvaloniaFact]
    public async Task FailedCheckShowsTheOfflineNoticeAsync()
    {
        using ServiceProvider services = Build(null);
        ShellViewModel shell = Seen(services);

        await shell.StartAsync();

        Assert.Equal(Strings.Update_Offline, shell.NoticeText);
        Assert.StartsWith("Ons het probeer om te kyk vir nuwe weergawes", Strings.Update_Offline, StringComparison.Ordinal);
        shell.NoticeActCommand.Execute(null);
        Assert.False(shell.HasNotice);
        Assert.IsType<FeedbackViewModel>(shell.CurrentPage);
    }

    /// <summary>
    /// After an update, "what changed" shows first and once; a notice that comes while it is open waits its turn.
    /// </summary>
    /// <returns>A task that finishes when the test is done.</returns>
    [AvaloniaFact]
    public async Task WhatChangedShowsOnceAfterAnUpdateAsync()
    {
        using ServiceProvider services = Build(null);
        SettingsStore store = services.GetRequiredService<SettingsStore>();
        store.Save(store.Load() with { TutorialSeen = true, NotesSeen = 0 });
        ShellViewModel shell = services.GetRequiredService<ShellViewModel>();
        shell.StartRetryWaits = [];

        await shell.StartAsync();

        Assert.Equal(Strings.Notes_Title, shell.NoticeTitle);
        Assert.StartsWith("• ", shell.NoticeText, StringComparison.Ordinal);
        shell.CloseNoticeCommand.Execute(null);
        Assert.Null(shell.NoticeTitle);
        Assert.Equal(Strings.Update_Offline, shell.NoticeText);
        Assert.Null(services.GetRequiredService<ReleaseNotes>().TakeUnseen());
    }

    /// <summary>
    /// A new installation gets the tutorial, not the notes on what changed.
    /// </summary>
    [AvaloniaFact]
    public void NewInstallationGetsNoChangeNotes()
    {
        using ServiceProvider services = Build(null);
        SettingsStore store = services.GetRequiredService<SettingsStore>();
        store.Save(store.Load() with { TutorialSeen = false, NotesSeen = 0 });

        Assert.Null(services.GetRequiredService<ReleaseNotes>().TakeUnseen());
        Assert.True(store.Load().NotesSeen > 0);
    }

    /// <summary>
    /// A first try that finds no connection, e.g. just after an update was installed, is tried again; when the
    /// next try works, no offline notice appears.
    /// </summary>
    /// <returns>A task that finishes when the test is done.</returns>
    [AvaloniaFact]
    public async Task FirstFailedTryIsTriedAgainAsync()
    {
        const string SameVersion = """
            {"versionCode": 1, "version": "0.0.1", "apkUrl": "https://example.test/b.apk",
             "sha256": "0000000000000000000000000000000000000000000000000000000000000000", "sizeBytes": 1}
            """;
        using ServiceProvider services = Build(SameVersion, failuresFirst: 1);
        ShellViewModel shell = Seen(services);
        shell.StartRetryWaits = [TimeSpan.Zero];

        await shell.StartAsync();

        Assert.False(shell.HasNotice);
    }

    /// <summary>
    /// "Kyk" on the pop-up opens Instellings with the update card in the middle of the screen, also the very first
    /// time Instellings is opened.
    /// </summary>
    /// <returns>A task that finishes when the test is done.</returns>
    [AvaloniaFact]
    public async Task KykCentresTheUpdateCardAsync()
    {
        const string NewVersion = """
            {"versionCode": 999999, "version": "9.9.9", "apkUrl": "https://example.test/b.apk",
             "sha256": "0000000000000000000000000000000000000000000000000000000000000000", "sizeBytes": 1}
            """;
        using ServiceProvider services = Build(NewVersion);
        ShellViewModel shell = Seen(services);
        Window window = new() { Width = 412, Height = 892, Content = new ShellView { DataContext = shell } };
        window.Show();
        await shell.StartAsync();

        shell.NoticeActCommand.Execute(null);
        for (int i = 0; i < 10; i++)
        {
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
        }

        SettingsView view = window.GetVisualDescendants().OfType<SettingsView>().Single();
        ScrollViewer scroller = view.GetControl<ScrollViewer>("Scroller");
        Control card = view.GetControl<Control>("UpdatesCard");
        Point? top = card.TranslatePoint(default, scroller);
        Assert.NotNull(top);
        double middle = top.Value.Y + (card.Bounds.Height / 2);
        Assert.True(scroller.Offset.Y > 0);
        Assert.InRange(middle, scroller.Viewport.Height * 0.3, scroller.Viewport.Height * 0.7);
        Assert.False(shell.Settings.IsUpdateCardWanted);
    }

    /// <summary>
    /// A newer version brings the pop-up; "Kyk" opens Instellings, which asks its view to show the update card.
    /// </summary>
    /// <returns>A task that finishes when the test is done.</returns>
    [AvaloniaFact]
    public async Task NewVersionPopUpOpensTheUpdateCardAsync()
    {
        const string NewVersion = """
            {"versionCode": 999999, "version": "9.9.9", "apkUrl": "https://example.test/b.apk",
             "sha256": "0000000000000000000000000000000000000000000000000000000000000000", "sizeBytes": 1}
            """;
        using ServiceProvider services = Build(NewVersion);
        ShellViewModel shell = Seen(services);
        await shell.StartAsync();

        Assert.True(shell.HasNotice);
        Assert.Equal(Strings.Notice_Look, shell.NoticeActionLabel);
        shell.NoticeActCommand.Execute(null);
        Assert.Same(shell.Settings, shell.CurrentPage);
        Assert.True(shell.Settings.IsUpdateCardWanted);
    }

    /// <summary>
    /// Back goes back inside Berea step by step, and only on the feed's first card is it left to the phone.
    /// </summary>
    [AvaloniaFact]
    public void BackStaysInsideBerea()
    {
        using ServiceProvider services = Build(null);
        ShellViewModel shell = Seen(services);
        shell.Feed.NextCommand.Execute(null);

        shell.Library.OpenPeopleCommand.Execute(null);
        shell.ShowLibraryCommand.Execute(null);
        Assert.True(shell.GoBack());
        Assert.True(shell.Library.IsHome);
        Assert.True(shell.GoBack());
        Assert.Same(shell.Feed, shell.CurrentPage);
        Assert.True(shell.GoBack());
        Assert.Equal(0, shell.Feed.SelectedIndex);
        Assert.False(shell.GoBack());
    }

    /// <summary>
    /// Build the app with a stand-in update channel.
    /// </summary>
    /// <param name="channelAnswer">What the channel answers; null for no connection.</param>
    /// <param name="failuresFirst">How many tries find no connection before the channel answers.</param>
    /// <returns>The services.</returns>
    private static ServiceProvider Build(string? channelAnswer, int failuresFirst = 0)
    {
        return AppServices.Build(s =>
        {
            s.AddSingleton<TimeProvider>(new FixedTime(FixedTime.MapDay));
            s.AddSingleton(new HttpClient(new StandInChannel(channelAnswer, failuresFirst)));
        });
    }

    /// <summary>
    /// Get the shell with the tour already seen, so it does not stand in the way.
    /// </summary>
    /// <param name="services">The services.</param>
    /// <returns>The shell.</returns>
    private static ShellViewModel Seen(ServiceProvider services)
    {
        SettingsStore store = services.GetRequiredService<SettingsStore>();
        store.Save(store.Load() with { TutorialSeen = true, NotesSeen = int.MaxValue });
        ShellViewModel shell = services.GetRequiredService<ShellViewModel>();
        shell.StartRetryWaits = [];
        return shell;
    }

    /// <summary>
    /// A stand-in for the update channel: answers with the given JSON, or fails as if there were no connection.
    /// </summary>
    /// <param name="answer">The JSON; null for no connection.</param>
    /// <param name="failuresFirst">How many requests fail before it answers.</param>
    private sealed class StandInChannel(string? answer, int failuresFirst) : HttpMessageHandler
    {
        /// <summary>How many requests are still to fail.</summary>
        private int _failuresLeft = failuresFirst;

        /// <inheritdoc />
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return answer is null || _failuresLeft-- > 0
                ? throw new HttpRequestException("No connection (test).")
                : Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(answer, Encoding.UTF8, "application/json"),
                });
        }
    }
}
