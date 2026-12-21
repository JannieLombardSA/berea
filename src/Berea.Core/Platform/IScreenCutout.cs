// PLATFORM SERVICE: how much of the top of the screen a camera cut-out (notch or punch hole) covers. Berea runs
// full screen, so only the cut-out itself is kept clear. Android measures it; elsewhere there is none.

namespace Berea.Core.Platform;

/// <summary>
/// The screen's camera cut-out at the top, if any.
/// </summary>
public interface IScreenCutout
{
    /// <summary>
    /// Raised when the cut-out's height changes, e.g. when the screen is first laid out or turned.
    /// </summary>
    event EventHandler? Changed;

    /// <summary>
    /// Gets the height the cut-out covers at the top of the screen, in device-independent pixels; 0 for none.
    /// </summary>
    double Top { get; }
}
