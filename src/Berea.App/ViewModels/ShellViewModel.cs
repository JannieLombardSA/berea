// SHELL: the frame around every screen, with the bottom navigation (Stroom, Biblioteek, Soek, Instellings). It also carries
// the reduced-motion setting, which the shell view turns into a style class on the whole app, and the banner that
// says a new version is available.

using System.ComponentModel;
using Berea.App.Resources;
using Berea.App.Services;
using Berea.Core.Feedback;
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
    [NotifyPropertyChangedFor(nameof(IsFeedShown), nameof(IsLibraryShown), nameof(IsSearchShown), nameof(IsSettingsShown), nameof(ShowUpdateBanner))]
    private ViewModelBase _currentPage;

    /// <summary>
    /// Create the shell with its screens.
    /// </summary>
    /// <param name="feed">The card feed.</param>
    /// <param name="library">The Biblioteek.</param>
    /// <param name="search">The search screen.</param>
    /// <param name="settings">The settings screen.</param>
    /// <param name="motion">Whether animations should play.</param>
    /// <param name="newFeedback">Makes an empty problem report or suggestion form.</param>
    public ShellViewModel(
        FeedViewModel feed,
        LibraryViewModel library,
        SearchViewModel search,
        SettingsViewModel settings,
        MotionPolicy motion,
        Func<FeedbackKind, FeedbackViewModel> newFeedback)
    {
        ArgumentNullException.ThrowIfNull(feed);
        ArgumentNullException.ThrowIfNull(library);
        ArgumentNullException.ThrowIfNull(search);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(motion);

        Feed = feed;
        Library = library;
        Search = search;
        Settings = settings;
        ReducedMotion = motion.ReducedMotion;
        _currentPage = feed;
        feed.SearchRequested += (_, _) => ShowSearch();
        feed.ReaderRequested += (_, section) => ShowInLibrary(() => library.OpenReaderAt(section));
        feed.PeopleRequested += (_, _) => ShowInLibrary(() => library.OpenPeopleCommand.Execute(null));
        feed.PersonRequested += (_, id) => ShowInLibrary(() => library.OpenPerson(id));
        settings.PropertyChanged += OnSettingsChanged;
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
    }

    /// <summary>Gets the card feed.</summary>
    public FeedViewModel Feed { get; }

    /// <summary>Gets the Biblioteek.</summary>
    public LibraryViewModel Library { get; }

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

    /// <summary>Gets a value indicating whether search is on screen (marks its navigation button).</summary>
    public bool IsSearchShown => CurrentPage == Search;

    /// <summary>
    /// Gets a value indicating whether the settings, or a feedback form opened from them, are on screen (marks its
    /// navigation button).
    /// </summary>
    public bool IsSettingsShown => CurrentPage == Settings || CurrentPage is FeedbackViewModel;

    /// <summary>
    /// Gets a value indicating whether to show the "new version" banner: an update was found and the settings
    /// screen, which already says so, is not on screen.
    /// </summary>
    public bool ShowUpdateBanner => Settings.IsUpdateAvailable && !IsSettingsShown;

    /// <summary>
    /// Do what is due once the app is on screen: the update check, if the user switched it on.
    /// </summary>
    /// <returns>A task that finishes when the check is done.</returns>
    public Task StartAsync()
    {
        return Settings.CheckAtStartIfWantedAsync();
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
        CurrentPage = Settings;
    }

    /// <summary>
    /// Show or hide the banner when an update is found.
    /// </summary>
    /// <param name="sender">The settings screen.</param>
    /// <param name="e">Which property changed.</param>
    private void OnSettingsChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SettingsViewModel.IsUpdateAvailable))
        {
            OnPropertyChanged(nameof(ShowUpdateBanner));
        }
    }
}
