// MOTION POLICY: decides whether Berea animates, from the user's setting "Animasies: Aan / Af / Volg stelsel"
// and, for "Volg stelsel", the device's own animation setting (docs/STANDARD.md, section 8).

using Berea.Core.Platform;
using Berea.Core.Settings;

namespace Berea.App.Services;

/// <summary>
/// Whether animations should play.
/// </summary>
/// <param name="systemSetting">Reads the operating system's reduce-motion setting.</param>
/// <param name="settings">The user's settings.</param>
public sealed class MotionPolicy(IReducedMotionSource systemSetting, SettingsStore settings)
{
    /// <summary>
    /// Gets a value indicating whether motion must be kept to a minimum: cards appear in their final state and
    /// change without sliding. Read once, when the app starts.
    /// </summary>
    public bool ReducedMotion { get; } = settings.Load().Motion switch
    {
        MotionChoice.On => false,
        MotionChoice.Off => true,
        _ => systemSetting.IsReducedMotionRequested(),
    };
}
