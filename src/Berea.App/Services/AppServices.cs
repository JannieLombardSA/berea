// COMPOSITION ROOT: the one place where Berea's parts are created and connected (docs/STANDARD.md, section 7).
// Every other class receives what it needs through its constructor and never creates services itself.

using Berea.App.ViewModels;
using Berea.Core.Packs;
using Berea.Core.Platform;
using Berea.Core.Search;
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

        services.AddSingleton(_ => BundledPacks.InstallAndOpen(PackLibrary.DefaultFolder()));
        services.AddSingleton(provider => new SearchService(provider.GetRequiredService<PackLibrary>().Packs));
        services.AddSingleton<MotionPolicy>();
        services.AddSingleton<FeedLoader>();

        services.AddSingleton<FeedViewModel>();
        services.AddSingleton<SearchViewModel>();
        services.AddSingleton<ShellViewModel>();

        return services.BuildServiceProvider();
    }
}
