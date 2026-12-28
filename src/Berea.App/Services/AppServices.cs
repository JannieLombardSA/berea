// COMPOSITION ROOT: the one place where Berea's parts are created and connected (docs/STANDARD.md, section 7).
// Every other class receives what it needs through its constructor and never creates services itself.

using Berea.App.Feed;
using Berea.App.ViewModels;
using Berea.Core.Feedback;
using Berea.Core.Notes;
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
    /// Create every service and view model the app needs: the head's own platform services, then the defaults for
    /// anything it did not give, the core services, the content, and the screens. Each group has its own method, as
    /// the architecture guides ask, so a change to one part touches one place.
    /// </summary>
    /// <param name="platformServices">
    /// The head's own registrations (Desktop or Android); null in tests, where safe defaults are used.
    /// </param>
    /// <returns>The service provider; the caller disposes of it when the app closes, which closes the packs.</returns>
    public static ServiceProvider Build(Action<IServiceCollection>? platformServices)
    {
        ServiceCollection services = new();
        platformServices?.Invoke(services);
        services.AddPlatformDefaults()
            .AddBereaCore()
            .AddBereaContent()
            .AddBereaScreens();
        return services.BuildServiceProvider();
    }

    /// <summary>
    /// The platform services a head did not provide: safe defaults. TryAdd keeps the head's own choice.
    /// </summary>
    /// <param name="services">The registrations so far.</param>
    /// <returns>The same registrations, for chaining.</returns>
    public static IServiceCollection AddPlatformDefaults(this IServiceCollection services)
    {
        services.TryAddSingleton<IReducedMotionSource, NoReducedMotionSource>();
        services.TryAddSingleton(UpdateSource.GitHub);
        services.TryAddSingleton<MainViewTracker>();
        services.TryAddSingleton<ILinkOpener, LauncherLinkOpener>();
        services.TryAddSingleton<IShareService, NoShareService>();
        services.TryAddSingleton<IDownloadService, NoDownloadService>();
        services.TryAddSingleton<IScreenCutout, NoScreenCutout>();
        services.TryAddSingleton<IThemeSwitch, AvaloniaThemeSwitch>();
        services.TryAddSingleton<IAppLock, NoAppLock>();
        services.TryAddSingleton<IScreenPrivacy, NoScreenPrivacy>();

        // The notes key: on the desktop a private file beside the settings. Android gives its own, locked by the
        // Android Keystore (Berea.Android/AndroidNoteKeySource).
        services.TryAddSingleton<INoteKeySource>(_ => new FileNoteKeySource(SettingsStore.DefaultFolder()));
        services.TryAddSingleton(TimeProvider.System);
        return services;
    }

    /// <summary>
    /// The core services: settings, the network, updates, packs, search and feedback (the business and data layers;
    /// their code is in Berea.Core, which stays free of any framework).
    /// </summary>
    /// <param name="services">The registrations so far.</param>
    /// <returns>The same registrations, for chaining.</returns>
    public static IServiceCollection AddBereaCore(this IServiceCollection services)
    {
        // The user's settings come first: the language must be chosen before any screen or word is created.
        SettingsStore settings = new(SettingsStore.DefaultFolder());
        LanguageSetup.Apply(settings.Load().Language);
        services.AddSingleton(settings);
        services.AddSingleton<AppVersion>();
        services.AddSingleton<Bookmarks>();
        services.AddSingleton<StudyProgress>();

        // The study notes, encrypted, in the same private folder as the settings (Berea.Core/Notes/NoteBook).
        // TryAdd: the tests give their own, in a folder of their own.
        services.TryAddSingleton(provider => new NoteBook(
            SettingsStore.DefaultFolder(),
            provider.GetRequiredService<INoteKeySource>(),
            provider.GetRequiredService<TimeProvider>()));

        // One HTTP client for the whole app. It sends the app's name and version and nothing else about the user.
        // TryAdd: the tests give their own, which never touches the internet.
        services.TryAddSingleton(provider => CreateHttpClient(provider.GetRequiredService<AppVersion>()));
        // TryAdd: a head whose packages come from another channel (Linux) registers its own checker first.
        services.TryAddSingleton(provider => new UpdateChecker(
            provider.GetRequiredService<HttpClient>(), UpdateChecker.TrialChannel));

        services.AddSingleton(_ => BundledPacks.InstallAndOpen(PackLibrary.DefaultFolder()));
        services.AddSingleton(provider => new SearchService(provider.GetRequiredService<PackLibrary>().Packs));
        services.AddSingleton<MotionPolicy>();

        // Feedback goes to Berea's own relay, whose address is in Assets/Feedback/feedback.json; an empty one means
        // there is no relay yet, and the form says so.
        services.AddSingleton(provider => new FeedbackSender(
            provider.GetRequiredService<HttpClient>(),
            Uri.TryCreate(provider.GetRequiredService<FeedbackFile>().RelayUrl, UriKind.Absolute, out Uri? relay)
                ? relay
                : null));
        return services;
    }

    /// <summary>
    /// The bundled content: the feed, the people, feedback areas, the guide, the common questions, the notes
    /// on what changed, the shelf, the Erkennings page and the privacy policy, each read once from its data file.
    /// </summary>
    /// <param name="services">The registrations so far.</param>
    /// <returns>The same registrations, for chaining.</returns>
    public static IServiceCollection AddBereaContent(this IServiceCollection services)
    {
        services.AddSingleton<ContentLoader>();
        services.AddSingleton(provider => provider.GetRequiredService<ContentLoader>().LoadFeed());
        services.AddSingleton(provider => provider.GetRequiredService<ContentLoader>().LoadPeople());
        services.AddSingleton(provider => provider.GetRequiredService<ContentLoader>().LoadFeedback());
        services.AddSingleton(provider => provider.GetRequiredService<ContentLoader>().LoadGuide());
        services.AddSingleton(provider => provider.GetRequiredService<ContentLoader>().LoadNotes());
        services.AddSingleton(provider => provider.GetRequiredService<ContentLoader>().LoadShelf());
        services.AddSingleton(provider => provider.GetRequiredService<ContentLoader>().LoadCredits());
        services.AddSingleton(provider => provider.GetRequiredService<ContentLoader>().LoadPrivacy());
        services.AddSingleton(provider => CatechismSource.From(provider.GetRequiredService<PackLibrary>()));
        services.AddSingleton(provider => WorksFile.From(provider.GetRequiredService<PackLibrary>()));
        services.AddSingleton(provider => new StudyCatalog(provider.GetRequiredService<WorksFile>()));
        services.AddSingleton(provider => provider.GetRequiredService<ContentLoader>().LoadSeasons());
        // The feed's shuffle. TryAdd for the random source: a test can give a seeded one.
        services.TryAddSingleton(Random.Shared);
        services.AddSingleton(provider => new CardDeck(
            provider.GetRequiredService<SettingsStore>(),
            provider.GetRequiredService<SeasonsFile>(),
            provider.GetRequiredService<Random>()));
        services.AddSingleton(provider => new DailyFeedPlanner(
            provider.GetRequiredService<CatechismSource>().Passages,
            provider.GetRequiredService<FeedContent>(),
            provider.GetRequiredService<PeopleFile>().People,
            [.. provider.GetRequiredService<WorksFile>().All.Where(work => work.PackId != CatechismSource.PackId)],
            provider.GetRequiredService<CardDeck>()));
        services.AddSingleton<ReleaseNotes>();
        return services;
    }

    /// <summary>
    /// The screens' view models (the presentation layer's logic).
    /// </summary>
    /// <param name="services">The registrations so far.</param>
    /// <returns>The same registrations, for chaining.</returns>
    public static IServiceCollection AddBereaScreens(this IServiceCollection services)
    {
        services.AddSingleton<Func<FeedbackKind, FeedbackViewModel>>(provider => kind => new FeedbackViewModel(
            kind,
            provider.GetRequiredService<FeedbackFile>(),
            provider.GetRequiredService<FeedbackSender>(),
            provider.GetRequiredService<AppVersion>()));
        services.AddSingleton<FeedViewModel>();
        services.AddSingleton<SearchViewModel>();
        services.AddSingleton<LibraryViewModel>();
        services.AddSingleton<NotesSettingsViewModel>();
        services.AddSingleton<SettingsViewModel>();
        services.AddSingleton<StudyViewModel>();
        services.AddSingleton<ShellViewModel>();
        return services;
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
