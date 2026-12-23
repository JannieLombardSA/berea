// WORDS BY NAME: looks up a word in the words files (Resources/Strings.resx) by its name, for data files that name
// their words instead of holding them, such as the feedback areas and the guide steps. The data stays the same
// in every language; the words follow the language chosen in Instellings.

using Berea.App.Resources;

namespace Berea.App.Services;

/// <summary>
/// Words looked up by name.
/// </summary>
public static class Words
{
    /// <summary>
    /// Look up a word.
    /// </summary>
    /// <param name="key">The word's name, e.g. "Area_Feed".</param>
    /// <returns>The word in the chosen language; the name itself if the words file lacks it, so a typo shows.</returns>
    public static string Get(string key)
    {
        return Strings.ResourceManager.GetString(key, Strings.Culture) ?? key;
    }

    /// <summary>
    /// Pick the Afrikaans or the English of words that come with the content rather than the words file (a work's
    /// common questions): the English on the English screens, otherwise the Afrikaans.
    /// </summary>
    /// <param name="afrikaans">The words in Afrikaans.</param>
    /// <param name="english">The same words in English.</param>
    /// <returns>The words in the chosen language.</returns>
    public static string Pick(string afrikaans, string english)
    {
        string language = (Strings.Culture ?? System.Globalization.CultureInfo.CurrentUICulture).TwoLetterISOLanguageName;
        return language == "en" ? english : afrikaans;
    }
}
