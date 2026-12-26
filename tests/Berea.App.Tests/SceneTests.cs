// SCENE TESTS: the small cartoon scenes on some cards (Controls/SceneView, Controls/Scenes). Every scene draws, moves
// over time, stands still when animations are off, and every fact names only scenes that exist. With BEREA_SCREENSHOTS
// set, a picture of each scene and of a fact card with its scene is saved there.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.VisualTree;
using Berea.App.Controls;
using Berea.App.Controls.Scenes;
using Berea.App.Feed;
using Berea.App.ViewModels;
using Berea.Core.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace Berea.App.Tests;

/// <summary>
/// Tests for the card scenes.
/// </summary>
public sealed class SceneTests
{
    /// <summary>Every scene's name.</summary>
    private static readonly string[] Names = ["drukpers", "gemeente", "sinode", "ossewa", "skepe", "huisgodsdiens", "ballingskap"];

    /// <summary>
    /// Each scene draws at a card's width in the scene's shape, and its picture changes as time passes. (Whether the
    /// window keeps asking for frames is not compared here: the test platform stops a window's frames once an earlier
    /// test's window has closed, which a phone, with its one window, never does.)
    /// </summary>
    [AvaloniaFact]
    public void EverySceneDrawsAndMoves()
    {
        StackPanel scenes = new();
        foreach (string name in Names)
        {
            scenes.Children.Add(new SceneView { Scene = name });
        }

        Window window = new() { Width = 380, Height = 1150, Content = scenes };
        window.Show();
        ScreenTests.Run(0.4);
        using WriteableBitmap? before = window.CaptureRenderedFrame();
        List<RenderTargetBitmap> first = [.. scenes.Children.Cast<SceneView>().Select(Picture)];
        ScreenTests.Run(0.7);
        using WriteableBitmap? after = window.CaptureRenderedFrame();
        foreach (SceneView view in scenes.Children.Cast<SceneView>())
        {
            Assert.Equal(view.Bounds.Width * 210 / 380, view.Bounds.Height, 0);
            using RenderTargetBitmap later = Picture(view);
            using RenderTargetBitmap earlier = first[scenes.Children.IndexOf(view)];
            Assert.False(SamePixels(earlier, later), $"{view.Scene} did not move.");
        }

        Assert.NotNull(before);
        Assert.NotNull(after);
        ScreenTests.Save(window, "scenes-all");
        window.Close();
    }

    /// <summary>
    /// With animations off the scene stands still: two pictures some time apart are the same.
    /// </summary>
    [AvaloniaFact]
    public void ASceneStandsStillWhenAnimationsAreOff()
    {
        SceneView view = new() { Scene = "drukpers", IsAnimated = false };
        Window window = new() { Width = 380, Height = 260, Content = view };
        window.Show();
        ScreenTests.Run(0.3);
        using WriteableBitmap? first = window.CaptureRenderedFrame();
        ScreenTests.Run(0.6);
        using WriteableBitmap? later = window.CaptureRenderedFrame();
        Assert.True(SamePixels(first!, later!));
        window.Close();
    }

    /// <summary>
    /// A view without a scene, or with an unknown one, takes no room, so a plain card looks as it always did.
    /// </summary>
    [AvaloniaFact]
    public void NoSceneTakesNoRoom()
    {
        SceneView view = new() { Scene = "onbekend" };
        Window window = new() { Width = 380, Height = 260, Content = new StackPanel { Children = { view } } };
        window.Show();
        ScreenTests.Run(0.2);
        Assert.Equal(0, view.Bounds.Height);
        window.Close();
    }

    /// <summary>
    /// Every fact that has a scene names one that exists; a fact card with a scene draws in the feed.
    /// </summary>
    [AvaloniaFact]
    public void FactsNameRealScenesAndDrawInTheFeed()
    {
        using ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        FeedContent feed = services.GetRequiredService<FeedContent>();
        List<FactSource> withScenes = [.. feed.Facts.Where(fact => fact.Scene is not null)];
        Assert.NotEmpty(withScenes);
        Assert.All(withScenes, fact => Assert.NotNull(Scene.Named(fact.Scene)));

        SettingsStore store = services.GetRequiredService<SettingsStore>();
        store.Save(store.Load() with { GuideSeen = true });
        ShellViewModel shell = services.GetRequiredService<ShellViewModel>();
        Window window = ScreenTests.Show(shell, 412, 892);
        for (int i = 0; i < 400 && !(shell.Feed.Cards[shell.Feed.SelectedIndex] is FactCardViewModel { Fact.Scene: not null }); i++)
        {
            shell.Feed.NextCommand.Execute(null);
        }

        ScreenTests.Run(1.5);
        Assert.IsType<FactCardViewModel>(shell.Feed.Cards[shell.Feed.SelectedIndex]);
        SceneView scene = window.GetVisualDescendants().OfType<SceneView>().First(view => view.IsEffectivelyVisible);
        Assert.True(scene.Bounds.Height > 100);
        ScreenTests.Save(window, "feed-fact-scene");
        window.Close();
    }

    /// <summary>
    /// Whether two pictures are the same, pixel for pixel.
    /// </summary>
    /// <param name="a">One picture.</param>
    /// <param name="b">The other.</param>
    /// <returns>True when every pixel matches.</returns>
    private static bool SamePixels(Bitmap a, Bitmap b)
    {
        return Pixels(a).AsSpan().SequenceEqual(Pixels(b));
    }

    /// <summary>
    /// A picture's pixels.
    /// </summary>
    /// <param name="picture">The picture.</param>
    /// <returns>Its pixels, four bytes each, row by row.</returns>
    private static byte[] Pixels(Bitmap picture)
    {
        int stride = picture.PixelSize.Width * 4;
        byte[] pixels = new byte[stride * picture.PixelSize.Height];
        System.Runtime.InteropServices.GCHandle pin = System.Runtime.InteropServices.GCHandle.Alloc(pixels, System.Runtime.InteropServices.GCHandleType.Pinned);
        try
        {
            picture.CopyPixels(new PixelRect(picture.PixelSize), pin.AddrOfPinnedObject(), pixels.Length, stride);
        }
        finally
        {
            pin.Free();
        }

        return pixels;
    }

    /// <summary>
    /// Draw a scene as it looks at this moment.
    /// </summary>
    /// <param name="view">The scene's view.</param>
    /// <returns>The picture.</returns>
    private static RenderTargetBitmap Picture(SceneView view)
    {
        RenderTargetBitmap picture = new(new PixelSize((int)view.Bounds.Width, (int)view.Bounds.Height));
        picture.Render(view);
        return picture;
    }
}
