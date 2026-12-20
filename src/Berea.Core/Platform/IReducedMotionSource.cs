// PLATFORM SERVICE: whether the operating system asks apps to keep motion to a minimum.
// Each head (Desktop, Android) provides its own implementation; Avalonia does not expose this setting itself
// (Avalonia issue #19405).

namespace Berea.Core.Platform;

/// <summary>
/// Reads the operating system's "reduce motion" or "remove animations" setting.
/// </summary>
public interface IReducedMotionSource
{
    /// <summary>
    /// Find out whether the system asks for reduced motion.
    /// </summary>
    /// <returns>
    /// True if animations are switched off in the system settings; false if they are on, or if the setting cannot
    /// be read on this system.
    /// </returns>
    bool IsReducedMotionRequested();
}
