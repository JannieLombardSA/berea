// DISPLAY CHECK TESTS: the problems found when every screen was drawn at four window sizes, both themes and the three
// text sizes before the first beta (24 December 2026). Each test holds one of them fixed: books and planks clear of a
// tablet's edge, a scroll that leaves room to read on a low window, readable buttons on the dark verse picker, a check
// step without formatting marks, an example and words that are not cut off, no empty gap in Instellings, Bible
// references that stay whole, option marks instead of a drop-down list, and long titles that wrap in the reader.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.VisualTree;
using Berea.App.Controls;
using Berea.App.Resources;
using Berea.App.ViewModels;
using Berea.App.Views;
using Berea.Core.Feedback;
using Berea.Core.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace Berea.App.Tests;

/// <summary>
/// Tests for the layout problems found in the display check before the beta.
/// </summary>
public sealed class DisplayCheckTests
{
    /// <summary>A phone's width, as in the screen tests.</summary>
    private const double PhoneWidth = 412;

    /// <summary>A phone's height, as in the screen tests.</summary>
    private const double PhoneHeight = 892;

    /// <summary>
    /// On an upright tablet the shelf's books keep clear of the screen's right edge, and a shelf's last, shorter row
    /// stands in the middle like the others.
    /// </summary>
    [AvaloniaFact]
    public void TheShelvesKeepClearOfATabletsEdge()
    {
        using ServiceProvider services = Start(out ShellViewModel shell);
        Window window = ScreenTests.Show(shell, 800, 1280);
        shell.ShowLibraryCommand.Execute(null);
        ScreenTests.Run(0.3);

        WrapPanel shelf = window.GetVisualDescendants().OfType<WrapPanel>().First(panel => panel.Classes.Contains("shelf"));
        List<Button> books = [.. shelf.GetVisualDescendants().OfType<Button>().Where(button => button.Classes.Contains("book"))];
        Assert.NotEmpty(books);
        foreach (Button book in books)
        {
            Point? right = book.TranslatePoint(new Point(book.Bounds.Width, 0), window);
            Assert.True(right is { } edge && edge.X <= window.Bounds.Width - 12 + 0.5, "A book reaches the edge of the screen.");
        }

        // The last row: as much room to its left as to its right.
        List<Rect> places = [.. books.Select(book => new Rect(book.TranslatePoint(default, shelf)!.Value, book.Bounds.Size))];
        double lastTop = places.Max(place => place.Y);
        List<Rect> lastRow = [.. places.Where(place => Math.Abs(place.Y - lastTop) < 1)];
        double left = lastRow.Min(place => place.X);
        double rightGap = shelf.Bounds.Width - lastRow.Max(place => place.Right);
        Assert.InRange(left - rightGap, -1, 1);
        window.Close();
    }

    /// <summary>
    /// On a wide, low window (a tablet on its side, a computer) the scroll is drawn narrower, so its two rolls take
    /// less than half its height and the paper between them has room for the writing. On a phone it still fills the
    /// width.
    /// </summary>
    [AvaloniaFact]
    public void AScrollLeavesRoomToReadOnALowWindow()
    {
        using ServiceProvider services = Start(out ShellViewModel shell);
        foreach ((double width, double height) in new[] { (1280.0, 800.0), (PhoneWidth, PhoneHeight) })
        {
            Window window = ScreenTests.Show(shell, width, height);
            shell.ShowLibraryCommand.Execute(null);
            ScreenTests.Run(0.3);
            shell.Library.Works[1].OpenCommand.Execute(null);
            window.GetVisualDescendants().OfType<LibraryView>().First().Opening.Skip();
            ScreenTests.Run(0.5);

            ScrollReaderView reader = window.GetVisualDescendants().OfType<ScrollReaderView>().First(view => view.IsEffectivelyVisible);
            Grid scroll = reader.FindControl<Grid>("Scroll")!;
            double rolls = scroll.RowDefinitions[0].ActualHeight + scroll.RowDefinitions[2].ActualHeight;
            Assert.True(rolls <= (scroll.Bounds.Height * ScrollReaderView.MaxRollShare) + 2, $"The rolls take {rolls:0} of {scroll.Bounds.Height:0} at {width}.");
            if (width < ScrollReaderView.MaxScrollWidth)
            {
                Assert.InRange(scroll.Bounds.Width, reader.Bounds.Width - 1, reader.Bounds.Width + 1);
            }

            shell.Library.BackCommand.Execute(null);
            window.GetVisualDescendants().OfType<LibraryView>().First().Opening.Skip();
            ScreenTests.Run(0.3);
            window.Close();
        }
    }

    /// <summary>
    /// In the dark theme the verse picker's buttons (Maak toe, Almal, Geen) are in the theme's red, which reads on the
    /// dark card, not in the paper's dark red ink.
    /// </summary>
    [AvaloniaFact]
    public void TheVersePickersButtonsReadInTheDarkTheme()
    {
        using ServiceProvider services = Start(out ShellViewModel shell);
        shell.Settings.IsThemeDark = true;
        try
        {
            Window window = ScreenTests.Show(shell, PhoneWidth, PhoneHeight);
            shell.ShowLibraryCommand.Execute(null);
            ScreenTests.Run(0.3);
            WorkTileViewModel creeds = shell.Library.Works[1];
            creeds.OpenCommand.Execute(null);
            window.GetVisualDescendants().OfType<LibraryView>().First().Opening.Skip();
            ScreenTests.Run(0.3);
            creeds.Reader.AllPassages.First(passage => passage.CanShareVerses).ShareVersesCommand!.Execute(null);
            ScreenTests.Run(0.3);

            CardFrame picker = window.GetVisualDescendants().OfType<CardFrame>().First(card => card.Classes.Contains("contents") && card.IsEffectivelyVisible);
            Assert.True(window.TryFindResource("RedBrush", window.ActualThemeVariant, out object? found));
            Color themeRed = ((ISolidColorBrush)found!).Color;
            List<Button> links = [.. picker.GetVisualDescendants().OfType<Button>().Where(button => button.Classes.Contains("link") && button.Content is string)];
            Assert.Equal(3, links.Count);
            Assert.All(links, button => Assert.Equal(themeRed, ((ISolidColorBrush)button.Foreground!).Color));
            window.Close();
        }
        finally
        {
            shell.Settings.IsThemeSystem = true;
        }
    }

    /// <summary>
    /// The check step shows the headings as plain words with a colon ("Waar:"), not GitHub's formatting marks
    /// ("### Waar"); what is sent keeps them.
    /// </summary>
    [AvaloniaFact]
    public void TheCheckStepShowsNoFormattingMarks()
    {
        using ServiceProvider services = Start(out ShellViewModel shell);
        shell.Settings.OpenFeedbackCommand.Execute(FeedbackKind.Problem);
        FeedbackViewModel form = Assert.IsType<FeedbackViewModel>(shell.CurrentPage);
        form.AreaIndex = 3;
        form.Text = "Wys meer wys die antwoord twee keer.";
        form.NextCommand.Execute(null);

        Assert.DoesNotContain("###", form.Preview, StringComparison.Ordinal);
        Assert.Contains(Strings.Report_HeadingWhere + ":\n" + form.Areas[3], form.Preview, StringComparison.Ordinal);
        Assert.Contains("### " + Strings.Report_HeadingWhere, form.Message!.Body, StringComparison.Ordinal);
    }

    /// <summary>
    /// How often a problem happens is chosen with round option marks, like the area: no drop-down list, whose pop-up
    /// opened unstyled over the help text.
    /// </summary>
    [AvaloniaFact]
    public void HowOftenIsChosenWithOptionMarks()
    {
        using ServiceProvider services = Start(out ShellViewModel shell);
        Window window = ScreenTests.Show(shell, PhoneWidth, PhoneHeight);
        shell.Settings.OpenFeedbackCommand.Execute(FeedbackKind.Problem);
        FeedbackViewModel form = Assert.IsType<FeedbackViewModel>(shell.CurrentPage);
        ScreenTests.Run(0.3);

        FeedbackView view = window.GetVisualDescendants().OfType<FeedbackView>().First();
        Assert.Empty(view.GetVisualDescendants().OfType<ComboBox>());
        ListBox often = view.GetVisualDescendants().OfType<ListBox>().First(list => ReferenceEquals(list.ItemsSource, form.Frequencies));
        often.SelectedIndex = 2;
        Assert.Equal(2, form.FrequencyIndex);
        Assert.Equal(form.Frequencies.Count, often.GetVisualDescendants().OfType<RadioButton>().Count());
        window.Close();
    }

    /// <summary>
    /// The example in the empty name box of a suggestion is read whole on a narrow phone: it wraps instead of being
    /// cut off at the box's edge.
    /// </summary>
    [AvaloniaFact]
    public void TheSuggestionsExampleIsReadWhole()
    {
        using ServiceProvider services = Start(out ShellViewModel shell);
        Window window = ScreenTests.Show(shell, 340, 740);
        shell.Settings.OpenFeedbackCommand.Execute(FeedbackKind.Suggestion);
        ScreenTests.Run(0.3);

        TextBox box = window.GetVisualDescendants().OfType<TextBox>().First(field => field.PlaceholderText == Strings.Suggest_TitleHint);
        TextBlock hint = box.GetVisualDescendants().OfType<TextBlock>().First(text => text.Text == Strings.Suggest_TitleHint);
        Assert.False(hint.TextLayout.TextLines.Any(line => line.HasCollapsed), "The example ends in '…'.");
        Point? right = hint.TranslatePoint(new Point(hint.Bounds.Width, 0), box);
        Assert.True(right is { } edge && edge.X <= box.Bounds.Width + 0.5, "The example runs past its box.");
        window.Close();
    }

    /// <summary>
    /// At Groter on a narrow phone, a main button's words and an option's words wrap inside their control rather than
    /// losing their last letters (the end card's "Lees Sondag … in die Biblioteek", "Volg die toestel se instelling").
    /// </summary>
    [AvaloniaFact]
    public void ButtonsAndOptionsKeepTheirWordsAtGroter()
    {
        using ServiceProvider services = Start(out ShellViewModel shell);
        shell.Settings.IsTextLarger = true;
        try
        {
            Window window = ScreenTests.Show(shell, 340, 740);
            shell.ShowFeedCommand.Execute(null);
            shell.Feed.SelectedIndex = shell.Feed.Cards.ToList().FindIndex(card => card is EndCardViewModel);
            ScreenTests.Run(0.8);
            Button read = window.GetVisualDescendants().OfType<Button>()
                .First(button => button.Classes.Contains("primary") && button.IsEffectivelyVisible && button.DataContext is EndCardViewModel);
            AssertWordsFit(read);

            shell.ShowSettingsCommand.Execute(null);
            ScreenTests.Run(0.3);
            foreach (RadioButton option in window.GetVisualDescendants().OfType<SettingsView>().First()
                .GetVisualDescendants().OfType<RadioButton>().Where(option => option.IsEffectivelyVisible))
            {
                AssertWordsFit(option);
            }

            window.Close();
        }
        finally
        {
            shell.Settings.IsTextNormal = true;
        }
    }

    /// <summary>
    /// The Opdaterings card leaves no empty line under its button while there is no update news to show.
    /// </summary>
    [AvaloniaFact]
    public void NoEmptyLineUnderTheUpdateButton()
    {
        using ServiceProvider services = Start(out ShellViewModel shell);
        Window window = ScreenTests.Show(shell, 340, 740);
        shell.ShowSettingsCommand.Execute(null);
        ScreenTests.Run(0.3);

        Assert.True(string.IsNullOrEmpty(shell.Settings.UpdateStatus));
        CardFrame updates = window.GetVisualDescendants().OfType<CardFrame>().First(card => card.Name == "UpdatesCard");
        Assert.DoesNotContain(
            updates.GetVisualDescendants().OfType<TextBlock>(),
            text => text.IsEffectivelyVisible && string.IsNullOrEmpty(text.Text) && text.Inlines is not { Count: > 0 });
        window.Close();
    }

    /// <summary>
    /// A Bible reference under a passage never breaks inside itself ("1 Kor." on one line and "6:11" on the next):
    /// its spaces do not break, and a line breaks only after a reference's dot.
    /// </summary>
    [AvaloniaFact]
    public void ABibleReferenceStaysWhole()
    {
        using ServiceProvider services = Start(out ShellViewModel shell);
        PassageViewModel passage = shell.Library.Works[0].Reader.AllPassages.First(item => item.HasReferences);
        foreach (string part in passage.References.Split('·'))
        {
            Assert.DoesNotContain(' ', part.Trim(' ', '\u00A0'));
        }

        Assert.DoesNotContain(" ·", passage.References, StringComparison.Ordinal);
    }

    /// <summary>
    /// Start the app's services past the first-start guide.
    /// </summary>
    /// <param name="shell">The shell.</param>
    /// <returns>The services, to dispose of afterwards.</returns>
    private static ServiceProvider Start(out ShellViewModel shell)
    {
        ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        SettingsStore store = services.GetRequiredService<SettingsStore>();
        store.Save(store.Load() with { GuideSeen = true });
        shell = services.GetRequiredService<ShellViewModel>();
        return services;
    }

    /// <summary>
    /// Check that every text inside a control is whole and within the control's width.
    /// </summary>
    /// <param name="control">The button or option.</param>
    private static void AssertWordsFit(Control control)
    {
        foreach (TextBlock text in control.GetVisualDescendants().OfType<TextBlock>().Where(text => !string.IsNullOrEmpty(text.Text)))
        {
            Assert.False(text.TextLayout.TextLines.Any(line => line.HasCollapsed), $"'{text.Text}' ends in '…'.");
            Assert.True(text.TextLayout.Width <= text.Bounds.Width + 1.5, $"'{text.Text}' is cut off.");
            Point? right = text.TranslatePoint(new Point(text.Bounds.Width, 0), control);
            Assert.True(right is { } edge && edge.X <= control.Bounds.Width + 0.5, $"'{text.Text}' runs past its control.");
        }
    }
}
