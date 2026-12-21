// ANDROID CUT-OUT: the camera cut-out's height at the top, as measured by the activity whenever the screen is laid
// out. Avalonia's own "safe area" also counts the hidden system bars, which left far too much room at the top, so
// Berea measures only the cut-out itself.

using Berea.Core.Platform;

namespace Berea.Android;

/// <summary>
/// The phone's camera cut-out, kept up to date by <see cref="MainActivity"/>.
/// </summary>
public sealed class AndroidScreenCutout : IScreenCutout
{
    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public double Top { get; private set; }

    /// <summary>
    /// Record a newly measured cut-out height, and tell the app when it changed.
    /// </summary>
    /// <param name="top">The height at the top, in device-independent pixels.</param>
    public void Update(double top)
    {
        if (Math.Abs(top - Top) < 0.5)
        {
            return;
        }

        Top = top;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
