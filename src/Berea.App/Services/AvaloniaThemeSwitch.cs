// AVALONIA THEME SWITCH: sets the app's theme variant. Every colour in the style file follows it (docs/STANDARD.md,
// section 8), so nothing else needs to change.

using Avalonia;
using Avalonia.Styling;
using Berea.Core.Settings;

namespace Berea.App.Services;

/// <summary>
/// Switches the theme through Avalonia's theme variants.
/// </summary>
public sealed class AvaloniaThemeSwitch : IThemeSwitch
{
    /// <inheritdoc />
    public void Apply(ThemeChoice choice)
    {
        if (Application.Current is not { } app)
        {
            return;
        }

        app.RequestedThemeVariant = choice switch
        {
            ThemeChoice.Light => ThemeVariant.Light,
            ThemeChoice.Dark => ThemeVariant.Dark,
            _ => ThemeVariant.Default,
        };
    }
}
