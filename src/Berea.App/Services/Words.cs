// WORDS BY NAME: looks up a word in the words files (Resources/Strings.resx) by its name, for data files that name
// their words instead of holding them, such as the feedback areas and the tutorial steps. The data stays the same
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
}
