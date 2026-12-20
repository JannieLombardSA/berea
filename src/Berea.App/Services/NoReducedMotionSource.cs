// DEFAULT REDUCED-MOTION SOURCE: used when a head provides none (for example in tests).

using Berea.Core.Platform;

namespace Berea.App.Services;

/// <summary>
/// Reports that the system never asks for reduced motion.
/// </summary>
public sealed class NoReducedMotionSource : IReducedMotionSource
{
    /// <summary>
    /// Report the system setting.
    /// </summary>
    /// <returns>Always false.</returns>
    public bool IsReducedMotionRequested()
    {
        return false;
    }
}
