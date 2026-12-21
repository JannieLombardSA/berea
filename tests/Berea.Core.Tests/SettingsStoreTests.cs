// SETTINGS TESTS: the settings file round-trips, and a missing or damaged file falls back to the defaults.

using Berea.Core.Settings;

namespace Berea.Core.Tests;

/// <summary>
/// Tests for <see cref="SettingsStore"/>.
/// </summary>
public sealed class SettingsStoreTests : IDisposable
{
    /// <summary>A fresh folder for each test.</summary>
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "berea-settings-" + Guid.NewGuid().ToString("N"));

    /// <summary>
    /// Remove the test's folder.
    /// </summary>
    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    /// <summary>
    /// With no file yet, Berea starts in Afrikaans, following the device's animation setting, without checking
    /// for updates.
    /// </summary>
    [Fact]
    public void NoFileGivesAfrikaansDefaults()
    {
        AppSettings settings = new SettingsStore(_folder).Load();
        Assert.Equal(LanguageChoice.Afrikaans, settings.Language);
        Assert.Equal(MotionChoice.FollowSystem, settings.Motion);
        Assert.Equal(TextSizeChoice.Normal, settings.TextSize);
    }

    /// <summary>
    /// What is saved is what is read back.
    /// </summary>
    [Fact]
    public void SavedSettingsLoadAgain()
    {
        SettingsStore store = new(_folder);
        AppSettings chosen = new(LanguageChoice.English, MotionChoice.Off, TextSize: TextSizeChoice.Larger);
        store.Save(chosen);
        Assert.Equal(chosen, new SettingsStore(_folder).Load());
    }

    /// <summary>
    /// A damaged file never stops the app: the defaults are used instead.
    /// </summary>
    [Fact]
    public void DamagedFileGivesDefaults()
    {
        SettingsStore store = new(_folder);
        Directory.CreateDirectory(_folder);
        File.WriteAllText(store.FilePath, "{ not json");
        Assert.Equal(new AppSettings(), store.Load());
    }
}
