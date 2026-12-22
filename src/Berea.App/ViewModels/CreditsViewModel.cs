// ERKENNINGS: the page that thanks everyone whose work is in Berea: Jan's own thank-you (once written), the people who
// helped, the works and their sources, the pictures (with the AI images marked as such) and the fonts and software.
// Everything on it comes from Assets/Library/credits.json, in the language the app is set to.

using Berea.App.Feed;
using Berea.App.Resources;
using CommunityToolkit.Mvvm.Input;

namespace Berea.App.ViewModels;

/// <summary>
/// The Erkennings page.
/// </summary>
public sealed partial class CreditsViewModel : ViewModelBase
{
    /// <summary>Opens the privacy policy.</summary>
    private readonly Action _openPrivacy;

    /// <summary>
    /// Create the page.
    /// </summary>
    /// <param name="file">The page's content.</param>
    /// <param name="openPrivacy">Opens the privacy policy, linked at the foot of the page.</param>
    public CreditsViewModel(CreditsFile file, Action openPrivacy)
    {
        ArgumentNullException.ThrowIfNull(file);
        _openPrivacy = openPrivacy;
        bool english = Strings.Culture?.TwoLetterISOLanguageName == "en";
        Thanks = english ? file.ThanksEn : file.ThanksAf;
        Sections = [.. file.Sections.Select(section => new CreditSectionViewModel(
            english ? section.HeadingEn : section.HeadingAf,
            [.. section.Entries.Select(entry => new CreditEntryViewModel(entry.Name, english ? entry.En : entry.Af))]))];
    }

    /// <summary>Gets Jan's thank-you; empty until he has written it.</summary>
    public string Thanks { get; }

    /// <summary>Gets a value indicating whether there is a thank-you to show.</summary>
    public bool HasThanks => Thanks.Length > 0;

    /// <summary>Gets the page's parts, in order.</summary>
    public IReadOnlyList<CreditSectionViewModel> Sections { get; }

    /// <summary>Open the privacy policy.</summary>
    [RelayCommand]
    private void OpenPrivacy()
    {
        _openPrivacy();
    }
}

/// <summary>
/// One part of the Erkennings page.
/// </summary>
/// <param name="Heading">Its heading.</param>
/// <param name="Entries">Who or what is thanked.</param>
public sealed record CreditSectionViewModel(string Heading, IReadOnlyList<CreditEntryViewModel> Entries);

/// <summary>
/// One person or thing thanked.
/// </summary>
/// <param name="Name">The name; empty for a line that stands on its own.</param>
/// <param name="Text">What they did.</param>
public sealed record CreditEntryViewModel(string Name, string Text)
{
    /// <summary>Gets a value indicating whether there is a name to show.</summary>
    public bool HasName => Name.Length > 0;
}
