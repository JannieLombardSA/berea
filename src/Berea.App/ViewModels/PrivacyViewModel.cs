// PRIVACY POLICY: Berea's privacy policy, in the language the app is set to, from Assets/Legal/privacy.json (the
// same text as PRIVACY.md, which Google Play links to). Opened from Instellings, where the page has its own way
// back, and from the Erkennings page in the Biblioteek, which has the library's.

using System.Globalization;
using System.Text;
using Berea.App.Feed;
using Berea.App.Resources;
using CommunityToolkit.Mvvm.Input;

namespace Berea.App.ViewModels;

/// <summary>
/// The privacy policy page.
/// </summary>
public sealed partial class PrivacyViewModel : ViewModelBase
{
    /// <summary>"Datum: {0}", prepared once.</summary>
    private static readonly CompositeFormat DateFormat = CompositeFormat.Parse(Strings.Privacy_Date);

    /// <summary>Leaves the page; null where the page sits under another back button (the library's).</summary>
    private readonly Action? _back;

    /// <summary>
    /// Create the page.
    /// </summary>
    /// <param name="file">The policy.</param>
    /// <param name="back">Leaves the page; null when the page is shown under another back button.</param>
    public PrivacyViewModel(PrivacyFile file, Action? back)
    {
        ArgumentNullException.ThrowIfNull(file);
        _back = back;
        bool english = Strings.Culture?.TwoLetterISOLanguageName == "en";
        DateText = string.Format(CultureInfo.CurrentCulture, DateFormat, english ? file.DateEn : file.DateAf);
        Sections = [.. file.Sections.Select(section => new PrivacySectionViewModel(
            english ? section.HeadingEn : section.HeadingAf,
            english ? section.En : section.Af))];
    }

    /// <summary>Gets the date the policy took effect, as shown under the heading.</summary>
    public string DateText { get; }

    /// <summary>Gets the policy's parts, in order.</summary>
    public IReadOnlyList<PrivacySectionViewModel> Sections { get; }

    /// <summary>Gets a value indicating whether the page shows its own back button.</summary>
    public bool HasBack => _back is not null;

    /// <summary>Leave the page.</summary>
    [RelayCommand]
    private void Back()
    {
        _back?.Invoke();
    }
}

/// <summary>
/// One part of the privacy policy.
/// </summary>
/// <param name="Heading">Its heading.</param>
/// <param name="Text">Its text.</param>
public sealed record PrivacySectionViewModel(string Heading, string Text);
