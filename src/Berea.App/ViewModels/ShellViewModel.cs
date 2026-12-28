// SHELL: the frame around every screen, with the bottom navigation (Vlugskrif, Biblioteek, Ondersoek, Soek, Instellings). It also carries
// the reduced-motion setting, which the shell view turns into a style class on the whole app, and the notices
// (pop-ups): what changed after an update, a new version found, or a failed check. Notices wait their turn, one
// at a time, so none replaces another unseen.
//
// It also keeps Waterpoort locked with the phone's own lock when the person asked for that (Instellings, Slot): locked
// when it opens and whenever it comes back from out of sight, until the phone's own unlock screen says it is them.
// While a study is open (Ondersoek, with the person's notes) the screen is kept out of screenshots and previews.

using System.ComponentModel;
using Berea.App.Feed;
using Berea.App.Resources;
using Berea.App.Services;
using Berea.Core.Feedback;
using Berea.Core.Platform;
using Berea.Core.Settings;
using Berea.Core.Updates;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Berea.App.ViewModels;

/// <summary>
/// The app's frame and navigation.
/// </summary>
public sealed partial class ShellViewModel : ViewModelBase
{
    /// <summary>
    /// Gets or sets the screen being shown.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsFeedShown), nameof(IsLibraryShown), nameof(IsStudyShown), nameof(IsSearchShown), nameof(IsSettingsShown), nameof(IsSettingsPageShown), nameof(OtherPage))]
    private ViewModelBase _currentPage;

    /// <summary>Gets or sets the guide when it is showing; null otherwise.</summary>
    [ObservableProperty]
    private GuideViewModel? _guide;

    /// <summary>Whether Waterpoort is locked behind the phone's own lock (Instellings, Slot).</summary>
    [ObservableProperty]
    private bool _isLocked;

    /// <summary>Gets or sets the notice's heading; null for a notice without one.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoticeTitle))]
    private string? _noticeTitle;

    /// <summary>Gets or sets the notice's text; null when no notice is showing.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNotice))]
    private string? _noticeText;

    /// <summary>Gets or sets the notice's action button word; null for a notice without one.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoticeAction))]
    private string? _noticeActionLabel;

    /// <summary>Gets or sets the notice's close button word.</summary>
    [ObservableProperty]
    private string _noticeCloseLabel = string.Empty;

    /// <summary>
    /// Gets or sets the height kept clear at the top of the screen, in device-independent pixels: only a camera
    /// cut-out's, so Berea uses the rest of the screen. The view turns it into padding (TopInsetConverter).
    /// </summary>
    [ObservableProperty]
    private double _cutoutTop;

    /// <summary>What the notice's action button does.</summary>
    private Action? _noticeAction;

    /// <summary>Notices waiting until the one on screen is closed.</summary>
    private readonly Queue<Action> _waitingNotices = new();

    /// <summary>The "what changed" notes, shown once after an update.</summary>
    private readonly ReleaseNotes _notes;

    /// <summary>The guide's steps.</summary>
    private readonly GuideFile _guideFile;

    /// <summary>Where the settings are kept, to remember that the guide was seen.</summary>
    private readonly SettingsStore _store;

    /// <summary>The phone's own lock.</summary>
    private readonly IAppLock _lock;

    /// <summary>Keeps private screens out of screenshots.</summary>
    private readonly IScreenPrivacy _privacy;

    /// <summary>Whether the phone's unlock screen is up, so a second one is never asked for over it.</summary>
    private bool _unlocking;

    /// <summary>
    /// Create the shell with its screens.
    /// </summary>
    /// <param name="feed">The card feed.</param>
    /// <param name="library">The Biblioteek.</param>
    /// <param name="search">The search screen.</param>
    /// <param name="settings">The settings screen.</param>
    /// <param name="study">The study tab (Ondersoek).</param>
    /// <param name="motion">Whether animations should play.</param>
    /// <param name="newFeedback">Makes an empty problem report or suggestion form.</param>
    /// <param name="guide">The first-start guide's steps.</param>
    /// <param name="store">Where the settings are kept, to remember that the guide was seen.</param>
    /// <param name="cutout">The screen's camera cut-out, kept clear at the top.</param>
    /// <param name="notes">The "what changed" notes, shown once after an update.</param>
    /// <param name="privacy">The privacy policy, opened from Instellings.</param>
    /// <param name="appLock">The phone's own lock.</param>
    /// <param name="screenPrivacy">Keeps private screens out of screenshots.</param>
    public ShellViewModel(
        FeedViewModel feed,
        LibraryViewModel library,
        SearchViewModel search,
        SettingsViewModel settings,
        StudyViewModel study,
        MotionPolicy motion,
        Func<FeedbackKind, FeedbackViewModel> newFeedback,
        GuideFile guide,
        SettingsStore store,
        IScreenCutout cutout,
        ReleaseNotes notes,
        PrivacyFile privacy,
        IAppLock appLock,
        IScreenPrivacy screenPrivacy)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(feed);
        ArgumentNullException.ThrowIfNull(library);
        ArgumentNullException.ThrowIfNull(search);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(motion);
        ArgumentNullException.ThrowIfNull(cutout);
        ArgumentNullException.ThrowIfNull(notes);
        ArgumentNullException.ThrowIfNull(guide);
        ArgumentNullException.ThrowIfNull(study);
        ArgumentNullException.ThrowIfNull(appLock);
        ArgumentNullException.ThrowIfNull(screenPrivacy);
        _notes = notes;
        _lock = appLock;
        _privacy = screenPrivacy;
        _guideFile = guide;
        _store = store;

        // One choice of sentences for the whole app; the text controls find it here (Controls/InitialTextBlock).
        Selection = new TextSelection();
        TextSelection.Current = Selection;

        Feed = feed;
        Library = library;
        Search = search;
        Settings = settings;
        Study = study;
        ReducedMotion = motion.ReducedMotion;
        _currentPage = feed;
        CutoutTop = cutout.Top;
        cutout.Changed += (_, _) => CutoutTop = cutout.Top;
        feed.SearchRequested += (_, _) => ShowSearch();
        feed.ReaderRequested += (_, section) => ShowInLibrary(() => library.OpenReaderAt(section));
        feed.PeopleRequested += (_, _) => ShowInLibrary(() => library.OpenPeopleCommand.Execute(null));
        feed.PersonRequested += (_, id) => ShowInLibrary(() => library.OpenPerson(id));
        feed.StudyRequested += (_, target) =>
        {
            if (study.Open(target.PackId, target.Section))
            {
                CurrentPage = study;
            }
        };
        study.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(StudyViewModel.Page))
            {
                UpdatePrivacy();
            }
        };

        // Locked from the start, and again whenever Waterpoort comes back from out of sight, if the person asked for it.
        _isLocked = ShouldLock();
        appLock.ReturnedAfterAway += (_, _) =>
        {
            if (ShouldLock())
            {
                Lock();
            }
        };
        settings.Notes.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(NotesSettingsViewModel.LockWithPhone))
            {
                UpdatePrivacy();
            }
        };
        UpdatePrivacy();
        // The guide shows by itself the first time Waterpoort opens, and again whenever Instellings asks for it.
        settings.GuideRequested += (_, _) => OpenGuide(0);
        if (!store.Load().GuideSeen)
        {
            OpenGuide(0);
        }

        settings.FeedbackRequested += (_, kind) =>
        {
            // A new, empty form each time; leaving it returns to Instellings, where it was opened from, which
            // thanks the person when the message went.
            FeedbackViewModel form = newFeedback(kind);
            form.Closed += (_, sent) =>
            {
                settings.FeedbackNotice = sent ? Strings.Feedback_Thanks : string.Empty;
                CurrentPage = settings;
            };
            CurrentPage = form;
        };

        // The privacy policy opened from Instellings has its own way back, to Instellings.
        PrivacyViewModel policy = new(privacy, () => CurrentPage = settings);
        settings.PrivacyRequested += (_, _) => CurrentPage = policy;
        settings.DownloadStarted += (_, _) => ShowNotice(Strings.Update_Downloading, null, Strings.Notice_Ok, null);
    }

    /// <summary>Gets the card feed.</summary>
    public FeedViewModel Feed { get; }

    /// <summary>Gets the sentences chosen with a long press, which the bar at the foot of the screen copies or shares.</summary>
    public TextSelection Selection { get; }

    /// <summary>Gets the Biblioteek.</summary>
    public LibraryViewModel Library { get; }

    /// <summary>Gets the study tab (Ondersoek).</summary>
    public StudyViewModel Study { get; }

    /// <summary>Gets the search screen.</summary>
    public SearchViewModel Search { get; }

    /// <summary>Gets the settings screen.</summary>
    public SettingsViewModel Settings { get; }

    /// <summary>Gets a value indicating whether animations are kept to a minimum.</summary>
    public bool ReducedMotion { get; }

    /// <summary>Gets a value indicating whether the feed is on screen (marks its navigation button).</summary>
    public bool IsFeedShown => CurrentPage == Feed;

    /// <summary>Gets a value indicating whether the Biblioteek is on screen (marks its navigation button).</summary>
    public bool IsLibraryShown => CurrentPage == Library;

    /// <summary>Gets a value indicating whether the study tab is on screen (marks its navigation button).</summary>
    public bool IsStudyShown => CurrentPage == Study;

    /// <summary>Gets a value indicating whether search is on screen (marks its navigation button).</summary>
    public bool IsSearchShown => CurrentPage == Search;

    /// <summary>
    /// Gets a value indicating whether the settings, or a feedback form or the privacy policy opened from them, are on screen (marks its
    /// navigation button).
    /// </summary>
    public bool IsSettingsShown => CurrentPage == Settings || CurrentPage is FeedbackViewModel or PrivacyViewModel;

    /// <summary>Gets a value indicating whether the Instellings page itself is on screen.</summary>
    public bool IsSettingsPageShown => CurrentPage == Settings;

    /// <summary>
    /// Gets the page on screen when it is none of the four main pages (the report form, the privacy policy); null
    /// otherwise. The main pages are built once and kept (ShellView.axaml); these are built when they open.
    /// </summary>
    public ViewModelBase? OtherPage =>
        CurrentPage == Feed || CurrentPage == Library || CurrentPage == Study || CurrentPage == Search
        || CurrentPage == Settings
            ? null
            : CurrentPage;

    /// <summary>Gets a value indicating whether a notice (pop-up) is on screen.</summary>
    public bool HasNotice => NoticeText is not null;

    /// <summary>Gets a value indicating whether the notice has a heading.</summary>
    public bool HasNoticeTitle => NoticeTitle is not null;

    /// <summary>Gets a value indicating whether the notice has an action button besides closing.</summary>
    public bool HasNoticeAction => NoticeActionLabel is not null;

    /// <summary>
    /// Gets how long to wait between the start-up check's tries. Right after an update has been installed, or
    /// while the phone is still waking its connection, the first try often finds no network for a few seconds,
    /// so the offline notice is only shown once every try has failed. Tests set it to nothing.
    /// </summary>
    internal TimeSpan[] StartRetryWaits { get; set; } = [TimeSpan.FromSeconds(3), TimeSpan.FromSeconds(8)];

    /// <summary>
    /// Do what is due once the app is on screen: look for a new version, every time Berea opens (not in the copy from
    /// Google Play). A new version brings a pop-up with its size and a button to the download page; a check that
    /// still fails after its tries brings a notice.
    /// </summary>
    /// <returns>A task that finishes when the check is done.</returns>
    public async Task StartAsync()
    {
        // First what changed in the version just installed, if it is new to this person.
        // Where the update brought something the guide shows, the pop-up offers just those steps ("Wys my hoe").
        if (_notes.TakeUnseen() is { } changes)
        {
            bool newSteps = GuideViewModel.HasStepsNewerThan(_guideFile, changes.SeenBefore);
            ShowNotice(
                changes.Text,
                newSteps ? Strings.Notes_ShowMe : null,
                Strings.Notice_Ok,
                newSteps ? () => OpenGuide(changes.SeenBefore) : null,
                Strings.Notes_Title);
        }

        // The copy from Google Play looks for nothing: Play keeps it up to date.
        if (!Settings.ChecksForUpdates)
        {
            return;
        }

        UpdateCheckStatus status = await Settings.CheckAtStartAsync().ConfigureAwait(true);
        foreach (TimeSpan wait in StartRetryWaits)
        {
            if (status != UpdateCheckStatus.Failed)
            {
                break;
            }

            await Task.Delay(wait).ConfigureAwait(true);
            status = await Settings.CheckAtStartAsync().ConfigureAwait(true);
        }

        if (status == UpdateCheckStatus.UpdateAvailable)
        {
            // Every time Berea opens while a newer version is out: its number and size, why Berea no longer updates
            // itself, and a button to the download page.
            ShowNotice(Settings.UpdateNotice, Strings.Update_GoToPage, Strings.Notice_Later, () =>
                Settings.OpenDownloadPageCommand.Execute(null), Strings.Update_NoticeTitle);
        }
        else if (status == UpdateCheckStatus.Failed)
        {
            ShowNotice(Strings.Update_Offline, Strings.Notice_Report, Strings.Notice_Ok, () =>
                Settings.OpenFeedbackCommand.Execute(FeedbackKind.Problem));
        }
    }

    /// <summary>
    /// Go back one step inside Berea, for the phone's back button or gesture: close a pop-up, leave a form or an
    /// open library page, return to the feed, or turn back a card. Only on the feed's first card is there nothing
    /// left to go back to.
    /// </summary>
    /// <returns>True when Berea went back; false when the phone may do its own back (leave the app).</returns>
    public bool GoBack()
    {
        if (Selection.HasSelection)
        {
            Selection.Clear();
        }
        else if (Guide is not null)
        {
            Guide.SkipCommand.Execute(null);
        }
        else if (HasNotice)
        {
            CloseNotice();
        }
        else if (CurrentPage is FeedbackViewModel form)
        {
            form.BackCommand.Execute(null);
        }
        else if (CurrentPage is PrivacyViewModel policy)
        {
            policy.BackCommand.Execute(null);
        }
        else if (CurrentPage == Library && !Library.IsHome)
        {
            Library.BackCommand.Execute(null);
        }
        else if (CurrentPage == Study && !Study.IsHome)
        {
            Study.BackCommand.Execute(null);
        }
        else if (CurrentPage != Feed)
        {
            CurrentPage = Feed;
        }
        else if (Feed.PreviousCommand.CanExecute(null))
        {
            Feed.PreviousCommand.Execute(null);
        }
        else
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Open the guide: every step, or after an update only the steps newer than the notes seen before it.
    /// </summary>
    /// <param name="newerThan">The newest note seen before the update; 0 for the whole guide.</param>
    private void OpenGuide(int newerThan)
    {
        GuideViewModel steps = new(_guideFile, newerThan);
        steps.Closed += (_, _) =>
        {
            _store.Save(_store.Load() with { GuideSeen = true });
            Guide = null;
        };
        Guide = steps;
    }

    /// <summary>
    /// Another screen opened: words chosen on the one left are let go, a study left in Ondersoek saves its note,
    /// and the screen privacy follows the new screen.
    /// </summary>
    /// <param name="oldValue">The screen left.</param>
    /// <param name="newValue">The new screen.</param>
    partial void OnCurrentPageChanged(ViewModelBase? oldValue, ViewModelBase newValue)
    {
        Selection.Clear();

        // Leaving Ondersoek saves the open study's note.
        if (oldValue == Study && newValue != Study)
        {
            Study.Close();
        }

        UpdatePrivacy();
    }

    /// <summary>
    /// Keep the screen out of screenshots and previews while a study, with its notes, is on it.
    /// </summary>
    private void UpdatePrivacy()
    {
        // With the lock on, always: the recent-apps preview then never shows what was on screen.
        _privacy.SetPrivate(ShouldLock() || (CurrentPage == Study && !Study.IsHome));
    }

    /// <summary>
    /// Whether Waterpoort should lock: the person asked for it and the phone has a lock.
    /// </summary>
    /// <returns>True when it should lock.</returns>
    private bool ShouldLock()
    {
        return _lock.IsAvailable && _store.Load().LockWithPhone;
    }

    /// <summary>
    /// Lock Waterpoort: save and close any open study, so no note is left under the lock screen.
    /// </summary>
    private void Lock()
    {
        Study.Close();
        IsLocked = true;
    }

    /// <summary>
    /// Ask for the phone's own lock, and open Waterpoort when it says it is the owner.
    /// </summary>
    /// <returns>A task that ends when the unlock screen closes.</returns>
    [RelayCommand]
    private async Task UnlockAsync()
    {
        if (_unlocking)
        {
            return;
        }

        _unlocking = true;
        try
        {
            if (await _lock.UnlockAsync().ConfigureAwait(true))
            {
                IsLocked = false;
            }
        }
        finally
        {
            _unlocking = false;
        }
    }

    /// <summary>
    /// Show a notice over the screen.
    /// </summary>
    /// <param name="text">What it says.</param>
    /// <param name="actionLabel">The action button's word, e.g. "Kyk"; null for a notice with only a close button.</param>
    /// <param name="closeLabel">The close button's word, e.g. "Later".</param>
    /// <param name="action">What the action button does; the notice closes first.</param>
    /// <param name="title">The heading; null for none.</param>
    private void ShowNotice(string text, string? actionLabel, string closeLabel, Action? action, string? title = null)
    {
        if (HasNotice)
        {
            // One at a time: this one waits until the notice on screen is closed.
            _waitingNotices.Enqueue(() => ShowNotice(text, actionLabel, closeLabel, action, title));
            return;
        }

        NoticeTitle = title;
        _noticeAction = action;
        NoticeActionLabel = actionLabel;
        NoticeCloseLabel = closeLabel;
        NoticeText = text;
    }

    /// <summary>
    /// Close the notice and do what its action button stands for.
    /// </summary>
    [RelayCommand]
    private void NoticeAct()
    {
        Action? action = _noticeAction;
        CloseNotice();
        action?.Invoke();
    }

    /// <summary>
    /// Close the notice.
    /// </summary>
    [RelayCommand]
    private void CloseNotice()
    {
        NoticeText = null;
        NoticeTitle = null;
        NoticeActionLabel = null;
        _noticeAction = null;
        if (_waitingNotices.TryDequeue(out Action? next))
        {
            next();
        }
    }

    /// <summary>
    /// The app was opened again after its screen was closed: open on the Vlugskrif with freshly dealt cards, as
    /// after a fresh start.
    /// </summary>
    public void Reopen()
    {
        Feed.Deal();
        CurrentPage = Feed;
    }

    /// <summary>
    /// Show the card feed.
    /// </summary>
    [RelayCommand]
    private void ShowFeed()
    {
        CurrentPage = Feed;
    }

    /// <summary>
    /// Show the Biblioteek. Tapping its tab while it is already showing goes back to its home page.
    /// </summary>
    [RelayCommand]
    private void ShowLibrary()
    {
        if (CurrentPage == Library)
        {
            Library.Page = null;
        }

        CurrentPage = Library;
    }

    /// <summary>
    /// Open something inside the Biblioteek and show it.
    /// </summary>
    /// <param name="open">What to open, e.g. the reader at a Sondag.</param>
    private void ShowInLibrary(Action open)
    {
        open();
        CurrentPage = Library;
    }

    /// <summary>
    /// Show the study tab (Ondersoek); tapped again while open, it goes back to its home.
    /// </summary>
    [RelayCommand]
    private void ShowStudy()
    {
        if (CurrentPage == Study)
        {
            Study.Close();
        }

        CurrentPage = Study;
    }

    /// <summary>
    /// Show the search screen.
    /// </summary>
    [RelayCommand]
    private void ShowSearch()
    {
        CurrentPage = Search;
    }

    /// <summary>
    /// Show the settings screen.
    /// </summary>
    [RelayCommand]
    private void ShowSettings()
    {
        Settings.Notes.Refresh();
        CurrentPage = Settings;
    }
}
