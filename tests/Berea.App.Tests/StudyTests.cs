// STUDY TESTS (Ondersoek): the studies come only from works with Scripture references; a card's Bestudeer button opens
// its study; the question hides the answer until asked; ticks, done marks and notes are kept (the notes encrypted);
// back goes study, work, home; leaving the tab saves the note; and the phone lock locks and unlocks the app.

using System.Text;
using Avalonia.Headless.XUnit;
using Berea.App.Services;
using Berea.App.ViewModels;
using Berea.Core.Notes;
using Berea.Core.Platform;
using Berea.Core.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace Berea.App.Tests;

/// <summary>
/// Tests for <see cref="StudyViewModel"/>, <see cref="StudyUnitViewModel"/> and the lock.
/// </summary>
public sealed class StudyTests
{
    /// <summary>
    /// The Heidelberg gives 52 studies, one per Sondag; works without references (the creeds, the Gelofte) give none;
    /// a study holds only passages with references.
    /// </summary>
    [AvaloniaFact]
    public void StudiesComeFromWorksWithReferences()
    {
        using ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        StudyCatalog catalog = services.GetRequiredService<StudyCatalog>();

        StudyPath heidelberg = catalog.Paths[0];
        Assert.Equal(CatechismSource.PackId, heidelberg.PackId);
        Assert.Equal(52, heidelberg.Units.Count);
        Assert.Equal("Sondag 1", heidelberg.Units[0].Section);
        Assert.Contains(catalog.Paths, path => path.PackId == "dordt");
        Assert.DoesNotContain(catalog.Paths, path => path.PackId is "geloofsbelydenisse" or "gelofte" or "burgon-hersiening");
        Assert.All(catalog.Paths.SelectMany(path => path.Units).SelectMany(unit => unit.Passages),
            passage => Assert.NotEmpty(passage.ScriptureRefs));
    }

    /// <summary>
    /// A catechism card's Bestudeer button opens its Sondag in Ondersoek, with the answer hidden behind the question.
    /// </summary>
    [AvaloniaFact]
    public void CardOpensItsStudy()
    {
        using ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        ShellViewModel shell = services.GetRequiredService<ShellViewModel>();
        CatechismCardViewModel card = shell.Feed.Cards.OfType<CatechismCardViewModel>().First();
        Assert.True(card.Passage.CanStudy);

        card.Passage.StudyCommand!.Execute(null);

        Assert.True(shell.IsStudyShown);
        StudyUnitViewModel study = Assert.IsType<StudyUnitViewModel>(shell.Study.Page);
        Assert.Equal(card.Passage.Section, study.Title);
        StudyPassageViewModel first = study.Passages[0];
        Assert.True(first.HasQuestion);
        Assert.True(first.IsAnswerHidden);
        first.ShowAnswerCommand.Execute(null);
        Assert.True(first.IsAnswerShown);
    }

    /// <summary>
    /// The reader and search show no Bestudeer button: only the feed's cards do.
    /// </summary>
    [AvaloniaFact]
    public void ReaderHasNoStudyButton()
    {
        using ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        ReaderViewModel reader = services.GetRequiredService<LibraryViewModel>().Reader;
        reader.OpenSection("Sondag 1");
        Assert.All(reader.Passages, passage => Assert.False(passage.CanStudy));
    }

    /// <summary>
    /// Ticks, the done mark and the note are kept; the note is written encrypted, never as plain text.
    /// </summary>
    [AvaloniaFact]
    public void MarksAndNotesAreKept()
    {
        const string Words = "Ek behoort aan my getroue Verlosser.";
        string notesFile;
        using (ServiceProvider services = FeedTests.Build(FixedTime.MapDay))
        {
            StudyViewModel tab = services.GetRequiredService<StudyViewModel>();
            Assert.True(tab.Open(CatechismSource.PackId, "Sondag 1"));
            StudyUnitViewModel study = Assert.IsType<StudyUnitViewModel>(tab.Page);
            StudyReferenceViewModel reference = study.Passages[0].References[0];
            reference.ToggleCommand.Execute(null);
            study.ToggleDoneCommand.Execute(null);
            study.Note = Words;
            tab.Close();
            notesFile = services.GetRequiredService<NoteBook>().FilePath;
        }

        Assert.DoesNotContain("Verlosser", Encoding.UTF8.GetString(File.ReadAllBytes(notesFile)), StringComparison.Ordinal);

        using (ServiceProvider services = FeedTests.Build(FixedTime.MapDay))
        {
            StudyViewModel tab = services.GetRequiredService<StudyViewModel>();
            Assert.Equal("Sondag 1", tab.Continue?.Section);
            tab.OpenContinueCommand.Execute(null);
            StudyUnitViewModel study = Assert.IsType<StudyUnitViewModel>(tab.Page);
            Assert.True(study.Passages[0].References[0].IsRead);
            Assert.True(study.IsDone);
            Assert.Equal(Words, study.Note);

            // Put back as it was, for the other tests.
            study.Passages[0].References[0].ToggleCommand.Execute(null);
            study.ToggleDoneCommand.Execute(null);
            study.Note = string.Empty;
            tab.Close();
        }
    }

    /// <summary>
    /// Back goes from a study to its work, from the work to the home, and from there to the feed.
    /// </summary>
    [AvaloniaFact]
    public void BackGoesStudyWorkHome()
    {
        using ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        ShellViewModel shell = services.GetRequiredService<ShellViewModel>();

        // Without the first-start guide over the screen, which back would close first.
        shell.Guide?.SkipCommand.Execute(null);
        shell.ShowStudyCommand.Execute(null);
        shell.Study.OpenWorkCommand.Execute(shell.Study.Works[0]);
        shell.Study.Works[0].Units[1].OpenCommand.Execute(null);
        Assert.IsType<StudyUnitViewModel>(shell.Study.Page);

        Assert.True(shell.GoBack());
        Assert.IsType<StudyWorkViewModel>(shell.Study.Page);
        Assert.True(shell.GoBack());
        Assert.True(shell.Study.IsHome);
        Assert.True(shell.GoBack());
        Assert.True(shell.IsFeedShown);
    }

    /// <summary>
    /// A study's page keeps the screen private; the tab's home and other tabs do not.
    /// </summary>
    [AvaloniaFact]
    public void StudyPageIsPrivate()
    {
        FakePrivacy privacy = new();
        using ServiceProvider services = Build(new FakeLock(available: false), privacy);
        ShellViewModel shell = services.GetRequiredService<ShellViewModel>();
        shell.ShowStudyCommand.Execute(null);
        Assert.False(privacy.IsPrivate);
        shell.Study.Open(CatechismSource.PackId, "Sondag 2");
        Assert.True(privacy.IsPrivate);
        shell.ShowFeedCommand.Execute(null);
        Assert.False(privacy.IsPrivate);
        Assert.True(shell.Study.IsHome);
    }

    /// <summary>
    /// With the lock on, Waterpoort opens locked, unlocks only when the phone says so, and locks again (closing an
    /// open study) when it comes back from out of sight.
    /// </summary>
    [AvaloniaFact]
    public void LockLocksAndUnlocks()
    {
        FakeLock phone = new(available: true);
        using ServiceProvider services = Build(phone, new FakePrivacy());
        SettingsStore store = services.GetRequiredService<SettingsStore>();
        try
        {
            NotesSettingsViewModel notes = services.GetRequiredService<NotesSettingsViewModel>();
            phone.Answer = false;
            notes.LockWithPhone = true;
            Assert.False(notes.LockWithPhone);

            phone.Answer = true;
            notes.LockWithPhone = true;
            Assert.True(notes.LockWithPhone);

            using ServiceProvider again = Build(phone, new FakePrivacy());
            ShellViewModel shell = again.GetRequiredService<ShellViewModel>();
            Assert.True(shell.IsLocked);
            phone.Answer = false;
            shell.UnlockCommand.Execute(null);
            Assert.True(shell.IsLocked);
            phone.Answer = true;
            shell.UnlockCommand.Execute(null);
            Assert.False(shell.IsLocked);

            shell.Study.Open(CatechismSource.PackId, "Sondag 3");
            phone.ComeBack();
            Assert.True(shell.IsLocked);
            Assert.True(shell.Study.IsHome);
        }
        finally
        {
            store.Save(store.Load() with { LockWithPhone = false });
        }
    }

    /// <summary>
    /// A copy's password must be long enough and typed the same twice.
    /// </summary>
    [AvaloniaFact]
    public void CopyPasswordIsChecked()
    {
        using ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        NotesSettingsViewModel notes = services.GetRequiredService<NotesSettingsViewModel>();
        notes.StartSaveCommand.Execute(null);
        notes.Password = "kort";
        notes.PasswordAgain = "kort";
        Assert.False(notes.CheckNewPassword());
        notes.Password = "lank genoeg";
        notes.PasswordAgain = "lank genoeg!";
        Assert.False(notes.CheckNewPassword());
        notes.PasswordAgain = "lank genoeg";
        Assert.True(notes.CheckNewPassword());
        notes.CancelCommand.Execute(null);
        Assert.Equal(string.Empty, notes.Password);
    }

    /// <summary>
    /// Build the app with a given lock and screen privacy.
    /// </summary>
    /// <param name="appLock">The lock.</param>
    /// <param name="privacy">The screen privacy.</param>
    /// <returns>The services.</returns>
    private static ServiceProvider Build(IAppLock appLock, IScreenPrivacy privacy)
    {
        return AppServices.Build(s =>
        {
            s.AddSingleton<TimeProvider>(new FixedTime(FixedTime.MapDay));
            s.AddSingleton(appLock);
            s.AddSingleton(privacy);
        });
    }

    /// <summary>
    /// A phone lock whose answer the test sets.
    /// </summary>
    /// <param name="available">Whether the "phone" has a screen lock.</param>
    private sealed class FakeLock(bool available) : IAppLock
    {
        /// <inheritdoc />
        public event EventHandler? ReturnedAfterAway;

        /// <inheritdoc />
        public bool IsAvailable => available;

        /// <summary>Gets or sets what the "phone" answers.</summary>
        public bool Answer { get; set; }

        /// <inheritdoc />
        public Task<bool> UnlockAsync()
        {
            return Task.FromResult(Answer);
        }

        /// <summary>
        /// Act as if the app came back after being away.
        /// </summary>
        public void ComeBack()
        {
            ReturnedAfterAway?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Screen privacy that remembers what it was told.
    /// </summary>
    private sealed class FakePrivacy : IScreenPrivacy
    {
        /// <summary>Gets a value indicating whether the screen is private now.</summary>
        public bool IsPrivate { get; private set; }

        /// <inheritdoc />
        public void SetPrivate(bool isPrivate)
        {
            IsPrivate = isPrivate;
        }
    }
}
