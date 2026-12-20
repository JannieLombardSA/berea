// LANGUAGE: chooses which words file the app uses. Berea is Afrikaans first: it shows Afrikaans whatever language
// the phone or computer uses, unless the user chooses English in Instellings.

using System.Globalization;
using Berea.App.Resources;
using Berea.Core.Settings;

namespace Berea.App.Services;

/// <summary>
/// Applies the chosen language to the words files.
/// </summary>
public static class LanguageSetup
{
    /// <summary>
    /// Use the chosen language for every word the app shows from now on. Called once at start-up, before any
    /// screen exists; a change in Instellings takes effect the next time Berea opens.
    /// </summary>
    /// <param name="language">The user's choice.</param>
    public static void Apply(LanguageChoice language)
    {
        // The invariant culture makes the words files fall back to the neutral file, which is Afrikaans
        // (NeutralLanguage af). This works on every device, even one with no Afrikaans culture data, and stops the
        // device's own language (for example English) from being used instead.
        CultureInfo culture = language == LanguageChoice.English
            ? CultureInfo.GetCultureInfo("en")
            : CultureInfo.InvariantCulture;
        Strings.Culture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        CultureInfo.CurrentUICulture = culture;
    }
}
