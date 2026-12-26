// SETTINGS SCREEN TESTS: Berea shows Afrikaans on an English device, and choices are saved and flagged for a
// restart.

using System.Globalization;
using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Styling;
using Berea.App.Resources;
using Berea.App.Services;
using Berea.App.ViewModels;
using Berea.Core.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace Berea.App.Tests;

/// <summary>
/// Tests for the language set-up and <see cref="SettingsViewModel"/>.
/// </summary>
public sealed class SettingsTests
{
    /// <summary>
    /// A device set to English still gets Afrikaans words, because Berea is Afrikaans first.
    /// </summary>
    [AvaloniaFact]
    public void EnglishDeviceGetsAfrikaans()
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-ZA");
        LanguageSetup.Apply(LanguageChoice.Afrikaans);
        Assert.Equal("Vlugskrif", Strings.Nav_Feed);
        Assert.Equal("Instellings", Strings.Nav_Settings);
    }

    /// <summary>
    /// Choosing English gives English words.
    /// </summary>
    [AvaloniaFact]
    public void EnglishCanBeChosen()
    {
        try
        {
            LanguageSetup.Apply(LanguageChoice.English);
            Assert.Equal("Pamphlet", Strings.Nav_Feed);
        }
        finally
        {
            LanguageSetup.Apply(LanguageChoice.Afrikaans);
        }
    }

    /// <summary>
    /// A changed language is saved at once and the screen says it takes effect after reopening; changing it back
    /// takes the notice away.
    /// </summary>
    [AvaloniaFact]
    public void LanguageChoiceIsSavedAndNeedsRestart()
    {
        using ServiceProvider services = AppServices.Build(null);
        SettingsViewModel settings = services.GetRequiredService<SettingsViewModel>();
        SettingsStore store = services.GetRequiredService<SettingsStore>();

        settings.IsEnglish = true;
        Assert.True(settings.RestartNeeded);
        Assert.Equal(LanguageChoice.English, store.Load().Language);

        settings.IsAfrikaans = true;
        Assert.False(settings.RestartNeeded);
        Assert.Equal(LanguageChoice.Afrikaans, store.Load().Language);
        LanguageSetup.Apply(LanguageChoice.Afrikaans);
    }

    /// <summary>
    /// A larger text size works at once (no restart notice), scales the pages and is saved.
    /// </summary>
    [AvaloniaFact]
    public void TextSizeWorksAtOnceAndIsSaved()
    {
        using ServiceProvider services = AppServices.Build(null);
        SettingsViewModel settings = services.GetRequiredService<SettingsViewModel>();
        SettingsStore store = services.GetRequiredService<SettingsStore>();
        Assert.Equal(1.0, settings.TextScale);

        settings.IsTextLarger = true;
        Assert.Equal(1.3, settings.TextScale);
        Assert.False(settings.RestartNeeded);
        Assert.Equal(TextSizeChoice.Larger, store.Load().TextSize);

        settings.IsTextNormal = true;
        Assert.Equal(TextSizeChoice.Normal, store.Load().TextSize);
    }

    /// <summary>
    /// The theme changes at once, is saved, and can be set back to follow the device.
    /// </summary>
    [AvaloniaFact]
    public void ThemeWorksAtOnce()
    {
        using ServiceProvider services = FeedTests.Build(FixedTime.MapDay);
        SettingsViewModel settings = services.GetRequiredService<SettingsViewModel>();
        try
        {
            settings.IsThemeDark = true;
            Assert.Equal(ThemeVariant.Dark, Application.Current!.RequestedThemeVariant);
            Assert.Equal(ThemeChoice.Dark, services.GetRequiredService<SettingsStore>().Load().Theme);
            Assert.False(settings.RestartNeeded);
        }
        finally
        {
            settings.IsThemeSystem = true;
        }

        Assert.Equal(ThemeVariant.Default, Application.Current.RequestedThemeVariant);
    }
}
