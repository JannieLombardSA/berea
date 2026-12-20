// PERSON CARD: the person of the day, with a way to the full profile in the Biblioteek.

using System.Globalization;
using System.Text;
using Berea.App.Feed;
using Berea.App.Resources;
using CommunityToolkit.Mvvm.Input;

namespace Berea.App.ViewModels;

/// <summary>
/// A card introducing one person.
/// </summary>
/// <param name="person">The person's profile.</param>
/// <param name="openProfile">Opens the full profile in the Biblioteek.</param>
public sealed partial class PersonCardViewModel(PersonSource person, Action<string> openProfile) : CardViewModel
{
    /// <summary>Gets the profile shown.</summary>
    public PersonSource Person { get; } = person;

    /// <summary>Gets the person's first letter, shown in the portrait frame (no invented faces).</summary>
    public string Initial => Person.Name[..1].ToUpper(CultureInfo.CurrentCulture);

    /// <summary>Gets the text that goes with a shared picture, formatted for WhatsApp.</summary>
    public string ShareText => PersonViewModel.BuildShareText(Person);

    /// <summary>
    /// Open the full profile.
    /// </summary>
    [RelayCommand]
    private void OpenProfile()
    {
        openProfile(Person.Id);
    }

    /// <inheritdoc />
    protected override void OnActivated()
    {
    }

    /// <inheritdoc />
    protected override void OnDeactivated()
    {
    }
}

/// <summary>
/// A person's full profile in the Biblioteek.
/// </summary>
/// <param name="person">The person's profile.</param>
public sealed class PersonViewModel(PersonSource person) : ViewModelBase
{
    /// <summary>Gets the profile shown.</summary>
    public PersonSource Person { get; } = person;

    /// <summary>Gets the person's first letter, shown in the portrait frame (no invented faces).</summary>
    public string Initial => Person.Name[..1].ToUpper(CultureInfo.CurrentCulture);

    /// <summary>Gets the text that goes with a shared picture, formatted for WhatsApp.</summary>
    public string ShareText => BuildShareText(Person);

    /// <summary>
    /// Build the shared text for a person: name and dates in bold, who they were, the summary, Berea's name.
    /// </summary>
    /// <param name="person">The profile.</param>
    /// <returns>The text.</returns>
    public static string BuildShareText(PersonSource person)
    {
        ArgumentNullException.ThrowIfNull(person);
        StringBuilder text = new();
        text.Append('*').Append(person.FullName).Append(" (").Append(person.Dates).Append(")*\n");
        text.Append('_').Append(person.Role).Append("_\n\n");
        text.Append(person.Summary).Append("\n\n");
        text.Append(Strings.Share_Attribution);
        return text.ToString();
    }
}
