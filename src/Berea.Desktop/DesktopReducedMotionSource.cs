// DESKTOP REDUCED MOTION: reads "animations off" from KDE, GNOME or Windows. Avalonia does not expose this
// setting itself (Avalonia issue #19405), so each desktop is asked in its own way.

using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using Berea.Core.Platform;

namespace Berea.Desktop;

/// <summary>
/// Reads the desktop's animation setting.
/// </summary>
public sealed partial class DesktopReducedMotionSource : IReducedMotionSource
{
    /// <summary>
    /// Windows: ask whether client-area animations are on (SPI_GETCLIENTAREAANIMATION).
    /// </summary>
    private const uint GetClientAreaAnimation = 0x1042;

    /// <summary>
    /// How long to wait for the GNOME settings tool before giving up, in milliseconds.
    /// </summary>
    private const int GsettingsTimeoutMilliseconds = 1500;

    /// <summary>
    /// Find out whether the desktop asks for reduced motion.
    /// </summary>
    /// <returns>True if animations are switched off; false if they are on or the setting cannot be read.</returns>
    public bool IsReducedMotionRequested()
    {
        if (OperatingSystem.IsWindows())
        {
            return WindowsAnimationsOff();
        }

        if (OperatingSystem.IsLinux())
        {
            string desktop = Environment.GetEnvironmentVariable("XDG_CURRENT_DESKTOP") ?? string.Empty;
            if (desktop.Contains("KDE", StringComparison.OrdinalIgnoreCase))
            {
                return KdeAnimationsOff();
            }

            if (desktop.Contains("GNOME", StringComparison.OrdinalIgnoreCase))
            {
                return GnomeAnimationsOff();
            }
        }

        return false;
    }

    /// <summary>
    /// KDE Plasma: the "Animation speed" slider set to "Instant" writes <c>AnimationDurationFactor=0</c> in the
    /// <c>[KDE]</c> section of <c>~/.config/kdeglobals</c>.
    /// </summary>
    /// <returns>True when the factor is 0; false otherwise or when the file cannot be read.</returns>
    private static bool KdeAnimationsOff()
    {
        string config = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME") is { Length: > 0 } home
            ? home
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config");
        string path = Path.Combine(config, "kdeglobals");
        if (!File.Exists(path))
        {
            return false;
        }

        bool inKdeSection = false;
        foreach (string rawLine in File.ReadLines(path))
        {
            string line = rawLine.Trim();
            if (line.StartsWith('['))
            {
                inKdeSection = line == "[KDE]";
                continue;
            }

            // "AnimationDurationFactor=0" -> 0; other values such as 0.5 mean slower or faster, not off.
            const string Key = "AnimationDurationFactor=";
            if (inKdeSection && line.StartsWith(Key, StringComparison.Ordinal))
            {
                return double.TryParse(line[Key.Length..], NumberStyles.Float, CultureInfo.InvariantCulture,
                    out double factor) && factor == 0;
            }
        }

        return false;
    }

    /// <summary>
    /// GNOME: <c>gsettings get org.gnome.desktop.interface enable-animations</c> prints <c>false</c> when
    /// animations are off.
    /// </summary>
    /// <returns>True when GNOME reports animations off; false otherwise or when gsettings is not available.</returns>
    private static bool GnomeAnimationsOff()
    {
        try
        {
            ProcessStartInfo start = new("gsettings", "get org.gnome.desktop.interface enable-animations")
            {
                RedirectStandardOutput = true,
                UseShellExecute = false,
            };
            using Process? process = Process.Start(start);
            if (process is null || !process.WaitForExit(GsettingsTimeoutMilliseconds))
            {
                return false;
            }

            return process.StandardOutput.ReadToEnd().Trim() == "false";
        }
        catch (System.ComponentModel.Win32Exception)
        {
            // gsettings is not installed: treat animations as on.
            return false;
        }
    }

    /// <summary>
    /// Windows: "Show animations in Windows" off makes SPI_GETCLIENTAREAANIMATION report false.
    /// </summary>
    /// <returns>True when Windows reports animations off; false otherwise or when the call fails.</returns>
    private static bool WindowsAnimationsOff()
    {
        return SystemParametersInfo(GetClientAreaAnimation, 0, out int enabled, 0) && enabled == 0;
    }

    /// <summary>
    /// The Windows function that reads system settings (user32.dll).
    /// </summary>
    /// <param name="action">Which setting to read.</param>
    /// <param name="param">Not used for this setting; 0.</param>
    /// <param name="value">Receives the setting: non-zero for on.</param>
    /// <param name="winIni">Not used when reading; 0.</param>
    /// <returns>True if the call succeeded.</returns>
    [LibraryImport("user32.dll", EntryPoint = "SystemParametersInfoW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SystemParametersInfo(uint action, uint param, out int value, uint winIni);
}
