// COMPOSITION ROOT: the one place where Berea's parts are created and connected (docs/STANDARD.md, section 7).
// Every other class receives what it needs through its constructor and never creates services itself.

using Berea.App.Feed;
using Berea.App.ViewModels;
using Berea.Core.Feedback;
using Berea.Core.Packs;
using Berea.Core.Platform;
using Berea.Core.Search;
using Berea.Core.Settings;
using Berea.Core.Updates;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Berea.App.Services;

/// <summary>
/// Builds the app's services.
/// </summary>
public static class AppServices
{
    /// <summary>
    /// Create every service and view model the app needs.
    /// </summary>
    /// <param name="platformServices">
    /// The head's own registrations (Desktop or Android); null in tests, where safe defaults are used.
    /// </param>
    /// <returns>The service provider; the caller disposes of it when the app closes, which closes the packs.</returns>
    public static ServiceProvider Build(Action<IServiceCollection>? platformServices)
    {
        ServiceCollection services = new();
        platformServices?.Invoke(services);

        // Defaults for anything the head did not provide. TryAdd keeps the head's own choice when there is one.
        services.TryAddSingleton<IReducedMotionSource, NoReducedMotionSource>();
        services.TryAddSingleton<IUpdateInstaller, NoUpdateInstaller>();
        services.TryAddSingleton<IShareService, NoShareService>();
        services.TryAddSingleton<IScreenCutout, NoScreenCutout>();
        services.TryAddSingleton(TimeProvider.System);

        // The user's settings come first: the language must be chosen before any screen or word is created.
        SettingsStore settings = new(SettingsStore.DefaultFolder());
        LanguageSetup.Apply(settings.Load().Language);
        services.AddSingleton(settings);
        services.AddSingleton<AppVersion>();
        services.AddSingleton<Bookmarks>();

        // One HTTP client for the whole app. It sends the app's name and version and nothing else about the user.
        // TryAdd: the tests give their own, which never touches the internet.
        services.TryAddSingleton(provider => CreateHttpClient(provider.GetRequiredService<AppVersion>()));
        services.AddSingleton(provider => new UpdateChecker(
            provider.GetRequiredService<HttpClient>(), UpdateChecker.TrialChannel));
        services.AddSingleton(provider => new UpdateDownloader(provider.GetRequiredService<HttpClient>()));

        services.AddSingleton(_ => BundledPacks.InstallAndOpen(PackLibrary.DefaultFolder()));
        services.AddSingleton(provider => new SearchService(provider.GetRequiredService<PackLibrary>().Packs));
        services.AddSingleton<MotionPolicy>();
        services.AddSingleton<ContentLoader>();
        services.AddSingleton(provider => provider.GetRequiredService<ContentLoader>().LoadFeed());
        services.AddSingleton(provider => provider.GetRequiredService<ContentLoader>().LoadPeople());
        services.AddSingleton(provider => CatechismSource.From(provider.GetRequiredService<PackLibrary>()));
        services.AddSingleton(provider => new DailyFeedPlanner(
            provider.GetRequiredService<CatechismSource>().Passages,
            provider.GetRequiredService<FeedContent>(),
            provider.GetRequiredService<PeopleFile>().People));

        // Feedback: the relay's address comes from Assets/Feedback/feedback.json; an empty one means "open GitHub".
        services.AddSingleton(provider => provider.GetRequiredService<ContentLoader>().LoadFeedback());
        services.AddSingleton(provider => new FeedbackSender(
            provider.GetRequiredService<HttpClient>(),
            Uri.TryCreate(provider.GetRequiredService<FeedbackFile>().RelayUrl, UriKind.Absolute, out Uri? relay)
                ? relay
                : null));
        services.AddSingleton<Func<FeedbackKind, FeedbackViewModel>>(provider => kind => new FeedbackViewModel(
            kind,
            provider.GetRequiredService<FeedbackFile>(),
            provider.GetRequiredService<FeedbackSender>(),
            provider.GetRequiredService<AppVersion>()));

        services.AddSingleton(provider => provider.GetRequiredService<ContentLoader>().LoadTutorial());
        services.AddSingleton(provider => provider.GetRequiredService<ContentLoader>().LoadQuestions());
        services.AddSingleton(provider => provider.GetRequiredService<ContentLoader>().LoadNotes());
        services.AddSingleton<ReleaseNotes>();
        services.AddSingleton<FeedViewModel>();
        services.AddSingleton<SearchViewModel>();
        services.AddSingleton<LibraryViewModel>();
        services.AddSingleton<SettingsViewModel>();
        services.AddSingleton<ShellViewModel>();

        return services.BuildServiceProvider();
    }

    /// <summary>
    /// Create the app's HTTP client.
    /// </summary>
    /// <param name="version">This installation's version, sent as part of the client's name.</param>
    /// <returns>The client; the service provider disposes of it when the app closes.</returns>
    private static HttpClient CreateHttpClient(AppVersion version)
    {
        // A whole update can take a while on a slow rural connection; quick requests set shorter limits of
        // their own.
        HttpClient client = new() { Timeout = TimeSpan.FromMinutes(10) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Berea/" + version.Display);
        return client;
    }
}
