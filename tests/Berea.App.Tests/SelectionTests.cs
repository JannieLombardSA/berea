// SELECTION TESTS: choosing sentences with a long press, the marks they get, the bar that copies or shares them with
// their source, and the guide steps that explain it (offered after an update, "Wys my hoe"). With BEREA_SCREENSHOTS
// set, pictures of the marks in each theme and text size, and of the shared card and letter, are saved there.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using Berea.App.Controls;
using Berea.App.Feed;
using Berea.App.Resources;
using Berea.App.Services;
using Berea.App.ViewModels;
using Berea.App.Views;
using Berea.Core.Platform;
using Berea.Core.Settings;
using Berea.Core.Text;
using Microsoft.Extensions.DependencyInjection;

namespace Berea.App.Tests;

/// <summary>
/// Tests for choosing sentences and passing them on.
/// </summary>
public sealed class SelectionTests
{
    /// <summary>A paragraph of three sentences.</summary>
    private const string Paragraph = "Een sin hier. Twee sinne daar. Drie sinne oral.";

    /// <summary>
    /// Sentences are chosen and let go one at a time; the words keep the paragraph's order, with " … " where a
    /// sentence between them was left out; the shared text names the source and Waterpoort.
    /// </summary>
    [Fact]
    public void ChosenSentencesKeepTheirOrderAndMarkGaps()
    {
        TextSelection selection = new();
        object passage = new();

        selection.Toggle(passage, Paragraph, "Werk, Afdeling · Artikel 1", null, Paragraph.IndexOf("Drie", StringComparison.Ordinal));
        selection.Toggle(passage, Paragraph, "Werk, Afdeling · Artikel 1", null, 2);
        Assert.True(selection.HasSelection);
        Assert.Equal("Een sin hier. … Drie sinne oral.", selection.Text);

        selection.Toggle(passage, Paragraph, "Werk, Afdeling · Artikel 1", null, Paragraph.IndexOf("Twee", StringComparison.Ordinal));
        Assert.Equal("Een sin hier. Twee sinne daar. Drie sinne oral.", selection.Text);
        Assert.Equal(
            "“Een sin hier. Twee sinne daar. Drie sinne oral.”\n\n_Werk, Afdeling · Artikel 1_\n\n" + Strings.Share_Attribution,
            selection.ShareText);
        Assert.Equal(3, selection.ChosenIn(passage, Paragraph).Count);
        Assert.Empty(selection.ChosenIn(new object(), Paragraph));

        selection.Clear();
        Assert.False(selection.HasSelection);
        Assert.Null(selection.Owner);
    }

    /// <summary>
    /// A sentence in another passage starts a new choice there, so shared words always come from one place; letting
    /// the last sentence go ends the choice.
    /// </summary>
    [Fact]
    public void AnotherPassageStartsANewChoice()
    {
        TextSelection selection = new();
        object first = new();
        object second = new();
        selection.Toggle(first, Paragraph, "Een", null, 0);
        selection.Toggle(second, "Ander teks. Nog teks.", "Twee", null, 0);

        Assert.Same(second, selection.Owner);
        Assert.Equal("Ander teks.", selection.Text);
        Assert.Equal("Twee", selection.Source);

        selection.Toggle(second, "Ander teks. Nog teks.", "Twee", null, 0);
        Assert.False(selection.HasSelection);
        Assert.Null(selection.Owner);
    }

    /// <summary>
    /// In a book, a long press on a sentence chooses it, marks it and raises the bar; a tap adds another; Deel kaart
    /// shares a card of the chosen words with their source; a tap beside the text lets everything go. The marks are
    /// drawn in both themes and at the largest text size.
    /// </summary>
    [AvaloniaFact]
    public void ALongPressInABookChoosesAndSharesSentences()
    {
        using ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        SettingsStore store = services.GetRequiredService<SettingsStore>();
        store.Save(store.Load() with { GuideSeen = true });
        ShellViewModel shell = services.GetRequiredService<ShellViewModel>();
        RecordingShareService sharer = new();
        ShareButton.Service = sharer;
        try
        {
            Window window = ScreenTests.Show(shell, 412, 892);
            WorkTileViewModel calvin = OpenWork(shell, window, "calvyn");
            InitialTextBlock text = FirstSelectableText(window);
            IReadOnlyList<SentenceSpan> sentences = Sentences.Split(text.Paragraph!);
            Assert.True(sentences.Count >= 2, "Calvin's first section has more than one sentence.");

            // A long press: down, held past the delay, up.
            Point first = text.TranslatePoint(text.PointOf(sentences[0].Start + 3), window)!.Value;
            window.MouseDown(first, MouseButton.Left);
            ScreenTests.Run(InitialTextBlock.HoldDelay.TotalSeconds + 0.3);
            window.MouseUp(first, MouseButton.Left);
            ScreenTests.Run(0.2);
            Assert.True(shell.Selection.HasSelection);
            Assert.Contains(calvin.Reader.Title, shell.Selection.Source, StringComparison.Ordinal);
            Border bar = window.GetVisualDescendants().OfType<Border>().Single(border => border.Name == "SelectionBar");
            Assert.True(bar.IsEffectivelyVisible);

            // A tap on the next sentence adds it.
            Point second = text.TranslatePoint(text.PointOf(sentences[1].Start + 3), window)!.Value;
            window.MouseDown(second, MouseButton.Left);
            window.MouseUp(second, MouseButton.Left);
            ScreenTests.Run(0.2);
            Assert.Equal(2, shell.Selection.ChosenIn(text.SelectionOwner, text.Paragraph).Count);
            ScreenTests.Save(window, "select-book-light");

            shell.Settings.IsThemeDark = true;
            ScreenTests.Run(0.3);
            ScreenTests.Save(window, "select-book-dark");
            shell.Settings.IsTextLarger = true;
            ScreenTests.Run(0.3);
            ScreenTests.Save(window, "select-book-groter");
            shell.Settings.IsTextNormal = true;
            shell.Settings.IsThemeSystem = true;
            ScreenTests.Run(0.3);

            // Deel kaart: a card of the chosen words, the words and source going with it.
            Button card = window.GetVisualDescendants().OfType<Button>().Single(button => button.Name == "ShareChosenCard");
            card.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            ScreenTests.Run(0.5);
            Assert.NotNull(sharer.PicturePath);
            Assert.StartsWith("“", sharer.Text, StringComparison.Ordinal);
            Assert.Contains(shell.Selection.Source, sharer.Text, StringComparison.Ordinal);
            using (Bitmap picture = new(sharer.PicturePath!))
            {
                Assert.Equal(1050, picture.PixelSize.Width);
            }

            Keep(sharer.PicturePath!, "shared-chosen-card.png");

            // Deel teks: the same words without a picture.
            Button words = window.GetVisualDescendants().OfType<Button>().Single(button => button.Name == "ShareChosenText");
            words.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            ScreenTests.Run(0.2);
            Assert.Null(sharer.PicturePath);
            Assert.Equal(shell.Selection.ShareText, sharer.Text);

            // A tap beside the text (on the running head) lets the choice go.
            TextBlock head = window.GetVisualDescendants().OfType<TextBlock>()
                .First(block => block.Classes.Contains("running") && block.IsEffectivelyVisible);
            Point beside = head.TranslatePoint(new Point(4, head.Bounds.Height / 2), window)!.Value;
            window.MouseDown(beside, MouseButton.Left);
            window.MouseUp(beside, MouseButton.Left);
            ScreenTests.Run(0.2);
            Assert.False(shell.Selection.HasSelection);
            Assert.False(bar.IsEffectivelyVisible);
            window.Close();
        }
        finally
        {
            ShareButton.Service = null;
        }
    }

    /// <summary>
    /// A scroll's chosen sentence is shared as a letter carrying only those words; the phone's back lets the choice
    /// go before it leaves the scroll.
    /// </summary>
    [AvaloniaFact]
    public void AScrollSharesChosenWordsAsALetter()
    {
        using ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        SettingsStore store = services.GetRequiredService<SettingsStore>();
        store.Save(store.Load() with { GuideSeen = true });
        ShellViewModel shell = services.GetRequiredService<ShellViewModel>();
        RecordingShareService sharer = new();
        ShareButton.Service = sharer;
        try
        {
            Window window = ScreenTests.Show(shell, 412, 892);
            OpenWork(shell, window, "luther");
            InitialTextBlock text = FirstSelectableText(window);
            Assert.True(text.ToggleAt(text.PointOf(2)));
            ScreenTests.Run(0.3);
            Assert.NotNull(shell.Selection.Letter);
            ScreenTests.Save(window, "select-scroll");

            Button card = window.GetVisualDescendants().OfType<Button>().Single(button => button.Name == "ShareChosenCard");
            card.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            ScreenTests.Run(0.5);
            Assert.NotNull(sharer.PicturePath);
            Assert.StartsWith("“", sharer.Text, StringComparison.Ordinal);
            Keep(sharer.PicturePath!, "shared-chosen-letter.png");

            Assert.True(shell.GoBack());
            Assert.False(shell.Selection.HasSelection);
            Assert.False(shell.Library.IsHome);
            window.Close();
        }
        finally
        {
            ShareButton.Service = null;
        }
    }

    /// <summary>
    /// A book's contents menu stands in the top right corner, on the way back's row; a scroll has none.
    /// </summary>
    [AvaloniaFact]
    public void TheBookMenuStandsTopRight()
    {
        using ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        SettingsStore store = services.GetRequiredService<SettingsStore>();
        store.Save(store.Load() with { GuideSeen = true });
        ShellViewModel shell = services.GetRequiredService<ShellViewModel>();
        Window window = ScreenTests.Show(shell, 412, 892);
        OpenWork(shell, window, "calvyn");

        Button menu = window.GetVisualDescendants().OfType<Button>().Single(button => button.Classes.Contains("book-menu"));
        Button back = window.GetVisualDescendants().OfType<Button>().First(button => button.Classes.Contains("back") && button.IsEffectivelyVisible);
        Point menuAt = menu.TranslatePoint(default, window)!.Value;
        Point backAt = back.TranslatePoint(default, window)!.Value;
        Assert.True(menu.IsEffectivelyVisible);
        Assert.True(menuAt.X > window.Bounds.Width * 0.7, "The menu stands at the right.");
        Assert.True(Math.Abs((menuAt.Y + (menu.Bounds.Height / 2)) - (backAt.Y + (back.Bounds.Height / 2))) < 12,
            "The menu is level with the way back.");
        Point middle = new(menuAt.X + (menu.Bounds.Width / 2), menuAt.Y + (menu.Bounds.Height / 2));
        window.MouseDown(middle, MouseButton.Left);
        window.MouseUp(middle, MouseButton.Left);
        ScreenTests.Run(0.2);
        Assert.True(shell.Library.OpenBook!.IsContentsOpen);
        shell.Library.OpenBook.ToggleContentsCommand.Execute(null);
        ScreenTests.Save(window, "reader-menu-top-right");

        shell.Library.BackCommand.Execute(null);
        OpenWork(shell, window, "luther");
        Assert.False(menu.IsEffectivelyVisible);
        window.Close();
    }

    /// <summary>
    /// After an update that brought guide steps, the pop-up offers "Wys my hoe", which shows only the new steps; a
    /// new installation and Instellings show every step.
    /// </summary>
    /// <returns>A task that finishes when the test is done.</returns>
    [AvaloniaFact]
    public async Task AfterAnUpdateTheNewStepsAreOfferedAsync()
    {
        using ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        GuideFile guide = services.GetRequiredService<GuideFile>();
        int newest = guide.Steps.Max(step => step.Since);
        SettingsStore store = services.GetRequiredService<SettingsStore>();
        store.Save(store.Load() with { GuideSeen = true, NotesSeen = newest - 1 });
        ShellViewModel shell = services.GetRequiredService<ShellViewModel>();
        shell.StartRetryWaits = [];

        Window window = ScreenTests.Show(shell, 412, 892);
        await shell.StartAsync();

        Assert.Equal(Strings.Notes_Title, shell.NoticeTitle);
        Assert.Equal(Strings.Notes_ShowMe, shell.NoticeActionLabel);
        ScreenTests.Run(0.3);
        ScreenTests.Save(window, "notes-show-me");
        shell.NoticeActCommand.Execute(null);
        GuideViewModel steps = Assert.IsType<GuideViewModel>(shell.Guide);
        int count = guide.Steps.Count(step => step.Since == newest);
        Assert.EndsWith(count.ToString(System.Globalization.CultureInfo.InvariantCulture), steps.Position, StringComparison.Ordinal);
        Assert.Equal(Words.Get(guide.Steps.First(step => step.Since == newest).Words + "_Title"), steps.Title);
        for (int step = 1; step <= count; step++)
        {
            ScreenTests.Run(0.3);
            ScreenTests.Save(window, $"guide-new-{step}");
            steps.NextCommand.Execute(null);
        }

        Assert.Null(shell.Guide);
        window.Close();

        Assert.EndsWith(guide.Steps.Count.ToString(System.Globalization.CultureInfo.InvariantCulture), new GuideViewModel(guide).Position, StringComparison.Ordinal);
        Assert.False(GuideViewModel.HasStepsNewerThan(guide, newest));
    }

    /// <summary>
    /// Every guide step has its icon, its title and text in both languages, and a "since" no newer than the newest
    /// update note, so a step can never wait for a note that does not exist.
    /// </summary>
    [AvaloniaFact]
    public void EveryGuideStepIsComplete()
    {
        using ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        GuideFile guide = services.GetRequiredService<GuideFile>();
        NotesFile notes = services.GetRequiredService<NotesFile>();
        int newestNote = notes.Notes.Max(note => note.Id);
        foreach (GuideStepSource step in guide.Steps)
        {
            Assert.True(Application.Current!.TryGetResource(step.Icon, null, out _), step.Icon);
            Assert.True(step.Since <= newestNote, step.Words);
            foreach (string culture in new[] { "af", "en" })
            {
                System.Globalization.CultureInfo language = new(culture);
                Assert.False(string.IsNullOrWhiteSpace(Strings.ResourceManager.GetString(step.Words + "_Title", language)), step.Words);
                Assert.False(string.IsNullOrWhiteSpace(Strings.ResourceManager.GetString(step.Words + "_Text", language)), step.Words);
            }
        }
    }

    /// <summary>
    /// Open a work from the shelf and wait for it to show.
    /// </summary>
    /// <param name="shell">The shell.</param>
    /// <param name="window">Its window.</param>
    /// <param name="pack">The start of the work's pack name, e.g. "calvyn".</param>
    /// <returns>The work's tile.</returns>
    private static WorkTileViewModel OpenWork(ShellViewModel shell, Window window, string pack)
    {
        shell.ShowLibraryCommand.Execute(null);
        ScreenTests.Run(0.3);
        LibraryView library = window.GetVisualDescendants().OfType<LibraryView>().First();
        WorkTileViewModel work = shell.Library.Works.First(tile => tile.Look.PackId.StartsWith(pack, StringComparison.Ordinal));

        // From its first page, so the reader does not ask whether to go on where another test left it.
        work.Reader.GoToSection(0);
        work.OpenCommand.Execute(null);
        library.Opening.Skip();
        ScreenTests.Run(0.5);
        return work;
    }

    /// <summary>
    /// The first paragraph on screen that can be chosen from.
    /// </summary>
    /// <param name="window">The window.</param>
    /// <returns>The paragraph's control.</returns>
    private static InitialTextBlock FirstSelectableText(Window window) =>
        window.GetVisualDescendants().OfType<InitialTextBlock>()
            .First(text => text.IsSelectable && text.IsEffectivelyVisible && text.Bounds.Height > 0);

    /// <summary>
    /// Keep a shared picture with the screenshots, when they are asked for.
    /// </summary>
    /// <param name="path">The picture.</param>
    /// <param name="name">Its name among the screenshots.</param>
    private static void Keep(string path, string name)
    {
        string? folder = Environment.GetEnvironmentVariable("BEREA_SCREENSHOTS");
        if (!string.IsNullOrEmpty(folder))
        {
            Directory.CreateDirectory(folder);
            File.Copy(path, Path.Combine(folder, name), overwrite: true);
        }
    }

    /// <summary>
    /// A share service that only records what it was given.
    /// </summary>
    private sealed class RecordingShareService : IShareService
    {
        /// <inheritdoc />
        public string PictureFolder { get; } = Path.Combine(Path.GetTempPath(), "waterpoort-select-test-" + Guid.NewGuid().ToString("N"));

        /// <summary>Gets the text it was given.</summary>
        public string? Text { get; private set; }

        /// <summary>Gets the picture it was given; null when only words were shared.</summary>
        public string? PicturePath { get; private set; }

        /// <inheritdoc />
        public Task<bool> ShareAsync(string text, string picturePath)
        {
            Text = text;
            PicturePath = picturePath;
            return Task.FromResult(true);
        }

        /// <inheritdoc />
        public Task<bool> ShareTextAsync(string text)
        {
            Text = text;
            PicturePath = null;
            return Task.FromResult(true);
        }
    }
}
