// SHARE TESTS: the picture of a card that "Deel" shares. It must show the whole card at its true proportions: in
// version 0.4.7 the words inside the frame were drawn 2.5 times too large, so a shared card showed only its top-left
// corner (tester's report, 24 December 2026), and at Groter the card was a narrow strip. A letter shared from a scroll
// must hold its whole passage: in 0.4.10 a long one (the Nicene Creed) was cut off at the height of the window.

using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Berea.App.Controls;
using Berea.App.ViewModels;
using Berea.App.Views;
using Berea.Core.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace Berea.App.Tests;

/// <summary>
/// Tests for the picture <see cref="ShareButton"/> makes.
/// </summary>
public sealed class ShareTests
{
    /// <summary>The picture's resolution, as in ShareButton: 2.5 times the logical size.</summary>
    private const double PictureScale = 2.5;

    /// <summary>The narrowest a card is laid out for its picture, as in ShareButton.</summary>
    private const double PictureMinWidth = 360;

    /// <summary>
    /// At the usual text size and at Groter, the shared picture of a feed card is the card at least a phone's card
    /// wide, and what is drawn inside it is the same as a plain drawing of the card at its own size, only sharper.
    /// </summary>
    [AvaloniaFact]
    public void TheSharedPictureShowsTheWholeCard()
    {
        using ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        SettingsStore store = services.GetRequiredService<SettingsStore>();
        store.Save(store.Load() with { GuideSeen = true });
        ShellViewModel shell = services.GetRequiredService<ShellViewModel>();
        try
        {
            foreach (bool larger in new[] { false, true })
            {
                shell.Settings.IsTextLarger = larger;
                shell.Settings.IsTextNormal = !larger;
                Window window = new() { Width = 412, Height = 915, Content = new ShellView { DataContext = shell } };
                window.Show();
                shell.ShowFeedCommand.Execute(null);
                shell.Feed.SelectedIndex = shell.Feed.Cards.IndexOf(shell.Feed.Cards.OfType<CatechismCardViewModel>().First());
                Run(0.5);

                ShareButton button = window.GetVisualDescendants().OfType<ShareButton>().First(b => b.IsEffectivelyVisible);
                Control card = button.GetVisualAncestors().OfType<Control>().First(c => c.Classes.Contains("card"));

                double width = Math.Max(card.Bounds.Width, PictureMinWidth);
                using RenderTargetBitmap picture = ShareButton.Capture(card);
                Assert.Equal((int)Math.Ceiling(width * PictureScale), picture.PixelSize.Width);

                // A plain drawing of the card, laid out as for its picture, at one pixel per logical pixel.
                using RenderTargetBitmap plain = DrawPlain(card, width);
                double difference = MeanDifference(picture, plain);
                Assert.True(difference < 12, $"The shared picture differs from the card (mean difference {difference:F1}).");

                window.Close();
            }
        }
        finally
        {
            shell.Settings.IsTextNormal = true;
        }
    }

    /// <summary>
    /// Draw the card as its picture would show it, at its own size: buttons hidden, at the picture's width.
    /// </summary>
    /// <param name="card">The card.</param>
    /// <param name="width">The width it is laid out at.</param>
    /// <returns>The drawing.</returns>
    private static RenderTargetBitmap DrawPlain(Control card, double width)
    {
        card.Classes.Add("capturing");
        try
        {
            Thickness margin = card.Margin;
            card.Measure(new Size(width + margin.Left + margin.Right, double.PositiveInfinity));
            card.Arrange(new Rect(
                new Point(card.Bounds.X - margin.Left, card.Bounds.Y - margin.Top),
                new Size(width + margin.Left + margin.Right, card.DesiredSize.Height)));
            RenderTargetBitmap plain = new(
                new PixelSize((int)Math.Ceiling(card.Bounds.Width), (int)Math.Ceiling(card.Bounds.Height)),
                new Vector(96, 96));
            plain.Render(card);
            return plain;
        }
        finally
        {
            card.Classes.Remove("capturing");
            card.InvalidateMeasure();
        }
    }

    /// <summary>
    /// The mean difference in brightness between a large picture and a small one, after shrinking the large one to the
    /// small one's size by averaging blocks of pixels.
    /// </summary>
    /// <param name="large">The shared picture.</param>
    /// <param name="small">The plain drawing.</param>
    /// <returns>The mean difference, 0 to 255.</returns>
    private static double MeanDifference(Bitmap large, Bitmap small)
    {
        byte[] big = Pixels(large);
        byte[] little = Pixels(small);
        int bw = large.PixelSize.Width;
        int bh = large.PixelSize.Height;
        int sw = small.PixelSize.Width;
        int sh = small.PixelSize.Height;
        double total = 0;
        for (int y = 0; y < sh; y++)
        {
            for (int x = 0; x < sw; x++)
            {
                int x0 = x * bw / sw;
                int x1 = Math.Max(x0 + 1, (x + 1) * bw / sw);
                int y0 = y * bh / sh;
                int y1 = Math.Max(y0 + 1, (y + 1) * bh / sh);
                double sum = 0;
                for (int by = y0; by < y1 && by < bh; by++)
                {
                    for (int bx = x0; bx < x1 && bx < bw; bx++)
                    {
                        sum += Brightness(big, (by * bw) + bx);
                    }
                }

                double average = sum / ((y1 - y0) * (x1 - x0));
                total += Math.Abs(average - Brightness(little, (y * sw) + x));
            }
        }

        return total / (sw * sh);
    }

    /// <summary>
    /// A pixel's brightness.
    /// </summary>
    /// <param name="pixels">The picture's pixels, four bytes each.</param>
    /// <param name="index">The pixel's number.</param>
    /// <returns>The mean of its three colours.</returns>
    private static double Brightness(byte[] pixels, int index)
    {
        int at = index * 4;
        return (pixels[at] + pixels[at + 1] + pixels[at + 2]) / 3.0;
    }

    /// <summary>
    /// Copy a picture's pixels out, four bytes a pixel.
    /// </summary>
    /// <param name="picture">The picture.</param>
    /// <returns>The pixels.</returns>
    private static byte[] Pixels(Bitmap picture)
    {
        int width = picture.PixelSize.Width;
        int height = picture.PixelSize.Height;
        byte[] pixels = new byte[width * height * 4];
        IntPtr buffer = Marshal.AllocHGlobal(pixels.Length);
        try
        {
            picture.CopyPixels(new PixelRect(0, 0, width, height), buffer, pixels.Length, width * 4);
            Marshal.Copy(buffer, pixels, 0, pixels.Length);
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }

        return pixels;
    }

    /// <summary>
    /// Let the app run for a while: layout, rendering and timers.
    /// </summary>
    /// <param name="seconds">How long.</param>
    private static void Run(double seconds)
    {
        DateTime until = DateTime.UtcNow.AddSeconds(seconds);
        while (DateTime.UtcNow < until)
        {
            Thread.Sleep(16);
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
        }
    }
    /// <summary>
    /// Every passage of every scroll fits whole in its letter: the passage's text is laid out to its full height,
    /// and the letter is no taller than 1.9 times its width unless it is already at its widest.
    /// </summary>
    [AvaloniaFact]
    public void EveryLetterHoldsItsWholePassage()
    {
        using ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        ShellViewModel shell = services.GetRequiredService<ShellViewModel>();
        Window window = new() { Width = 412, Height = 915, Content = new Border() };
        window.Show();
        OverlayLayer overlay = OverlayLayer.GetOverlayLayer(window.Content as Visual ?? window)!;
        int letters = 0;
        foreach (WorkTileViewModel work in shell.Library.Works.Where(tile => tile.IsScroll))
        {
            foreach (PassageViewModel passage in work.Reader.AllPassages)
            {
                LetterView view = new() { DataContext = new LetterViewModel(work.Reader.Title, passage.Label, passage.Answer, null) };
                Canvas.SetLeft(view, -10_000);
                overlay.Children.Add(view);
                overlay.UpdateLayout();
                ShareButton.FitLetter(view);
                // The letter must be as tall as its whole content needs at the width it was given.
                double height = view.Bounds.Height;
                view.Measure(new Size(view.Bounds.Width, double.PositiveInfinity));
                Assert.True(
                    height + 0.5 >= view.DesiredSize.Height,
                    $"{work.Reader.Title}, {passage.Label}: the letter needs {view.DesiredSize.Height} but has {height}.");
                Assert.True(
                    view.Bounds.Height <= view.Bounds.Width * 1.9 + 0.5 || view.Bounds.Width >= 900,
                    $"{work.Reader.Title}, {passage.Label}: {view.Bounds.Width} wide and {view.Bounds.Height} tall.");
                overlay.Children.Remove(view);
                letters++;
            }
        }

        Assert.True(letters > 100, $"Only {letters} letters were tried.");
        window.Close();
    }

    /// <summary>
    /// The heading of a letter of several verses: runs become ranges and "vers" becomes "verse"; labels numbered
    /// differently are listed.
    /// </summary>
    [Fact]
    public void ChosenVersesAreHeadedWithTheirRange()
    {
        Assert.Equal("Athanasius, vers 3", VersePickerViewModel.HeadingOf(["Athanasius, vers 3"]));
        Assert.Equal("Athanasius, verse 3–5", VersePickerViewModel.HeadingOf(["Athanasius, vers 3", "Athanasius, vers 4", "Athanasius, vers 5"]));
        Assert.Equal("Athanasius, verse 3–4, 9", VersePickerViewModel.HeadingOf(["Athanasius, vers 3", "Athanasius, vers 4", "Athanasius, vers 9"]));
        Assert.Equal("Agtergrond: Athanasius; Athanasius, vers 1", VersePickerViewModel.HeadingOf(["Agtergrond: Athanasius", "Athanasius, vers 1"]));
    }

}
