// THEME SWITCH: puts the chosen theme (Instellings, Tema) into effect for the whole app at once. Every colour in
// the style file follows the theme (docs/STANDARD.md, section 8), so nothing else needs to change.

using Avalonia;
using Avalonia.Styling;
using Berea.Core.Settings;

namespace Berea.App.Services;

/// <summary>
/// Applies the theme setting.
/// </summary>
public static class ThemeSwitch
{
    /// <summary>
    /// Show the app in the chosen theme.
    /// </summary>
    /// <param name="choice">Light, dark, or the device's own setting.</param>
    public static void Apply(ThemeChoice choice)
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
