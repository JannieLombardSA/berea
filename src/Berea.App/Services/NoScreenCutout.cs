// NO CUT-OUT: the default for screens without a camera cut-out, such as a desktop window.

using Berea.Core.Platform;

namespace Berea.App.Services;

/// <summary>
/// A screen with no cut-out.
/// </summary>
public sealed class NoScreenCutout : IScreenCutout
{
    /// <inheritdoc />
    public event EventHandler? Changed
    {
        add { }
        remove { }
    }

    /// <inheritdoc />
    public double Top => 0;
}
