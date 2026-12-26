// SCREEN TESTS: shows every screen at a phone's size and lets its animations run; the main screens are also drawn
// at the widths of each window size class, to check the layout follows the window. Each screen must draw without
// an error. With the environment variable BEREA_SCREENSHOTS set to a folder, a picture of each moment is saved
// there, for checking the look by eye.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Berea.App.Services;
using Berea.App.ViewModels;
using Berea.App.Views;
using Berea.Core.Feedback;
using Berea.Core.Platform;
using Berea.Core.Settings;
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
    /// Show each of the day's cards, let it animate, and draw it; then the Biblioteek, search, settings and feedback.
    /// </summary>
    [AvaloniaFact]
    public void EveryScreenDraws()
    {
        using ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        SettingsStore store = services.GetRequiredService<SettingsStore>();
        store.Save(store.Load() with { GuideSeen = true });
        ShellViewModel shell = services.GetRequiredService<ShellViewModel>();
        Window window = Show(shell);

        // Today's cards, up to and including the card that offers to go deeper (the feed itself has no end).
        int todaysCards = shell.Feed.Cards.IndexOf(shell.Feed.Cards.OfType<EndCardViewModel>().First()) + 1;
        for (int i = 0; i < todaysCards; i++)
        {
            CardViewModel card = shell.Feed.Cards[i];
            Run(card is MapCardViewModel ? 8.0 : 1.5);
            Save(window, $"feed-{i + 1:00}-{card.GetType().Name.Replace("CardViewModel", string.Empty, StringComparison.Ordinal)}");
            shell.Feed.NextCommand.Execute(null);
        }

        shell.ShowLibraryCommand.Execute(null);
        Run(0.3);
        Save(window, "library-1-home");
        shell.Library.OpenReaderAt("Sondag 4");
        Run(0.3);
        Save(window, "library-2-reader");
        shell.Library.BackCommand.Execute(null);
        Run(0.3);

        // A book taken off the shelf: drawn at moments along the opening, then left to finish on its own.
        shell.Library.Works[2].OpenCommand.Execute(null);
        LibraryView library = window.GetVisualDescendants().OfType<LibraryView>().First();
        library.Opening.Hold();
        Run(0.1);
        foreach (double moment in new[] { 0.0, 250, 450, 700, 900, 1080, 1300, 1550 })
        {
            library.Opening.ShowAt(moment);
            Run(0.05);
            Save(window, $"library-open-{moment:0000}");
        }

        library.Opening.Skip();
        Run(0.3);
        Assert.Null(shell.Library.Animating);
        Save(window, "library-2b-dordt");

        // Back onto the shelf: the closing plays, then the shelf shows again.
        shell.Library.BackCommand.Execute(null);
        Assert.True(shell.Library.IsClosing);
        Run(2.0);
        Assert.Null(shell.Library.Animating);
        Assert.True(shell.Library.IsHome);
        shell.Library.Works[3].OpenCommand.Execute(null);
        shell.Library.Works[3].Reader.OpenSection(shell.Library.Works[3].Reader.Sections[1]);
        Run(2.0);
        Save(window, "library-2c-calvyn");
        shell.Library.BackCommand.Execute(null);
        Run(2.0);

        // Burgon: a book with its English PDF offered under the title.
        shell.Library.Works[4].OpenCommand.Execute(null);
        Run(2.0);
        Save(window, "library-2c-burgon");
        shell.Library.BackCommand.Execute(null);
        Run(2.0);

        // The 95 Theses: a scroll that unrolls instead of a cover that swings open.
        shell.Library.Works[5].OpenCommand.Execute(null);
        library.Opening.Hold();
        Run(0.1);
        foreach (double moment in new[] { 0.0, 450, 700, 900, 1080, 1300, 1480 })
        {
            library.Opening.ShowAt(moment);
            Run(0.05);
            Save(window, $"library-scroll-{moment:0000}");
        }

        // The scroll stays open and is the reader: the heading at the top, the theses scrolling on its paper.
        library.Opening.Skip();
        shell.Library.Works[5].Reader.OpenSection(shell.Library.Works[5].Reader.Sections[0]);
        Run(0.5);
        Save(window, "library-2d-stellings-top");
        shell.Library.Works[5].Reader.OpenSection(shell.Library.Works[5].Reader.Sections[2]);
        shell.Library.Works[5].Reader.AllPassages[26].ToggleEnglishCommand.Execute(null);
        Run(0.5);
        Save(window, "library-2d-stellings");
        shell.Library.BackCommand.Execute(null);
        library.Opening.Skip();
        Run(0.5);

        // Zwingli's 67 Articles of 1523, the second scroll: the opening at the top, then one of Zwingli's own headings.
        shell.Library.Works[6].OpenCommand.Execute(null);
        library.Opening.Skip();
        Run(0.5);
        Save(window, "library-2f-zwingli-top");
        shell.Library.Works[6].Reader.OpenSection(shell.Library.Works[6].Reader.Sections[2]);
        Run(0.5);
        Save(window, "library-2f-zwingli");
        shell.Library.BackCommand.Execute(null);
        library.Opening.Skip();
        Run(0.5);

        // The Vow of 1838, the third scroll.
        shell.Library.Works[7].OpenCommand.Execute(null);
        library.Opening.Skip();
        Run(0.5);
        Save(window, "library-2e-gelofte");

        // The three creeds, the scroll next to the Catechism: the Apostles' Creed, then the Athanasian Creed's verses.
        shell.Library.BackCommand.Execute(null);
        library.Opening.Skip();
        Run(0.5);
        shell.Library.Works[1].OpenCommand.Execute(null);
        library.Opening.Skip();
        Run(0.5);
        Save(window, "library-2g-geloofsbelydenisse");
        shell.Library.Works[1].Reader.OpenSection(shell.Library.Works[1].Reader.Sections[2]);
        Run(0.5);
        Save(window, "library-2g-athanasius");
        shell.Library.BackCommand.Execute(null);
        Run(2.0);
        shell.Library.OpenCreditsCommand.Execute(null);
        Run(0.3);
        Save(window, "library-5-credits");
        shell.Library.BackCommand.Execute(null);
        shell.Library.OpenPeopleCommand.Execute(null);
        Run(0.3);
        Save(window, "library-3-people");
        shell.Library.OpenPerson("calvyn");
        Run(0.3);
        Save(window, "library-4-person");

        shell.ShowSearchCommand.Execute(null);
        Run(0.3);
        Save(window, "search-0-questions");
        shell.Search.Query = "troos";
        Run(1.0);
        Assert.NotEmpty(shell.Search.Results);
        shell.Search.Results[0].ToggleExpandedCommand.Execute(null);
        Run(0.3);
        Save(window, "search");

        shell.ShowSettingsCommand.Execute(null);
        Run(0.3);
        Save(window, "settings");
        shell.Settings.FocusUpdates();
        Run(0.5);
        Save(window, "settings-update-card");
        shell.Settings.OpenPrivacyCommand.Execute(null);
        Run(0.3);
        Save(window, "settings-privacy");
        shell.GoBack();

        // The dark theme: the same old book by candlelight.
        shell.Settings.IsThemeDark = true;
        shell.ShowFeedCommand.Execute(null);
        shell.Feed.SelectedIndex = 0;
        Run(1.5);
        Save(window, "dark-feed");
        shell.ShowLibraryCommand.Execute(null);
        Run(0.3);
        Save(window, "dark-library");
        shell.Library.OpenReaderAt("Sondag 1");
        shell.Library.BackCommand.Execute(null);
        shell.Library.Works[5].OpenCommand.Execute(null);
        window.GetVisualDescendants().OfType<LibraryView>().First().Opening.Skip();
        Run(0.5);
        Save(window, "dark-stellings");
        shell.Library.BackCommand.Execute(null);
        window.GetVisualDescendants().OfType<LibraryView>().First().Opening.Skip();
        Run(0.3);
        shell.Library.OpenCreditsCommand.Execute(null);
        Run(0.3);
        Save(window, "dark-credits");
        shell.Library.BackCommand.Execute(null);
        shell.ShowSearchCommand.Execute(null);
        shell.Search.Query = string.Empty;
        Run(0.6);
        Save(window, "dark-search");
        shell.ShowSettingsCommand.Execute(null);
        Run(0.3);
        Save(window, "dark-settings");
        shell.Settings.IsThemeSystem = true;

        shell.Settings.OpenFeedbackCommand.Execute(FeedbackKind.Problem);
        FeedbackViewModel report = (FeedbackViewModel)shell.CurrentPage;
        Run(0.3);
        Save(window, "feedback-1-report");
        report.AreaIndex = 3;
        report.Text = "Wys meer wys die antwoord twee keer: eers kort, dan heel.";
        report.NextCommand.Execute(null);
        Run(0.3);
        Save(window, "feedback-2-check");
        report.BackCommand.Execute(null);
        report.BackCommand.Execute(null);
        shell.Settings.OpenFeedbackCommand.Execute(FeedbackKind.Suggestion);
        Run(0.3);
        Save(window, "feedback-3-suggest");

        // The first-start guide, opened again from Instellings.
        shell.Settings.ShowGuideCommand.Execute(null);
        Run(0.3);
        Save(window, "guide");
        shell.Guide!.SkipCommand.Execute(null);

        // The largest text size, on the day's first card, then back to normal for the other tests.
        shell.Settings.IsTextLarger = true;
        shell.ShowFeedCommand.Execute(null);
        Run(0.3);
        Save(window, "text-larger");
        shell.Settings.IsTextNormal = true;

        window.Close();
    }

    /// <summary>
    /// The layout follows the window's width: a bottom bar under 600, a rail from 600; the Sondae beside the text from
    /// 840; Afrikaans and English side by side from 1200. Each width class is drawn with its main screens.
    /// </summary>
    /// <param name="width">The window's width, one per window size class.</param>
    /// <param name="height">The window's height.</param>
    [AvaloniaTheory]
    [InlineData(412, 892)]
    [InlineData(720, 900)]
    [InlineData(1000, 720)]
    [InlineData(1440, 900)]
    [InlineData(1920, 1050)]
    public void LayoutFollowsTheWindowWidth(double width, double height)
    {
        using ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        SettingsStore store = services.GetRequiredService<SettingsStore>();
        store.Save(store.Load() with { GuideSeen = true });
        ShellViewModel shell = services.GetRequiredService<ShellViewModel>();
        Window window = Show(shell, width, height);
        Run(1.5);
        Save(window, $"width-{width}-1-feed");

        // The navigation: along the bottom (row 1) on a phone, a rail on the left (row 0) from 600 wide.
        Border nav = window.GetVisualDescendants().OfType<Border>().First(border => border.Classes.Contains("nav"));
        Assert.Equal(width >= 600 ? 0 : 1, Grid.GetRow(nav));

        // The feed: one card at a time, or two side by side like an open book from 1200 wide.
        Assert.Equal(width >= 1200 ? 2 : 1, shell.Feed.PageSize);

        shell.ShowLibraryCommand.Execute(null);
        Run(0.3);
        Save(window, $"width-{width}-2-library");

        // The first moments of a book coming off the shelf, at this width: it must start on its picture.
        shell.Library.Works[2].OpenCommand.Execute(null);
        LibraryView library = window.GetVisualDescendants().OfType<LibraryView>().First();
        library.Opening.Hold();
        Run(0.1);
        library.Opening.ShowAt(0);
        Run(0.05);
        Save(window, $"width-{width}-2b-lift-0");
        library.Opening.ShowAt(250);
        Run(0.05);
        Save(window, $"width-{width}-2b-lift-250");
        library.Opening.Skip();
        shell.Library.BackCommand.Execute(null);
        library.Opening.Skip();
        Run(0.3);
        shell.Library.OpenReaderAt("Sondag 4");
        Run(0.5);
        Border sections = window.GetVisualDescendants().OfType<Border>().First(border => border.Classes.Contains("sections"));
        Assert.Equal(width >= 840, sections.IsVisible);

        // Engels on for the first question: under the Afrikaans on narrow windows, beside it from 1200.
        PassageViewModel first = shell.Library.Reader.Passages[0];
        first.ToggleEnglishCommand.Execute(null);
        Run(0.5);
        Save(window, $"width-{width}-3-reader-english");

        // The scroll at this width: as wide as the window up to its own width, in the middle beyond that.
        shell.Library.BackCommand.Execute(null);
        Run(0.3);
        shell.Library.Works[5].OpenCommand.Execute(null);
        library.Opening.Skip();
        Run(0.5);
        Save(window, $"width-{width}-3b-stellings");
        shell.Library.BackCommand.Execute(null);
        library.Opening.Skip();
        Run(0.3);

        shell.Library.OpenPeopleCommand.Execute(null);
        Run(0.3);
        Save(window, $"width-{width}-4-people");
        shell.ShowSettingsCommand.Execute(null);
        shell.Settings.OpenFeedbackCommand.Execute(FeedbackKind.Problem);
        ((FeedbackViewModel)shell.CurrentPage).NextCommand.Execute(null);
        Run(0.3);
        Save(window, $"width-{width}-6-report-missing");
        shell.ShowSettingsCommand.Execute(null);
        Run(0.3);
        Save(window, $"width-{width}-5-settings");
        window.Close();
    }

    /// <summary>
    /// Pressing Deel on the first card writes a picture of the card and hands it, with its text, to the share
    /// service. The picture is saved with the screenshots, to check by eye that buttons are hidden and Berea's
    /// name is shown.
    /// </summary>
    [AvaloniaFact]
    public void DeelMakesAPictureOfTheCard()
    {
        using ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        SettingsStore store = services.GetRequiredService<SettingsStore>();
        store.Save(store.Load() with { GuideSeen = true });
        ShellViewModel shell = services.GetRequiredService<ShellViewModel>();
        RecordingShareService sharer = new();
        Controls.ShareButton.Service = sharer;
        try
        {
            Window window = Show(shell);
            Run(1.5);
            Controls.ShareButton deel = window.GetVisualDescendants().OfType<Controls.ShareButton>()
                .First(button => button.IsEffectivelyVisible);

            // Scroll to the button first, as a person would on a long card.
            deel.BringIntoView();
            Run(0.3);
            Point centre = deel.TranslatePoint(new Point(deel.Bounds.Width / 2, deel.Bounds.Height / 2), window)!.Value;
            window.MouseDown(centre, MouseButton.Left);
            window.MouseUp(centre, MouseButton.Left);
            Run(0.5);

            Assert.NotNull(sharer.PicturePath);
            Assert.True(new FileInfo(sharer.PicturePath).Length > 10_000);
            Assert.StartsWith("*Vraag", sharer.Text, StringComparison.Ordinal);

            string? folder = Environment.GetEnvironmentVariable("BEREA_SCREENSHOTS");
            if (!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
                File.Copy(sharer.PicturePath, Path.Combine(folder, "shared-picture.png"), overwrite: true);
            }

            window.Close();
        }
        finally
        {
            Controls.ShareButton.Service = null;
        }
    }

    /// <summary>
    /// Pressing Deel on a scroll shares that passage as an old letter, with a short caption: a short thesis on a page of
    /// the usual height, the long heading on a longer one. Pressing it on the second thesis shares the second, not the
    /// one above it. The pictures are saved with the screenshots.
    /// </summary>
    [AvaloniaFact]
    public void DeelOnAScrollSharesALetter()
    {
        using ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        SettingsStore store = services.GetRequiredService<SettingsStore>();
        store.Save(store.Load() with { GuideSeen = true });
        ShellViewModel shell = services.GetRequiredService<ShellViewModel>();
        RecordingShareService sharer = new();
        Controls.ShareButton.Service = sharer;
        try
        {
            Window window = Show(shell);
            shell.ShowLibraryCommand.Execute(null);
            Run(0.3);
            LibraryView library = window.GetVisualDescendants().OfType<LibraryView>().First();
            WorkTileViewModel theses = shell.Library.Works[5];
            theses.OpenCommand.Execute(null);
            library.Opening.Skip();
            theses.Reader.OpenSection(theses.Reader.Sections[0]);
            Run(0.3);

            int[] passages = [0, 2, 5];
            int[] pictureHeights = [.. passages.Select(passage =>
            {
                ItemsControl list = window.GetVisualDescendants().OfType<ItemsControl>()
                    .First(items => items.IsEffectivelyVisible && items.ItemsPanelRoot is VirtualizingStackPanel);
                list.ScrollIntoView(passage);
                Run(0.2);
                Controls.ShareButton deel = list.ContainerFromIndex(passage)!.GetVisualDescendants()
                    .OfType<Controls.ShareButton>().Single();
                deel.BringIntoView();
                Run(0.2);
                Point centre = deel.TranslatePoint(new Point(deel.Bounds.Width / 2, deel.Bounds.Height / 2), window)!.Value;
                window.MouseDown(centre, MouseButton.Left);
                window.MouseUp(centre, MouseButton.Left);
                Run(0.5);

                string label = theses.Reader.AllPassages[passage].Label;
                Assert.Equal($"*{label}*\nLuther: Die 95 Stellings (1517)\n— Waterpoort, Bybelstudiegids", sharer.Text);
                using Bitmap picture = new(sharer.PicturePath!);
                Assert.Equal(1350, picture.PixelSize.Width);
                string? folder = Environment.GetEnvironmentVariable("BEREA_SCREENSHOTS");
                if (!string.IsNullOrEmpty(folder))
                {
                    Directory.CreateDirectory(folder);
                    File.Copy(sharer.PicturePath!, Path.Combine(folder, $"shared-letter-{passage}.png"), overwrite: true);
                }

                return picture.PixelSize.Height;
            })];

            Assert.Equal(1800, pictureHeights[1]);
            Assert.True(pictureHeights[0] > pictureHeights[1]);
            window.Close();
        }
        finally
        {
            Controls.ShareButton.Service = null;
        }
    }

    /// <summary>
    /// Opening a work builds only the passages on screen, not the whole work: the scroll (all 95 theses) and a long
    /// chapter of the Dordtse Leerreëls each build a handful. Building every passage at once took seconds on a phone,
    /// which froze the opening animation until the reader suddenly appeared, and again on the way back.
    /// </summary>
    [AvaloniaFact]
    public void OpeningAWorkBuildsOnlyWhatIsOnScreen()
    {
        using ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        SettingsStore store = services.GetRequiredService<SettingsStore>();
        store.Save(store.Load() with { GuideSeen = true });
        ShellViewModel shell = services.GetRequiredService<ShellViewModel>();
        Window window = Show(shell);
        shell.ShowLibraryCommand.Execute(null);
        Run(0.3);
        LibraryView library = window.GetVisualDescendants().OfType<LibraryView>().First();

        foreach (int work in new[] { 2, 4, 5 })
        {
            shell.Library.Works[work].OpenCommand.Execute(null);
            library.Opening.Skip();
            Run(0.3);
            ItemsControl list = window.GetVisualDescendants().OfType<ItemsControl>()
                .First(items => items.IsEffectivelyVisible && items.ItemsPanelRoot is VirtualizingStackPanel);
            Assert.InRange(list.GetRealizedContainers().Count(), 1, 12);

            shell.Library.BackCommand.Execute(null);
            library.Opening.Skip();
            Run(0.3);
        }
    }

    /// <summary>
    /// A book turns its pages like an e-reader: the next arrow scrolls one screenful, the label counts the pages of
    /// the whole book, at the end of a section the next arrow opens the next section at its top with the following
    /// page number, and the previous arrow at a section's start opens the previous section at its end (Jan,
    /// 24 December 2026: "very much like Kindle").
    /// </summary>
    [AvaloniaFact]
    public void BooksTurnPageByPage()
    {
        using ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        SettingsStore store = services.GetRequiredService<SettingsStore>();
        store.Save(store.Load() with { GuideSeen = true });
        ShellViewModel shell = services.GetRequiredService<ShellViewModel>();
        Window window = Show(shell);
        shell.ShowLibraryCommand.Execute(null);
        Run(0.3);
        LibraryView library = window.GetVisualDescendants().OfType<LibraryView>().First();
        ReaderViewModel dordt = shell.Library.Works[2].Reader;
        dordt.GoToSection(0);
        shell.Library.Works[2].OpenCommand.Execute(null);
        library.Opening.Skip();
        Run(0.6);

        ReaderView view = window.GetVisualDescendants().OfType<ReaderView>().First();
        ScrollViewer list = view.GetVisualDescendants().OfType<ScrollViewer>().First();
        Button next = view.GetVisualDescendants().OfType<Button>().First(b => b.Name == "NextPage");
        Button previous = view.GetVisualDescendants().OfType<Button>().First(b => b.Name == "PreviousPage");
        Assert.Equal(1, dordt.PageNumber);
        Assert.True(dordt.PageCount > dordt.Sections.Count, "The book should have more pages than sections.");
        Assert.StartsWith("Bladsy 1 van ", dordt.PagePosition, StringComparison.Ordinal);

        next.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Run(0.3);
        Assert.True(list.Offset.Y > list.Viewport.Height / 2, "One page on should scroll about a screenful.");
        Assert.Equal(2, dordt.PageNumber);

        // On to the end of the section, then over into the next one.
        int guard = 0;
        while (dordt.Index == 0 && guard++ < 200)
        {
            next.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Run(0.15);
        }

        Run(0.4);
        Assert.Equal(1, dordt.Index);
        Assert.Equal(0, list.Offset.Y);
        int firstOfSecond = dordt.PageNumber;
        Assert.True(firstOfSecond > 2);

        // Back over the edge: the first section again, at its end.
        previous.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Run(0.6);
        Assert.Equal(0, dordt.Index);
        Assert.True(list.Offset.Y > 0, "Going back a section should open it at its end.");
        Assert.Equal(firstOfSecond - 1, dordt.PageNumber);
    }

    /// <summary>
    /// A page shows whole lines only: it starts at the top of a line and the text is cut off under the last line that
    /// fits, turning on or back (Jan's screenshot of Burgon's Voorwoord, 24 December 2026, Groter and dark, where a
    /// page began and ended halfway through a line). The running head is one slim bar, so the text has the screen.
    /// </summary>
    [AvaloniaFact]
    public void APageShowsWholeLinesOnly()
    {
        using ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        SettingsStore store = services.GetRequiredService<SettingsStore>();
        store.Save(store.Load() with { GuideSeen = true });
        ShellViewModel shell = services.GetRequiredService<ShellViewModel>();
        shell.Settings.IsThemeDark = true;
        shell.Settings.IsTextLarger = true;
        Window window = Show(shell);
        shell.ShowLibraryCommand.Execute(null);
        Run(0.3);
        LibraryView library = window.GetVisualDescendants().OfType<LibraryView>().First();
        WorkTileViewModel burgon = shell.Library.Works.First(w => w.Reader.Title.StartsWith("Burgon", StringComparison.Ordinal));
        burgon.Reader.GoToSection(2);
        burgon.OpenCommand.Execute(null);
        library.Opening.Skip();
        Run(0.6);

        ReaderView view = window.GetVisualDescendants().OfType<ReaderView>().First();
        ScrollViewer list = view.GetVisualDescendants().OfType<ScrollViewer>().First();
        ItemsControl passages = view.GetVisualDescendants().OfType<ItemsControl>().First(c => c.Name == "PassageList");
        Button next = view.GetVisualDescendants().OfType<Button>().First(b => b.Name == "NextPage");
        Button previous = view.GetVisualDescendants().OfType<Button>().First(b => b.Name == "PreviousPage");
        // The list measures before the text size scales it; on the screen it is 1.3 times taller. Before the slim
        // running head the text had under half the screen.
        double shown = list.Viewport.Height * shell.Settings.TextScale;
        Assert.True(shown > window.Height * 0.62, $"The text should have most of the screen, not {shown} of {window.Height}.");

        void AssertWholeLines(string when)
        {
            double top = list.Offset.Y;
            double bottom = top + (passages.Clip?.Bounds.Height ?? list.Viewport.Height);
            foreach ((double rowTop, double rowBottom) in view.Rows())
            {
                Assert.False(rowTop < top - 0.5 && rowBottom > top + 0.5, $"{when}: a line is cut at the top ({rowTop}-{rowBottom}, page at {top}).");
                Assert.False(rowTop < bottom - 0.5 && rowBottom > bottom + 0.5, $"{when}: a line is cut at the bottom ({rowTop}-{rowBottom}, page ends {bottom}).");
            }
        }

        AssertWholeLines("first page");
        for (int page = 0; page < 4; page++)
        {
            next.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Run(0.3);
            AssertWholeLines($"after {page + 1} pages on");
        }

        Save(window, "reader-whole-lines");
        previous.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Run(0.4);
        AssertWholeLines("a page back");

        // Scrolling by hand is smooth, like a scroll (Jan's video, 26 December 2026): the text stays where the finger
        // leaves it, halfway through a line or not, and is not cut under the last line; the next page turn by the
        // buttons shows whole lines again.
        double byHand = list.Offset.Y + 37.3;
        list.Offset = new Vector(0, byHand);
        Run(0.6);
        Assert.Equal(byHand, list.Offset.Y, 1);
        Assert.Null(passages.Clip);
        next.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Run(0.3);
        AssertWholeLines("a page turn after scrolling by hand");

        // The theme and text size are saved in the shared settings file, so they are put back for the other tests
        // (left at Groter, they made SettingsTests.TextSizeWorksAtOnceAndIsSaved fail when it ran afterwards).
        shell.Settings.IsTextNormal = true;
        shell.Settings.IsThemeSystem = true;
    }

    /// <summary>
    /// The contents pane goes to any section, and to any passage of the open section, which then stands at the top;
    /// its slider goes to a page of the book.
    /// </summary>
    [AvaloniaFact]
    public void TheContentsGoToASectionAPassageOrAPage()
    {
        using ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        SettingsStore store = services.GetRequiredService<SettingsStore>();
        store.Save(store.Load() with { GuideSeen = true });
        ShellViewModel shell = services.GetRequiredService<ShellViewModel>();
        Window window = Show(shell);
        shell.ShowLibraryCommand.Execute(null);
        Run(0.3);
        LibraryView library = window.GetVisualDescendants().OfType<LibraryView>().First();
        ReaderViewModel catechism = shell.Library.Works[0].Reader;
        shell.Library.Works[0].OpenCommand.Execute(null);
        library.Opening.Skip();
        Run(0.6);

        catechism.ToggleContentsCommand.Execute(null);
        Run(0.3);
        Assert.True(catechism.IsContentsOpen);
        Save(window, "reader-contents");
        Assert.Equal(catechism.Sections.Count, catechism.Contents.Count);

        // Sondag 10 (two questions), its second question.
        catechism.Contents[9].Passages[1].OpenCommand.Execute(null);
        Run(0.6);
        Assert.False(catechism.IsContentsOpen);
        Assert.Equal(9, catechism.Index);

        // A page near the end of the book.
        catechism.ToggleContentsCommand.Execute(null);
        catechism.JumpPage = catechism.PageCount;
        catechism.GoToChosenPageCommand.Execute(null);
        Run(0.8);
        Assert.Equal(catechism.Sections.Count - 1, catechism.Index);
    }

    /// <summary>
    /// The text sizes draw the pages 1.15 and 1.3 times larger, not more. The desktop's own scaling took the text
    /// size's scaling as well, so Groter drew everything 1.69 times larger and words and buttons were cut off all over
    /// (issue #11).
    /// </summary>
    [AvaloniaFact]
    public void TheTextSizeScalesThePagesOnce()
    {
        using ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        SettingsStore store = services.GetRequiredService<SettingsStore>();
        store.Save(store.Load() with { GuideSeen = true });
        ShellViewModel shell = services.GetRequiredService<ShellViewModel>();
        try
        {
            foreach ((bool large, bool larger, double scale) in new[] { (false, false, 1.0), (true, false, 1.15), (false, true, 1.3) })
            {
                shell.Settings.IsTextNormal = !large && !larger;
                shell.Settings.IsTextLarge = large;
                shell.Settings.IsTextLarger = larger;
                Window window = Show(shell);
                shell.ShowSettingsCommand.Execute(null);
                Run(0.3);
                TextBlock heading = window.GetVisualDescendants().OfType<SettingsView>().First()
                    .GetVisualDescendants().OfType<TextBlock>().First(t => t.IsEffectivelyVisible);
                Matrix? toWindow = heading.TransformToVisual(window);
                Assert.NotNull(toWindow);
                Assert.Equal(scale, toWindow.Value.M11, 3);
                window.Close();
            }
        }
        finally
        {
            shell.Settings.IsTextNormal = true;
        }
    }

    /// <summary>
    /// Turning to the next section of a book starts that section at its top. Before, the list kept the scroll
    /// position of the section just read, so the next one opened at its bottom (tester's report, 24 December 2026).
    /// </summary>
    [AvaloniaFact]
    public void TheNextSectionStartsAtTheTop()
    {
        using ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        SettingsStore store = services.GetRequiredService<SettingsStore>();
        store.Save(store.Load() with { GuideSeen = true });
        ShellViewModel shell = services.GetRequiredService<ShellViewModel>();
        Window window = Show(shell);
        shell.ShowLibraryCommand.Execute(null);
        Run(0.3);
        LibraryView library = window.GetVisualDescendants().OfType<LibraryView>().First();
        shell.Library.Works[2].OpenCommand.Execute(null);
        library.Opening.Skip();
        Run(0.5);

        ScrollViewer list = window.GetVisualDescendants().OfType<ReaderView>().First()
            .GetVisualDescendants().OfType<ScrollViewer>().First();
        list.Offset = new Vector(0, list.Extent.Height);
        Run(0.3);
        Assert.True(list.Offset.Y > 100, "The section could not be scrolled down for the test.");

        shell.Library.Works[2].Reader.NextCommand.Execute(null);
        Run(0.5);
        Assert.Equal(0, list.Offset.Y);
    }

    /// <summary>
    /// At the largest text size (Groter) the pages are laid out narrower, so everything must still wrap and fit: the
    /// shelf's cover titles, a scroll's passage heading beside its icons, the size choices and the buttons in
    /// Instellings. Each was cut off or squeezed before (tester's report, 23 December 2026).
    /// </summary>
    [AvaloniaFact]
    public void EveryScreenFitsAtTheLargestTextSize()
    {
        using ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        SettingsStore store = services.GetRequiredService<SettingsStore>();
        store.Save(store.Load() with { GuideSeen = true });
        ShellViewModel shell = services.GetRequiredService<ShellViewModel>();
        shell.Settings.IsTextLarger = true;
        // The text size is saved in the shared settings file, so it is put back afterwards for the other tests.
        try
        {
            Window window = Show(shell);

            shell.ShowLibraryCommand.Execute(null);
            Run(0.3);
            Save(window, "groter-library");
            shell.Library.Works[7].OpenCommand.Execute(null);
            window.GetVisualDescendants().OfType<LibraryView>().First().Opening.Skip();
            Run(0.5);
            Save(window, "groter-scroll");

            // The passage heading keeps its whole word on one line; the buttons go to the next line instead.
            TextBlock heading = window.GetVisualDescendants().OfType<TextBlock>()
                .First(text => text.Classes.Contains("scroll-label") && text.Text == "Agtergrond");
            Assert.Single(heading.TextLayout.TextLines);
            shell.Library.BackCommand.Execute(null);
            window.GetVisualDescendants().OfType<LibraryView>().First().Opening.Skip();
            Run(0.3);
            shell.Library.OpenCreditsCommand.Execute(null);
            Run(0.3);
            Save(window, "groter-credits");
            shell.Library.BackCommand.Execute(null);

            shell.ShowSettingsCommand.Execute(null);
            Run(0.3);
            Save(window, "groter-settings");
            ScrollViewer scroller = window.GetVisualDescendants().OfType<SettingsView>().First()
                .GetVisualDescendants().OfType<ScrollViewer>().First();
            scroller.Offset = new Vector(0, scroller.Extent.Height);
            Run(0.3);
            Save(window, "groter-settings-end");

            // No button's words run past its edge: they wrap inside it.
            foreach (Button button in window.GetVisualDescendants().OfType<SettingsView>().First()
                .GetVisualDescendants().OfType<Button>().Where(button => button.IsEffectivelyVisible))
            {
                foreach (TextBlock text in button.GetVisualDescendants().OfType<TextBlock>())
                {
                    Point? right = text.TranslatePoint(new Point(text.Bounds.Width, 0), button);
                    Assert.True(right is { } edge && edge.X <= button.Bounds.Width + 0.5,
                        $"'{text.Text}' runs past its button.");
                }
            }

            window.Close();

            // A narrower phone at the same size: one book to a shelf.
            Window narrow = Show(shell, 340, PhoneHeight);
            shell.ShowLibraryCommand.Execute(null);
            Run(0.3);
            Save(narrow, "groter-library-narrow");
            shell.ShowSettingsCommand.Execute(null);
            Run(0.3);
            Save(narrow, "groter-settings-narrow");
            narrow.Close();

            // A phone whose own display size is also set large (about 340 points wide, narrower than the phone this was
            // reported on): no word in an Instellings button is broken in the middle, and the buttons under a card stay
            // on the card.
            Window tight = Show(shell, 340, PhoneHeight);
            shell.ShowSettingsCommand.Execute(null);
            Run(0.3);
            Save(tight, "groter-settings-tight");
            foreach (Button button in tight.GetVisualDescendants().OfType<SettingsView>().First()
                .GetVisualDescendants().OfType<Button>().Where(button => button.IsEffectivelyVisible))
            {
                foreach (TextBlock text in button.GetVisualDescendants().OfType<TextBlock>())
                {
                    AssertNoWordIsBroken(text);
                }
            }

            shell.ShowFeedCommand.Execute(null);
            Run(0.5);
            Save(tight, "groter-feed-tight");
            foreach (WrapPanel actions in tight.GetVisualDescendants().OfType<WrapPanel>()
                .Where(panel => panel.Classes.Contains("actions") && panel.IsEffectivelyVisible))
            {
                foreach (Control button in actions.Children.Where(child => child.IsVisible))
                {
                    Point? right = button.TranslatePoint(new Point(button.Bounds.Width, 0), actions);
                    Assert.True(right is { } edge && edge.X <= actions.Bounds.Width + 0.5, "A card button runs off its card.");
                }
            }

            tight.Close();
        }
        finally
        {
            shell.Settings.IsTextNormal = true;
        }
    }

    /// <summary>
    /// Check that a text block only breaks its lines between words (or after a hyphen).
    /// </summary>
    /// <param name="text">The text block, already laid out.</param>
    private static void AssertNoWordIsBroken(TextBlock text)
    {
        string words = text.Text ?? string.Empty;
        foreach (Avalonia.Media.TextFormatting.TextLine line in text.TextLayout.TextLines.SkipLast(1))
        {
            int end = line.FirstTextSourceIndex + line.Length;
            bool atSpace = end > 0 && end <= words.Length && (char.IsWhiteSpace(words[end - 1]) || words[end - 1] == '-');
            Assert.True(atSpace, $"'{words}' is broken inside a word.");
        }
    }

    /// <summary>
    /// Show the shell in a phone-sized window.
    /// </summary>
    /// <param name="shell">The shell.</param>
    /// <returns>The window.</returns>
    private static Window Show(ShellViewModel shell)
    {
        return Show(shell, PhoneWidth, PhoneHeight);
    }

    /// <summary>
    /// Show the shell in a window of the given size.
    /// </summary>
    /// <param name="shell">The shell.</param>
    /// <param name="width">The window's width in device-independent pixels.</param>
    /// <param name="height">The window's height in device-independent pixels.</param>
    /// <returns>The window.</returns>
    internal static Window Show(ShellViewModel shell, double width, double height)
    {
        Window window = new()
        {
            Width = width,
            Height = height,
            Content = new ShellView { DataContext = shell },
        };
        window.Show();
        return window;
    }

    /// <summary>
    /// Let the app run for a while: timers, animations and awaited delays all move on, and frames are drawn.
    /// </summary>
    /// <param name="seconds">How long to run, in seconds of real time.</param>
    internal static void Run(double seconds)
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
    internal static void Save(Window window, string name)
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

    /// <summary>
    /// A share service that only records what it was given.
    /// </summary>
    /// <summary>
    /// In the Athanasian Creed the verses have no Deel button each: the part's first passage carries one, which opens
    /// a picker; the ticked verses go out together on one letter headed with their range (tester's request,
    /// 24 December 2026). The other creeds keep their own Deel buttons.
    /// </summary>
    [AvaloniaFact]
    public void TheAthanasianVersesAreSharedTogether()
    {
        using ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        SettingsStore store = services.GetRequiredService<SettingsStore>();
        store.Save(store.Load() with { GuideSeen = true });
        ShellViewModel shell = services.GetRequiredService<ShellViewModel>();
        RecordingShareService sharer = new();
        Controls.ShareButton.Service = sharer;
        try
        {
            Window window = Show(shell);
            shell.ShowLibraryCommand.Execute(null);
            Run(0.3);
            LibraryView library = window.GetVisualDescendants().OfType<LibraryView>().First();
            WorkTileViewModel creeds = shell.Library.Works[1];
            creeds.OpenCommand.Execute(null);
            library.Opening.Skip();
            Run(0.3);

            IReadOnlyList<PassageViewModel> all = creeds.Reader.AllPassages;
            List<PassageViewModel> athanasius = [.. all.Where(passage => passage.Section == "Geloofsbelydenis van Athanasius")];
            Assert.All(all.Where(passage => passage.Section != "Geloofsbelydenis van Athanasius"), passage => Assert.True(passage.CanShareAlone));
            Assert.All(athanasius, passage => Assert.False(passage.CanShareAlone));
            Assert.True(athanasius[0].CanShareVerses);
            Assert.All(athanasius.Skip(1), passage => Assert.False(passage.CanShareVerses));

            athanasius[0].ShareVersesCommand!.Execute(null);
            Run(0.3);
            VersePickerViewModel picker = creeds.Reader.VersePicker!;
            Assert.False(picker.HasChoice);
            picker.Choices.Single(choice => choice.Label == "Athanasius, vers 3").IsChosen = true;
            picker.Choices.Single(choice => choice.Label == "Athanasius, vers 4").IsChosen = true;
            picker.Choices.Single(choice => choice.Label == "Athanasius, vers 5").IsChosen = true;
            Run(0.3);
            Save(window, "scroll-verse-picker");
            Assert.Equal("Athanasius, verse 3–5", picker.Letter!.Label);

            Controls.ShareButton deel = window.GetVisualDescendants().OfType<Controls.ShareButton>()
                .Single(button => button.IsEffectivelyVisible && button.Letter == picker.Letter);
            Point centre = deel.TranslatePoint(new Point(deel.Bounds.Width / 2, deel.Bounds.Height / 2), window)!.Value;
            window.MouseDown(centre, MouseButton.Left);
            window.MouseUp(centre, MouseButton.Left);
            Run(0.5);
            Assert.StartsWith("*Athanasius, verse 3–5*\nDie Drie Geloofsbelydenisse", sharer.Text, StringComparison.Ordinal);
            string? folder = Environment.GetEnvironmentVariable("BEREA_SCREENSHOTS");
            if (!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
                File.Copy(sharer.PicturePath!, Path.Combine(folder, "shared-verses.png"), overwrite: true);
            }

            picker.CloseCommand.Execute(null);
            Assert.False(creeds.Reader.IsVersePickerOpen);
            window.Close();
        }
        finally
        {
            Controls.ShareButton.Service = null;
        }
    }

    private sealed class RecordingShareService : IShareService
    {
        /// <inheritdoc />
        public string PictureFolder { get; } = Path.Combine(Path.GetTempPath(), "berea-share-test-" + Guid.NewGuid().ToString("N"));

        /// <summary>Gets the text it was given.</summary>
        public string? Text { get; private set; }

        /// <summary>Gets the picture it was given.</summary>
        public string? PicturePath { get; private set; }

        /// <inheritdoc />
        public Task<bool> ShareAsync(string text, string picturePath)
        {
            Text = text;
            PicturePath = picturePath;
            return Task.FromResult(true);
        }

        /// <summary>
        /// Record the words, as if the share menu opened.
        /// </summary>
        /// <param name="text">The words.</param>
        /// <returns>True.</returns>
        public Task<bool> ShareTextAsync(string text)
        {
            Text = text;
            PicturePath = null;
            return Task.FromResult(true);
        }
    }
}
