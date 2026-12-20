// TEST APP: starts Berea on Avalonia's headless platform with the real Skia renderer, so tests can draw real
// pictures without a screen. The app's data folder is a fresh temporary folder, so tests never touch a real
// library on the computer running them.

using Avalonia;
using Avalonia.Headless;

[assembly: AvaloniaTestApplication(typeof(Berea.App.Tests.TestAppBuilder))]

// The language and the settings file are shared by the whole app, so tests that change them must not run at the
// same time as tests that draw screens.
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace Berea.App.Tests;

/// <summary>
/// Configures the headless app for the tests.
/// </summary>
public static class TestAppBuilder
{
    /// <summary>
    /// Build the headless app. xUnit calls this once, through the assembly attribute above.
    /// </summary>
    /// <returns>The configured application builder.</returns>
    public static AppBuilder BuildAvaloniaApp()
    {
        // On Linux, .NET puts "local application data" under XDG_DATA_HOME: pointing it at a temporary folder
        // keeps the tests' pack library away from any real one.
        string data = Path.Combine(Path.GetTempPath(), "berea-app-tests-" + Guid.NewGuid().ToString("N"));
        Environment.SetEnvironmentVariable("XDG_DATA_HOME", data);

        return AppBuilder.Configure<App>()
            .UseSkia()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
    }
}
