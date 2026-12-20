// MOTION POLICY: decides whether Berea animates. In the trial it follows the system setting; the alpha adds the
// user's own choice "Animasies: Aan / Af / Volg stelsel" (docs/STANDARD.md, section 8).

using Berea.Core.Platform;

namespace Berea.App.Services;

/// <summary>
/// Whether animations should play.
/// </summary>
/// <param name="systemSetting">Reads the operating system's reduce-motion setting.</param>
public sealed class MotionPolicy(IReducedMotionSource systemSetting)
{
    /// <summary>
    /// Gets a value indicating whether motion must be kept to a minimum: cards appear in their final state and
    /// change without sliding. Read once, when the app starts.
    /// </summary>
    public bool ReducedMotion { get; } = systemSetting.IsReducedMotionRequested();
}
