// SETTINGS STORE: reads and writes the user's settings as a small JSON file in Berea's own data folder.
// A missing or damaged file never stops the app: it simply starts with the defaults.

using System.Text.Json;
using System.Text.Json.Serialization;

namespace Berea.Core.Settings;

/// <summary>
/// Keeps the user's settings on the device.
/// </summary>
/// <param name="folder">The folder the settings file lives in (created when first saved).</param>
public sealed class SettingsStore(string folder)
{
    /// <summary>The settings file's name inside the folder.</summary>
    private const string FileName = "settings.json";

    /// <summary>Gets the full path of the settings file.</summary>
    public string FilePath { get; } = Path.Combine(folder, FileName);

    /// <summary>
    /// The default folder: Berea's own "local application data" folder (app-private storage on Android).
    /// </summary>
    /// <returns>The folder's full path.</returns>
    public static string DefaultFolder()
    {
        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Berea");
    }

    /// <summary>
    /// Read the settings.
    /// </summary>
    /// <returns>The saved settings, or the defaults when there is no file yet or it cannot be read.</returns>
    public AppSettings Load()
    {
        if (!File.Exists(FilePath))
        {
            return new AppSettings();
        }

        try
        {
            string json = File.ReadAllText(FilePath);
            return JsonSerializer.Deserialize(json, SettingsJsonContext.Default.AppSettings) ?? new AppSettings();
        }
        catch (JsonException)
        {
            // A damaged file (for example from a phone that died while saving) is replaced at the next save.
            return new AppSettings();
        }
        catch (IOException)
        {
            // Unreadable for now: start with the defaults rather than not at all.
            return new AppSettings();
        }
    }

    /// <summary>
    /// Save the settings, replacing the file in one step so a half-written file can never be left behind.
    /// </summary>
    /// <param name="settings">The settings to keep.</param>
    public void Save(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        string partPath = FilePath + ".part";
        File.WriteAllText(partPath, JsonSerializer.Serialize(settings, SettingsJsonContext.Default.AppSettings));
        File.Move(partPath, FilePath, overwrite: true);
    }
}

/// <summary>
/// The settings file's JSON shape, generated at build time so Android trimming keeps it working.
/// Enums are written as their names ("Afrikaans"), so the file stays readable.
/// </summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UseStringEnumConverter = true,
    WriteIndented = true)]
[JsonSerializable(typeof(AppSettings))]
internal sealed partial class SettingsJsonContext : JsonSerializerContext
{
}
