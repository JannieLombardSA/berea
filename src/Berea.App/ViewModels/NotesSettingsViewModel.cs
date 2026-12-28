// NOTES AND LOCK SETTINGS (Instellings, My aantekeninge and Slot): how many study notes there are, saving a copy of
// them locked with a password of the person's own (to move them to a new phone or keep a copy), restoring from such
// a copy, and locking Waterpoort with the phone's own lock.
//
// The copy is made and opened on a background thread: the password is stretched on purpose (Berea.Core/Notes/
// NoteCipher, PBKDF2 with 600 000 rounds), which takes a second or two on a phone. Choosing where the file goes
// is the view's work (the platform's file picker), so the view calls MakeCopyAsync and RestoreAsync.

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Berea.App.Resources;
using Berea.Core.Notes;
using Berea.Core.Platform;
using Berea.Core.Settings;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Berea.App.ViewModels;

/// <summary>
/// The notes and lock part of Instellings.
/// </summary>
public sealed partial class NotesSettingsViewModel : ViewModelBase
{
    /// <summary>The shortest password accepted for a copy.</summary>
    public const int MinimumPassword = 8;

    /// <summary>"Notes on this device: {0}".</summary>
    private static readonly CompositeFormat CountFormat = CompositeFormat.Parse(Strings.Settings_NotesCount);

    /// <summary>"{0} notes restored."</summary>
    private static readonly CompositeFormat RestoredFormat = CompositeFormat.Parse(Strings.Settings_NotesRestored);

    /// <summary>Whether the password boxes for saving a copy show.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsFormOpen))]
    private bool _isSaving;

    /// <summary>Whether the password box for restoring shows.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsFormOpen))]
    private bool _isRestoring;

    /// <summary>The password typed.</summary>
    [ObservableProperty]
    private string _password = string.Empty;

    /// <summary>The password typed again (saving only).</summary>
    [ObservableProperty]
    private string _passwordAgain = string.Empty;

    /// <summary>What happened, shown under the buttons; empty when nothing to say.</summary>
    [ObservableProperty]
    private string _message = string.Empty;

    /// <summary>Whether a copy is being made or opened.</summary>
    [ObservableProperty]
    private bool _isBusy;

    /// <summary>The notes.</summary>
    private readonly NoteBook _notes;

    /// <summary>The phone's own lock.</summary>
    private readonly IAppLock _lock;

    /// <summary>Where the settings are kept.</summary>
    private readonly SettingsStore _store;

    /// <summary>
    /// Create the part.
    /// </summary>
    /// <param name="notes">The notes.</param>
    /// <param name="appLock">The phone's own lock.</param>
    /// <param name="store">Where the settings are kept.</param>
    public NotesSettingsViewModel(NoteBook notes, IAppLock appLock, SettingsStore store)
    {
        ArgumentNullException.ThrowIfNull(notes);
        ArgumentNullException.ThrowIfNull(appLock);
        ArgumentNullException.ThrowIfNull(store);
        _notes = notes;
        _lock = appLock;
        _store = store;
    }

    /// <summary>Gets the line with how many notes there are.</summary>
    public string CountText => string.Format(CultureInfo.CurrentCulture, CountFormat, _notes.Count);

    /// <summary>Gets a value indicating whether a password form is open.</summary>
    public bool IsFormOpen => IsSaving || IsRestoring;

    /// <summary>Gets a value indicating whether the device has a lock Waterpoort can ask for (not the desktop).</summary>
    public bool IsLockAvailable => _lock.IsAvailable;

    /// <summary>
    /// Gets or sets a value indicating whether Waterpoort locks with the phone's lock. Switching it on asks for the
    /// lock once first, so nobody locks themselves out by accident and only the phone's owner can switch it on.
    /// </summary>
    public bool LockWithPhone
    {
        get => _store.Load().LockWithPhone;
        set
        {
            if (value == LockWithPhone)
            {
                return;
            }

            if (!value)
            {
                Save(false);
                return;
            }

            _ = SwitchLockOnAsync();
        }
    }

    /// <summary>
    /// Refresh the count, for example when Instellings is opened after writing notes.
    /// </summary>
    public void Refresh()
    {
        OnPropertyChanged(nameof(CountText));
    }

    /// <summary>
    /// Check the passwords for a new copy, before the view asks where to save it.
    /// </summary>
    /// <returns>True when they are fine; otherwise the message says what is wrong.</returns>
    public bool CheckNewPassword()
    {
        if (Password.Length < MinimumPassword)
        {
            Message = Strings.Settings_NotesShort;
            return false;
        }

        if (Password != PasswordAgain)
        {
            Message = Strings.Settings_NotesMismatch;
            return false;
        }

        Message = string.Empty;
        return true;
    }

    /// <summary>
    /// Make the copy of the notes, locked with the password typed.
    /// </summary>
    /// <returns>The file's bytes, or null when the notes cannot be opened (the message says so).</returns>
    public async Task<byte[]?> MakeCopyAsync()
    {
        string password = Password;
        IsBusy = true;
        Message = Strings.Settings_NotesBusy;
        try
        {
            return await Task.Run(() => _notes.Export(password)).ConfigureAwait(true);
        }
        catch (InvalidOperationException)
        {
            Message = Strings.Study_NotesUnavailable;
            return null;
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    /// Say the copy was saved, and close the form.
    /// </summary>
    public void CopySaved()
    {
        CloseForm();
        Message = Strings.Settings_NotesSaved;
    }

    /// <summary>
    /// Say saving or reading the file failed.
    /// </summary>
    public void FileFailed()
    {
        IsBusy = false;
        Message = Strings.Settings_NotesFailed;
    }

    /// <summary>
    /// Restore the notes from a copy, with the password typed.
    /// </summary>
    /// <param name="data">The copy's bytes.</param>
    /// <returns>A task that ends when done; the message says how it went.</returns>
    public async Task RestoreAsync(byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);
        string password = Password;
        if (password.Length == 0)
        {
            Message = Strings.Settings_NotesWrong;
            return;
        }

        IsBusy = true;
        Message = Strings.Settings_NotesBusy;
        try
        {
            int taken = await Task.Run(() => _notes.Import(data, password)).ConfigureAwait(true);
            CloseForm();
            Message = taken == 0
                ? Strings.Settings_NotesNothingNew
                : string.Format(CultureInfo.CurrentCulture, RestoredFormat, taken);
            Refresh();
        }
        catch (CryptographicException)
        {
            Message = Strings.Settings_NotesWrong;
        }
        catch (InvalidOperationException)
        {
            Message = Strings.Study_NotesUnavailable;
        }
        catch (IOException)
        {
            Message = Strings.Settings_NotesFailed;
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    /// Open the password boxes for saving a copy.
    /// </summary>
    [RelayCommand]
    private void StartSave()
    {
        CloseForm();
        Message = string.Empty;
        IsSaving = true;
    }

    /// <summary>
    /// Open the password box for restoring.
    /// </summary>
    [RelayCommand]
    private void StartRestore()
    {
        CloseForm();
        Message = string.Empty;
        IsRestoring = true;
    }

    /// <summary>
    /// Close the password boxes and forget what was typed.
    /// </summary>
    [RelayCommand]
    private void Cancel()
    {
        CloseForm();
        Message = string.Empty;
    }

    /// <summary>
    /// Close the form and clear the passwords.
    /// </summary>
    private void CloseForm()
    {
        IsSaving = false;
        IsRestoring = false;
        Password = string.Empty;
        PasswordAgain = string.Empty;
    }

    /// <summary>
    /// Switch the lock on once the phone's lock has been given.
    /// </summary>
    /// <returns>A task that ends when done.</returns>
    private async Task SwitchLockOnAsync()
    {
        bool owner;
        try
        {
            owner = await _lock.UnlockAsync().ConfigureAwait(true);
        }
        catch (InvalidOperationException)
        {
            owner = false;
        }

        // Saved either way, so the switch on screen always shows what was really kept.
        Save(owner);
    }

    /// <summary>
    /// Keep the lock setting, and show it.
    /// </summary>
    /// <param name="on">Whether Waterpoort locks.</param>
    private void Save(bool on)
    {
        _store.Save(_store.Load() with { LockWithPhone = on });
        OnPropertyChanged(nameof(LockWithPhone));
    }
}
