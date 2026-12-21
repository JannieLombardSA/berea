// THEME SWITCH: puts the chosen theme (Instellings, Tema) into effect. An interface, so the settings view model asks
// for a theme without touching the UI framework (docs/STANDARD.md, section 7); AvaloniaThemeSwitch does the work.

using Berea.Core.Settings;

namespace Berea.App.Services;

/// <summary>
/// Shows the app in a theme.
/// </summary>
public interface IThemeSwitch
{
    /// <summary>
    /// Show the app in the chosen theme, at once.
    /// </summary>
    /// <param name="choice">Light, dark, or the device's own setting.</param>
    void Apply(ThemeChoice choice);
}
