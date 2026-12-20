// PERSONE GALLERY: a grid of frames, each with a person's initial, name and years (no invented faces: docs/
// STANDARD.md, section 11, rule 10). A tap opens the full profile.

using System.Globalization;
using Berea.App.Feed;
using CommunityToolkit.Mvvm.Input;

namespace Berea.App.ViewModels;

/// <summary>
/// The Persone gallery.
/// </summary>
/// <param name="file">The profiles and the note that goes with them.</param>
/// <param name="open">Opens a profile by the person's id.</param>
public sealed class PeopleViewModel(PeopleFile file, Action<string> open) : ViewModelBase
{
    /// <summary>Gets the note shown above the gallery.</summary>
    public string Note { get; } = file.Note;

    /// <summary>Gets the gallery's frames, in order.</summary>
    public IReadOnlyList<PersonTileViewModel> Tiles { get; } =
        file.People.Select(person => new PersonTileViewModel(person, open)).ToList();

    /// <summary>
    /// Find a profile by id.
    /// </summary>
    /// <param name="id">The person's id, e.g. "calvyn".</param>
    /// <returns>The profile, or null if there is none with that id.</returns>
    public PersonSource? Find(string id)
    {
        return file.People.FirstOrDefault(person => person.Id == id);
    }
}

/// <summary>
/// One frame in the Persone gallery.
/// </summary>
/// <param name="person">The profile.</param>
/// <param name="open">Opens a profile by the person's id.</param>
public sealed partial class PersonTileViewModel(PersonSource person, Action<string> open) : ViewModelBase
{
    /// <summary>Gets the profile.</summary>
    public PersonSource Person { get; } = person;

    /// <summary>Gets the first letter shown in the frame.</summary>
    public string Initial => Person.Name[..1].ToUpper(CultureInfo.CurrentCulture);

    /// <summary>Open the full profile.</summary>
    [RelayCommand]
    private void Open()
    {
        open(Person.Id);
    }
}
