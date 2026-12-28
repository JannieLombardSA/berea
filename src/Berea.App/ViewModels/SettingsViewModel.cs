// SETTINGS SCREEN (Instellings): language, text size, animations, updates, and the way to report a problem or
// suggest something. Every choice is saved on the device the moment it is made. Text size works at once; language
// and animations take effect the next time Berea opens, which the screen says plainly. Berea always looks for a
// new version when it opens (the shell asks this screen to); there is no switch for it.

using System.Globalization;
using System.Text;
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
/// The settings screen.
/// </summary>
public sealed partial class SettingsViewModel : ViewModelBase
{
    /// <summary>"Weergawe {0}", prepared once.</summary>
    private static readonly CompositeFormat VersionFormat = CompositeFormat.Parse(Strings.Settings_Version);

    /// <summary>"Weergawe {0} is beskikbaar ({1}).", prepared once.</summary>
    private static readonly CompositeFormat AvailableFormat = CompositeFormat.Parse(Strings.Update_Available);

    /// <summary>The start-up notice about a new version, prepared once.</summary>
    private static readonly CompositeFormat NoticeFormat = CompositeFormat.Parse(Strings.Update_Notice);

    /// <summary>The longest an update check may take before it counts as failed.</summary>
    private static readonly TimeSpan CheckTimeLimit = TimeSpan.FromSeconds(30);

    /// <summary>Where the user's settings are kept.</summary>
    private readonly SettingsStore _store;

    /// <summary>Asks the update channel for the newest version.</summary>
    private readonly UpdateChecker _checker;

    /// <summary>Where new versions come from, and whether Berea looks for them itself.</summary>
    private readonly UpdateSource _source;

    /// <summary>Opens the download page in the browser.</summary>
    private readonly ILinkOpener _links;

    /// <summary>The system's downloader, for the new version on Android; takes nothing on the desktop.</summary>
    private readonly IDownloadService _downloads;

    /// <summary>This installation's version.</summary>
    private readonly AppVersion _version;

    /// <summary>Puts a chosen theme into effect.</summary>
    private readonly IThemeSwitch _theme;

    /// <summary>The settings as they were when the app opened, to tell whether a restart is needed.</summary>
    private readonly AppSettings _atStart;

    /// <summary>Gets or sets the settings as they are now.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAfrikaans), nameof(IsEnglish), nameof(IsMotionSystem), nameof(IsMotionOn),
        nameof(IsMotionOff), nameof(RestartNeeded), nameof(IsTextNormal),
        nameof(IsTextLarge), nameof(IsTextLarger), nameof(TextScale), nameof(IsThemeSystem), nameof(IsThemeLight),
        nameof(IsThemeDark))]
    private AppSettings _current;

    /// <summary>Gets or sets the thank-you shown on the feedback card after a message was sent; empty otherwise.</summary>
    [ObservableProperty]
    private string _feedbackNotice = string.Empty;

    /// <summary>Gets or sets the line under the update buttons: checking, up to date, failed, and so on.</summary>
    [ObservableProperty]
    private string _updateStatus = string.Empty;

    /// <summary>Gets or sets the newer version, once a check has found one.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsUpdateAvailable))]
    private UpdateInfo? _availableUpdate;

    /// <summary>Gets or sets a value indicating whether a check is running.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CheckForUpdatesCommand))]
    private bool _isBusy;

    /// <summary>
    /// Create the settings screen.
    /// </summary>
    /// <param name="store">Where the user's settings are kept.</param>
    /// <param name="checker">Asks the update channel for the newest version.</param>
    /// <param name="source">Where new versions come from, and whether Berea looks for them itself.</param>
    /// <param name="links">Opens the download page in the browser.</param>
    /// <param name="downloads">The system's downloader, which fetches the new version on Android.</param>
    /// <param name="version">This installation's version.</param>
    /// <param name="theme">Puts a chosen theme into effect.</param>
    /// <param name="notes">The notes and lock part.</param>
    public SettingsViewModel(
        SettingsStore store,
        UpdateChecker checker,
        UpdateSource source,
        ILinkOpener links,
        IDownloadService downloads,
        AppVersion version,
        IThemeSwitch theme,
        NotesSettingsViewModel notes)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(version);
        _store = store;
        _checker = checker;
        _source = source;
        _links = links;
        _downloads = downloads;
        _version = version;
        _theme = theme;
        Notes = notes;
        _atStart = store.Load();
        _current = _atStart;
        VersionText = string.Format(CultureInfo.CurrentCulture, VersionFormat, version.Display);
    }

    /// <summary>Raised when the person wants to report a problem or suggest something; the shell opens the form.</summary>
    public event EventHandler<FeedbackKind>? FeedbackRequested;

    /// <summary>Raised when the person wants to read the privacy policy; the shell opens it.</summary>
    public event EventHandler? PrivacyRequested;

    /// <summary>
    /// Occurs when the new version was handed to the system's downloader, so the shell can say where to find it.
    /// </summary>
    public event EventHandler? DownloadStarted;

    /// <summary>Gets the notes and lock part (My aantekeninge, Slot).</summary>
    public NotesSettingsViewModel Notes { get; }

    /// <summary>Gets this installation's version, as shown on the screen.</summary>
    public string VersionText { get; }

    /// <summary>Gets a value indicating whether a newer version has been found.</summary>
    public bool IsUpdateAvailable => AvailableUpdate is not null;

    /// <summary>Gets a value indicating whether Berea looks for new versions itself (not when an app store does).</summary>
    public bool ChecksForUpdates => _source.ChecksForUpdates;

    /// <summary>
    /// Gets the invitation to Berea that "Deel Berea" shares (issue #9): a line about it and where to get this copy,
    /// the trial page for the GitHub copy and the Play page for the Google Play copy.
    /// </summary>
    public string InviteText => string.Format(
        CultureInfo.CurrentCulture,
        System.Text.CompositeFormat.Parse(Strings.Settings_ShareAppText),
        _source.DownloadPage ?? UpdateSource.PlayPage);

    /// <summary>
    /// Gets the start-up notice about the newer version found: its number and download size, why Berea no longer
    /// updates itself, and where to get it. Empty when none was found.
    /// </summary>
    public string UpdateNotice => AvailableUpdate is { } update
        ? string.Format(CultureInfo.CurrentCulture, NoticeFormat, update.Version, SizeText(update.SizeBytes))
        : string.Empty;

    /// <summary>
    /// A download's size as people read it: megabytes with one decimal, e.g. "28,5 MB" in Afrikaans.
    /// </summary>
    /// <param name="bytes">The size in bytes.</param>
    /// <returns>The size in words.</returns>
    public static string SizeText(long bytes)
    {
        return (bytes / 1_000_000.0).ToString("0.0", CultureInfo.CurrentCulture) + " MB";
    }

    /// <summary>Gets a value indicating whether a changed setting only takes effect after Berea reopens.</summary>
    public bool RestartNeeded =>
        Current.Language != _atStart.Language || Current.Motion != _atStart.Motion;

    /// <summary>Gets or sets a value indicating whether Afrikaans is chosen (one of a pair of options).</summary>
    public bool IsAfrikaans
    {
        get => Current.Language == LanguageChoice.Afrikaans;
        set => ChooseIf(value, Current with { Language = LanguageChoice.Afrikaans });
    }

    /// <summary>Gets or sets a value indicating whether English is chosen (one of a pair of options).</summary>
    public bool IsEnglish
    {
        get => Current.Language == LanguageChoice.English;
        set => ChooseIf(value, Current with { Language = LanguageChoice.English });
    }

    /// <summary>Gets or sets a value indicating whether animations follow the device's own setting.</summary>
    public bool IsMotionSystem
    {
        get => Current.Motion == MotionChoice.FollowSystem;
        set => ChooseIf(value, Current with { Motion = MotionChoice.FollowSystem });
    }

    /// <summary>Gets or sets a value indicating whether animations are always on.</summary>
    public bool IsMotionOn
    {
        get => Current.Motion == MotionChoice.On;
        set => ChooseIf(value, Current with { Motion = MotionChoice.On });
    }

    /// <summary>Gets or sets a value indicating whether animations are always off.</summary>
    public bool IsMotionOff
    {
        get => Current.Motion == MotionChoice.Off;
        set => ChooseIf(value, Current with { Motion = MotionChoice.Off });
    }

    /// <summary>Gets or sets a value indicating whether the theme follows the device.</summary>
    public bool IsThemeSystem
    {
        get => Current.Theme == ThemeChoice.FollowSystem;
        set => ChooseIf(value, Current with { Theme = ThemeChoice.FollowSystem });
    }

    /// <summary>Gets or sets a value indicating whether the theme is always light.</summary>
    public bool IsThemeLight
    {
        get => Current.Theme == ThemeChoice.Light;
        set => ChooseIf(value, Current with { Theme = ThemeChoice.Light });
    }

    /// <summary>Gets or sets a value indicating whether the theme is always dark.</summary>
    public bool IsThemeDark
    {
        get => Current.Theme == ThemeChoice.Dark;
        set => ChooseIf(value, Current with { Theme = ThemeChoice.Dark });
    }

    /// <summary>Gets or sets a value indicating whether text is drawn at its designed size.</summary>
    public bool IsTextNormal
    {
        get => Current.TextSize == TextSizeChoice.Normal;
        set => ChooseIf(value, Current with { TextSize = TextSizeChoice.Normal });
    }

    /// <summary>Gets or sets a value indicating whether text is drawn large.</summary>
    public bool IsTextLarge
    {
        get => Current.TextSize == TextSizeChoice.Large;
        set => ChooseIf(value, Current with { TextSize = TextSizeChoice.Large });
    }

    /// <summary>Gets or sets a value indicating whether text is drawn larger still.</summary>
    public bool IsTextLarger
    {
        get => Current.TextSize == TextSizeChoice.Larger;
        set => ChooseIf(value, Current with { TextSize = TextSizeChoice.Larger });
    }

    /// <summary>
    /// Gets how much larger than designed the screens are drawn. The shell scales its pages by this, so text,
    /// buttons and spacing grow together and the layout still fits; the menu bar keeps its size.
    /// </summary>
    public double TextScale => Current.TextSize switch
    {
        TextSizeChoice.Large => 1.15,
        TextSizeChoice.Larger => 1.3,
        _ => 1.0,
    };

    /// <summary>Raised when the person wants to see the guide again; the shell shows it.</summary>
    public event EventHandler? GuideRequested;

    /// <summary>
    /// Gets or sets a value indicating whether the update card should be brought to the middle of the screen,
    /// e.g. after "Kyk" on the pop-up. It is a request that waits, not an event, because the settings screen may
    /// only be created after it is made; the view clears it once the card is in view.
    /// </summary>
    [ObservableProperty]
    private bool _isUpdateCardWanted;

    /// <summary>
    /// Look for a new version; called once by the shell each time Berea opens.
    /// </summary>
    /// <returns>How the check went, so the shell can show the pop-up or the notice.</returns>
    public Task<UpdateCheckStatus> CheckAtStartAsync()
    {
        return CheckForUpdatesAsync();
    }

    /// <summary>
    /// Ask the view to bring the update card into view.
    /// </summary>
    public void FocusUpdates()
    {
        // Set it afresh, so a second "Kyk" while the request still waits is not lost.
        IsUpdateCardWanted = false;
        IsUpdateCardWanted = true;
    }

    /// <summary>
    /// Save the settings when they change.
    /// </summary>
    /// <param name="value">The new settings.</param>
    partial void OnCurrentChanged(AppSettings value)
    {
        // Only this screen's own settings are taken from it; others (such as the reader's position) are kept as
        // they are in the file, so this screen never overwrites them with an old value.
        _store.Save(_store.Load() with
        {
            Language = value.Language,
            Motion = value.Motion,
            TextSize = value.TextSize,
            Theme = value.Theme,
        });

        // The theme works at once, like the text size.
        _theme.Apply(value.Theme);
    }

    /// <summary>
    /// Ask the update channel whether a newer version exists, and show the answer on the update card.
    /// </summary>
    /// <returns>How the check went.</returns>
    [RelayCommand(CanExecute = nameof(CanCheck))]
    private async Task<UpdateCheckStatus> CheckForUpdatesAsync()
    {
        IsBusy = true;
        UpdateStatus = Strings.Update_Checking;
        using CancellationTokenSource limit = new(CheckTimeLimit);
        UpdateCheckResult result;
        try
        {
            result = await _checker.CheckAsync(_version.VersionCode, limit.Token).ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
            // The time limit ran out: the same as any other failed check.
            result = new UpdateCheckResult(UpdateCheckStatus.Failed, null);
        }

        AvailableUpdate = result.Update;
        OnPropertyChanged(nameof(UpdateNotice));
        UpdateStatus = result.Status switch
        {
            UpdateCheckStatus.UpToDate => Strings.Update_UpToDate,
            UpdateCheckStatus.UpdateAvailable => string.Format(
                CultureInfo.CurrentCulture, AvailableFormat, result.Update!.Version, SizeText(result.Update.SizeBytes)),
            _ => Strings.Update_Failed,
        };
        IsBusy = false;
        return result.Status;
    }

    /// <summary>
    /// Get the new version the update check found (the APK on Android, the archive on Linux). On Android it goes to
    /// the system's downloader, which shows its progress in the notification bar and opens the installer when the
    /// finished download is tapped; a browser was unreliable there (it could open the link in its own small window,
    /// where the APK never finished). Where there is no downloader (the desktop), or it refuses, the file opens in
    /// the browser, and failing that the download page. Berea itself installs nothing.
    /// </summary>
    /// <returns>A task that finishes when the download has been handed over.</returns>
    [RelayCommand]
    private async Task OpenDownloadPageAsync()
    {
        if (_source.DownloadPage is not { } page)
        {
            return;
        }

        Uri? file = AvailableUpdate?.PackageUrl is { Scheme: "https" } found ? found : null;
        if (file is not null)
        {
            string name = Path.GetFileName(file.AbsolutePath);
            string title = string.Format(CultureInfo.CurrentCulture, "Waterpoort {0}", AvailableUpdate!.Version);
            if (await _downloads.DownloadAsync(file, name, title).ConfigureAwait(true))
            {
                DownloadStarted?.Invoke(this, EventArgs.Empty);
                return;
            }

            if (await _links.OpenAsync(file).ConfigureAwait(true))
            {
                return;
            }
        }

        await _links.OpenAsync(page).ConfigureAwait(true);
    }

    /// <summary>
    /// Show the first-start guide again.
    /// </summary>
    [RelayCommand]
    private void ShowGuide()
    {
        GuideRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Open the privacy policy.
    /// </summary>
    [RelayCommand]
    private void OpenPrivacy()
    {
        PrivacyRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Open the problem report or the suggestion form.
    /// </summary>
    /// <param name="kind">Which of the two.</param>
    [RelayCommand]
    private void OpenFeedback(FeedbackKind kind)
    {
        FeedbackRequested?.Invoke(this, kind);
    }

    /// <summary>Whether the check button may be pressed now.</summary>
    /// <returns>True when nothing else is running.</returns>
    private bool CanCheck()
    {
        return !IsBusy;
    }

    /// <summary>
    /// Take a choice from a pair of options: only the option being switched on counts.
    /// </summary>
    /// <param name="switchedOn">True when this option was chosen; false when it was switched off by another.</param>
    /// <param name="chosen">The settings with this option chosen.</param>
    private void ChooseIf(bool switchedOn, AppSettings chosen)
    {
        if (switchedOn)
        {
            Choose(chosen);
        }
    }

    /// <summary>
    /// Take a new set of settings, if anything changed.
    /// </summary>
    /// <param name="chosen">The new settings.</param>
    private void Choose(AppSettings chosen)
    {
        if (chosen != Current)
        {
            Current = chosen;
        }
    }
}
