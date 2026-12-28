// ANDROID APP LOCK (Instellings, Slot): asks for the phone's own lock - PIN, pattern, password or fingerprint -
// through Android's own unlock screen, so Waterpoort never sees or keeps any of them.
//   Android 10 and later: the system's BiometricPrompt, allowing the screen lock as well as a fingerprint.
//   Android 7 to 9: the older "confirm your PIN" screen (KeyguardManager), which the activity's result answers.
// It also tells the shell when Waterpoort comes back after being out of sight for at least AwayLimit, so it locks
// again; a shorter time away (the unlock screen itself, choosing a file) does not count.

using System.Runtime.Versioning;
using Android.App;
using Android.Content;
using Android.Hardware.Biometrics;
using Android.OS;
using Berea.App.Resources;
using Berea.Core.Platform;

namespace Berea.Android;

/// <summary>
/// The phone's own lock.
/// </summary>
public sealed class AndroidAppLock : IAppLock
{
    /// <summary>The request code for the older unlock screen's result.</summary>
    public const int ConfirmRequest = 4207;

    /// <summary>How long Waterpoort must be out of sight before it locks again on coming back.</summary>
    private static readonly TimeSpan AwayLimit = TimeSpan.FromSeconds(10);

    /// <summary>The activity on screen, once it has started.</summary>
    private WeakReference<Activity>? _activity;

    /// <summary>Completed when the activity is in front and can show the unlock screen.</summary>
    private TaskCompletionSource _resumed = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>The older unlock screen's answer, while it is up.</summary>
    private TaskCompletionSource<bool>? _confirm;

    /// <summary>When Waterpoort went out of sight; null while it is in sight.</summary>
    private DateTime? _awaySince;

    /// <summary>Whether the unlock screen is up, so going away for it never locks again.</summary>
    private bool _unlocking;

    /// <inheritdoc />
    public event EventHandler? ReturnedAfterAway;

    /// <inheritdoc />
    public bool IsAvailable =>
        Application.Context.GetSystemService(Context.KeyguardService) is KeyguardManager { IsDeviceSecure: true };

    /// <summary>
    /// Called by the activity when it is created.
    /// </summary>
    /// <param name="activity">The activity.</param>
    public void Attach(Activity activity)
    {
        _activity = new WeakReference<Activity>(activity);
    }

    /// <summary>
    /// Called by the activity when it comes into sight: locks again if it was away long enough.
    /// </summary>
    public void OnStarted()
    {
        if (_awaySince is { } since && !_unlocking && DateTime.UtcNow - since >= AwayLimit)
        {
            ReturnedAfterAway?.Invoke(this, EventArgs.Empty);
        }

        _awaySince = null;
    }

    /// <summary>
    /// Called by the activity when it is in front and can be used.
    /// </summary>
    public void OnResumed()
    {
        _resumed.TrySetResult();
    }

    /// <summary>
    /// Called by the activity when it is no longer in front.
    /// </summary>
    public void OnPaused()
    {
        if (_resumed.Task.IsCompleted)
        {
            _resumed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        }
    }

    /// <summary>
    /// Called by the activity when it goes out of sight; turning the phone does not count.
    /// </summary>
    /// <param name="changingConfiguration">Whether the activity only stops to be made again (turning the phone).</param>
    public void OnStopped(bool changingConfiguration)
    {
        if (!changingConfiguration)
        {
            _awaySince ??= DateTime.UtcNow;
        }
    }

    /// <summary>
    /// Called by the activity with the older unlock screen's answer.
    /// </summary>
    /// <param name="ok">Whether the person unlocked.</param>
    public void OnConfirmResult(bool ok)
    {
        _confirm?.TrySetResult(ok);
    }

    /// <inheritdoc />
    public async Task<bool> UnlockAsync()
    {
        // Wait until Waterpoort is in front: the unlock screen cannot be shown over another app.
        await _resumed.Task.ConfigureAwait(true);
        if (_activity is null || !_activity.TryGetTarget(out Activity? activity))
        {
            return false;
        }

        _unlocking = true;
        try
        {
            if (OperatingSystem.IsAndroidVersionAtLeast(29))
            {
                return await AskWithPromptAsync(activity).ConfigureAwait(true);
            }

            return await AskWithKeyguardAsync(activity).ConfigureAwait(true);
        }
        catch (Exception error) when (error is Java.Lang.Exception or InvalidOperationException)
        {
            // Android refused to show its unlock screen: Waterpoort stays locked (or the lock stays off) rather than
            // opening without it. The lock screen's button asks again.
            return false;
        }
        finally
        {
            _unlocking = false;
            _awaySince = null;
        }
    }

    /// <summary>
    /// Android 10 and later: the system's unlock screen, with the screen lock allowed as well as a fingerprint.
    /// </summary>
    /// <param name="activity">The activity.</param>
    /// <returns>True when unlocked.</returns>
    [SupportedOSPlatform("android29.0")]
    private static Task<bool> AskWithPromptAsync(Activity activity)
    {
        TaskCompletionSource<bool> answer = new(TaskCreationOptions.RunContinuationsAsynchronously);
        BiometricPrompt.Builder builder = new BiometricPrompt.Builder(activity)
            .SetTitle(Strings.Lock_Prompt)!
            .SetSubtitle(Strings.Lock_PromptText)!;
        if (OperatingSystem.IsAndroidVersionAtLeast(30))
        {
            builder.SetAllowedAuthenticators(
                (int)(BiometricManagerAuthenticators.BiometricStrong | BiometricManagerAuthenticators.DeviceCredential));
        }
        else
        {
            // Android 10 has only this older switch for allowing the PIN, pattern or password.
#pragma warning disable CA1422
            builder.SetDeviceCredentialAllowed(true);
#pragma warning restore CA1422
        }

        builder.Build().Authenticate(new CancellationSignal(), activity.MainExecutor!, new Answer(answer));
        return answer.Task;
    }

    /// <summary>
    /// Android 7 to 9: the older "confirm your PIN" screen.
    /// </summary>
    /// <param name="activity">The activity.</param>
    /// <returns>True when unlocked.</returns>
    private Task<bool> AskWithKeyguardAsync(Activity activity)
    {
        if (activity.GetSystemService(Context.KeyguardService) is not KeyguardManager keyguard
#pragma warning disable CA1422
            || keyguard.CreateConfirmDeviceCredentialIntent(Strings.Lock_Prompt, Strings.Lock_PromptText) is not { } intent)
#pragma warning restore CA1422
        {
            // No screen lock at all: nothing to ask for.
            return Task.FromResult(true);
        }

        _confirm = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        activity.StartActivityForResult(intent, ConfirmRequest);
        return _confirm.Task;
    }

    /// <summary>
    /// Hears the system unlock screen's answer.
    /// </summary>
    /// <param name="answer">Where the answer goes.</param>
    [SupportedOSPlatform("android28.0")]
    private sealed class Answer(TaskCompletionSource<bool> answer) : BiometricPrompt.AuthenticationCallback
    {
        /// <inheritdoc />
        public override void OnAuthenticationSucceeded(BiometricPrompt.AuthenticationResult? result)
        {
            answer.TrySetResult(true);
        }

        /// <inheritdoc />
        public override void OnAuthenticationError(BiometricErrorCode errorCode, Java.Lang.ICharSequence? errString)
        {
            // Cancelled, or too many tries: still locked; the lock screen's button asks again.
            answer.TrySetResult(false);
        }
    }
}
