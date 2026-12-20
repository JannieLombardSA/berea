// SCREEN TESTS: shows every screen at a phone's size and lets its animations run. Each screen must draw without
// an error. With the environment variable BEREA_SCREENSHOTS set to a folder, a picture of each moment is saved
// there, for checking the look by eye.

using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Berea.App.Services;
using Berea.App.ViewModels;
using Berea.App.Views;
using Microsoft.Extensions.DependencyInjection;

namespace Berea.App.Tests;

/// <summary>
/// Draws every screen at phone size.
/// </summary>
public sealed class ScreenTests
{
    /// <summary>
    /// A common Android phone's screen in device-independent pixels (e.g. 1080 x 2340 pixels at 2.625 density).
    /// </summary>
    private const double PhoneWidth = 412;

    /// <summary>The phone screen's height in device-independent pixels.</summary>
    private const double PhoneHeight = 892;

    /// <summary>
    /// Show each card, let it animate, and draw it; then search and draw the results.
    /// </summary>
    [AvaloniaFact]
    public void EveryScreenDraws()
    {
        using ServiceProvider services = AppServices.Build(null);
        ShellViewModel shell = services.GetRequiredService<ShellViewModel>();
        Window window = new()
        {
            Width = PhoneWidth,
            Height = PhoneHeight,
            Content = new ShellView { DataContext = shell },
        };
        window.Show();

        Run(1.5);
        Save(window, "1-catechism");

        shell.Feed.NextCommand.Execute(null);
        Run(3.0);
        Save(window, "2-map-drawing");
        Run(5.0);
        Save(window, "3-map-finished");

        shell.Feed.NextCommand.Execute(null);
        Run(2.5);
        Save(window, "4-timeline");

        shell.Feed.NextCommand.Execute(null);
        Run(0.6);
        Save(window, "5-end");

        shell.ShowSearchCommand.Execute(null);
        shell.Search.Query = "troos";
        Run(1.0);
        Assert.NotEmpty(shell.Search.Results);
        shell.Search.Results[0].ToggleExpandedCommand.Execute(null);
        Run(0.3);
        Save(window, "6-search");

        shell.ShowSettingsCommand.Execute(null);
        Run(0.3);
        Save(window, "7-settings");

        window.Close();
    }

    /// <summary>
    /// Let the app run for a while: timers, animations and awaited delays all move on, and frames are drawn.
    /// </summary>
    /// <param name="seconds">How long to run, in seconds of real time.</param>
    private static void Run(double seconds)
    {
        DateTime until = DateTime.UtcNow.AddSeconds(seconds);
        while (DateTime.UtcNow < until)
        {
            // One frame at about 60 frames per second.
            Thread.Sleep(16);
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
        }
    }

    /// <summary>
    /// Draw the window and, when BEREA_SCREENSHOTS is set, save the picture.
    /// </summary>
    /// <param name="window">The window to draw.</param>
    /// <param name="name">The picture's file name, without extension.</param>
    private static void Save(Window window, string name)
    {
        using WriteableBitmap? frame = window.CaptureRenderedFrame();
        Assert.NotNull(frame);

        string? folder = Environment.GetEnvironmentVariable("BEREA_SCREENSHOTS");
        if (!string.IsNullOrEmpty(folder))
        {
            Directory.CreateDirectory(folder);
            frame.Save(Path.Combine(folder, name + ".png"), PngBitmapEncoderOptions.Default);
        }
    }
}
