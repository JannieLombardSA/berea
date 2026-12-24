// SHELL TESTS: the first-start guide, the pop-ups after the start-up update check, the privacy policy, and the
// phone's back moving back inside Berea. No test reaches the internet or opens a browser: the update channel and
// the browser are stand-ins.

using System.Net;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Berea.App.Feed;
using Berea.App.Resources;
using Berea.App.Services;
using Berea.App.ViewModels;
using Berea.App.Views;
using Berea.Core.Platform;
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
    public void GuideRunsOnceAndOpensAgain()
    {
        using ServiceProvider services = Build(null);
        SettingsStore store = services.GetRequiredService<SettingsStore>();
        store.Save(store.Load() with { GuideSeen = false });
        ShellViewModel shell = services.GetRequiredService<ShellViewModel>();

        GuideViewModel tour = Assert.IsType<GuideViewModel>(shell.Guide);
        Assert.True(tour.IsFirst);
        Assert.True(Application.Current!.TryGetResource(tour.IconKey, null, out _));
        Assert.Equal(Strings.Guide_Welcome_Title, tour.Title);
        while (tour.NextLabel != Strings.Guide_Done)
        {
            tour.NextCommand.Execute(null);
        }

        tour.NextCommand.Execute(null);
        Assert.Null(shell.Guide);
        Assert.True(store.Load().GuideSeen);

        shell.Settings.ShowGuideCommand.Execute(null);
        Assert.NotNull(shell.Guide);
        shell.Guide!.SkipCommand.Execute(null);
        Assert.Null(shell.Guide);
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
        store.Save(store.Load() with { GuideSeen = true, NotesSeen = 0 });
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
    /// A new installation gets the guide, not the notes on what changed.
    /// </summary>
    [AvaloniaFact]
    public void NewInstallationGetsNoChangeNotes()
    {
        using ServiceProvider services = Build(null);
        SettingsStore store = services.GetRequiredService<SettingsStore>();
        store.Save(store.Load() with { GuideSeen = false, NotesSeen = 0 });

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
    /// A newer version brings the pop-up every time Berea opens: its version and download size, why Berea no longer
    /// installs itself (Google Play's rules), and a button that downloads the new version's file in the browser.
    /// Berea itself downloads and installs nothing.
    /// </summary>
    /// <returns>A task that finishes when the test is done.</returns>
    [AvaloniaFact]
    public async Task NewVersionPopUpLeadsToTheDownloadPageAsync()
    {
        const string NewVersion = """
            {"versionCode": 999999, "version": "9.9.9", "apkUrl": "https://example.test/b.apk",
             "sha256": "0000000000000000000000000000000000000000000000000000000000000000", "sizeBytes": 28462521}
            """;
        RecordingLinks links = new();
        using ServiceProvider services = Build(NewVersion, links: links);
        ShellViewModel shell = Seen(services);
        await shell.StartAsync();

        Assert.True(shell.HasNotice);
        Assert.Equal(Strings.Update_NoticeTitle, shell.NoticeTitle);
        Assert.Contains("9.9.9", shell.NoticeText, StringComparison.Ordinal);
        Assert.Contains(SettingsViewModel.SizeText(28462521), shell.NoticeText, StringComparison.Ordinal);
        Assert.Contains("Google Play", shell.NoticeText, StringComparison.Ordinal);
        Assert.Equal(Strings.Update_GoToPage, shell.NoticeActionLabel);

        shell.NoticeActCommand.Execute(null);
        Assert.Equal([new Uri("https://example.test/b.apk")], links.Opened);
        Assert.Contains("9.9.9", shell.Settings.UpdateStatus, StringComparison.Ordinal);
        Assert.True(shell.Settings.IsUpdateAvailable);
    }

    /// <summary>
    /// When the browser cannot open the new version's file, the download button opens the download page instead, so
    /// the person always has a way to the new version.
    /// </summary>
    /// <returns>A task that finishes when the test is done.</returns>
    [AvaloniaFact]
    public async Task TheDownloadPageOpensWhenTheFileCannotAsync()
    {
        const string NewVersion = """
            {"versionCode": 999999, "version": "9.9.9", "apkUrl": "https://example.test/b.apk",
             "sha256": "0000000000000000000000000000000000000000000000000000000000000000", "sizeBytes": 28462521}
            """;
        RecordingLinks links = new(opens: false);
        using ServiceProvider services = Build(NewVersion, links: links);
        ShellViewModel shell = Seen(services);
        await shell.StartAsync();

        shell.NoticeActCommand.Execute(null);
        Assert.Equal([new Uri("https://example.test/b.apk"), UpdateSource.TrialPage], links.Opened);
    }

    /// <summary>
    /// On Android the download button hands the new version to the system's downloader rather than a browser (a
    /// browser could open it in a small window inside Berea, where the APK never finished). The browser is not
    /// opened at all, and a notice says to look in the notifications and tap the finished download to install it.
    /// </summary>
    /// <returns>A task that finishes when the test is done.</returns>
    [AvaloniaFact]
    public async Task OnAndroidTheSystemDownloaderGetsTheNewVersionAsync()
    {
        const string NewVersion = """
            {"versionCode": 999999, "version": "9.9.9", "apkUrl": "https://example.test/berea_p9.9.9_1.apk",
             "sha256": "0000000000000000000000000000000000000000000000000000000000000000", "sizeBytes": 28462521}
            """;
        RecordingLinks links = new();
        RecordingDownloads downloads = new();
        using ServiceProvider services = Build(NewVersion, links: links, downloads: downloads);
        ShellViewModel shell = Seen(services);
        await shell.StartAsync();

        shell.NoticeActCommand.Execute(null);
        Assert.Equal([(new Uri("https://example.test/berea_p9.9.9_1.apk"), "berea_p9.9.9_1.apk", "Waterpoort 9.9.9")],
            downloads.Taken);
        Assert.Empty(links.Opened);
        Assert.True(shell.HasNotice);
        Assert.Equal(Strings.Update_Downloading, shell.NoticeText);
    }

    /// <summary>
    /// Every version has its own "what changed" note, so people who update are told what is new: the newest note
    /// names this version (0.4.1 to 0.4.3 went out without one, and nothing was shown after those updates).
    /// </summary>
    [AvaloniaFact]
    public void TheNewestNoteNamesThisVersion()
    {
        using ServiceProvider services = Build(null);
        NotesFile notes = services.GetRequiredService<ContentLoader>().LoadNotes();
        string version = services.GetRequiredService<AppVersion>().Display.Split('-')[0];

        NoteSource newest = notes.Notes.MaxBy(note => note.Id)!;
        Assert.Contains(version, newest.Af[0], StringComparison.Ordinal);
        Assert.Contains(version, newest.En[0], StringComparison.Ordinal);
        Assert.Equal(newest.Af.Count, newest.En.Count);
    }

    /// <summary>
    /// The copy from Google Play never looks for versions itself: Play keeps it up to date.
    /// </summary>
    /// <returns>A task that finishes when the test is done.</returns>
    [AvaloniaFact]
    public async Task ThePlayCopyDoesNotCheckAsync()
    {
        using ServiceProvider services = Build(null, source: UpdateSource.GooglePlay);
        ShellViewModel shell = Seen(services);
        await shell.StartAsync();

        Assert.False(shell.HasNotice);
        Assert.False(shell.Settings.ChecksForUpdates);
        Assert.Contains(UpdateSource.PlayPage.ToString(), shell.Settings.InviteText, StringComparison.Ordinal);
    }

    /// <summary>
    /// "Deel Berea" in Instellings shares an invitation with the link to this copy's download page (issue #9).
    /// </summary>
    [AvaloniaFact]
    public void TheInvitationLeadsToTheDownloadPage()
    {
        using ServiceProvider services = Build(null);
        ShellViewModel shell = Seen(services);
        Assert.Contains(UpdateSource.TrialPage.ToString(), shell.Settings.InviteText, StringComparison.Ordinal);
    }

    /// <summary>
    /// The privacy policy opens from Instellings and goes back there; from the Erkennings page it opens inside the
    /// library and goes back to the Erkennings page.
    /// </summary>
    [AvaloniaFact]
    public void PrivacyPolicyOpensAndGoesBack()
    {
        using ServiceProvider services = Build(null);
        ShellViewModel shell = Seen(services);

        shell.ShowSettingsCommand.Execute(null);
        shell.Settings.OpenPrivacyCommand.Execute(null);
        PrivacyViewModel policy = Assert.IsType<PrivacyViewModel>(shell.CurrentPage);
        Assert.True(policy.HasBack);
        Assert.True(shell.IsSettingsShown);
        Assert.NotEmpty(policy.Sections);
        Assert.True(shell.GoBack());
        Assert.Same(shell.Settings, shell.CurrentPage);

        shell.ShowLibraryCommand.Execute(null);
        shell.Library.OpenCreditsCommand.Execute(null);
        shell.Library.Credits.OpenPrivacyCommand.Execute(null);
        Assert.Same(shell.Library.Privacy, shell.Library.Page);
        Assert.False(shell.Library.Privacy.HasBack);
        shell.Library.BackCommand.Execute(null);
        Assert.Same(shell.Library.Credits, shell.Library.Page);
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
    /// <param name="links">The stand-in browser; a fresh one when not given.</param>
    /// <param name="source">Where updates come from; the GitHub copy when not given.</param>
    /// <param name="downloads">The stand-in system downloader; none (as on the desktop) when not given.</param>
    /// <returns>The services.</returns>
    private static ServiceProvider Build(
        string? channelAnswer, int failuresFirst = 0, RecordingLinks? links = null, UpdateSource? source = null,
        RecordingDownloads? downloads = null)
    {
        return AppServices.Build(s =>
        {
            s.AddSingleton<TimeProvider>(new FixedTime(FixedTime.MapDay));
            s.AddSingleton(new HttpClient(new StandInChannel(channelAnswer, failuresFirst)));
            s.AddSingleton<ILinkOpener>(links ?? new RecordingLinks());
            if (source is not null)
            {
                s.AddSingleton(source);
            }

            if (downloads is not null)
            {
                s.AddSingleton<IDownloadService>(downloads);
            }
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
        store.Save(store.Load() with { GuideSeen = true, NotesSeen = int.MaxValue });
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

    /// <summary>
    /// A stand-in for the browser: remembers which pages would have been opened.
    /// </summary>
    private sealed class RecordingLinks(bool opens = true) : ILinkOpener
    {
        /// <summary>Gets the pages asked for, in order.</summary>
        public List<Uri> Opened { get; } = [];

        /// <inheritdoc />
        public Task<bool> OpenAsync(Uri address)
        {
            Opened.Add(address);
            return Task.FromResult(opens);
        }
    }

    /// <summary>
    /// A stand-in for Android's downloader: remembers which files it was given, and takes them all.
    /// </summary>
    private sealed class RecordingDownloads : IDownloadService
    {
        /// <summary>Gets the files taken, in order: address, file name and notification title.</summary>
        public List<(Uri Address, string FileName, string Title)> Taken { get; } = [];

        /// <inheritdoc />
        public Task<bool> DownloadAsync(Uri address, string fileName, string title)
        {
            Taken.Add((address, fileName, title));
            return Task.FromResult(true);
        }
    }
}
