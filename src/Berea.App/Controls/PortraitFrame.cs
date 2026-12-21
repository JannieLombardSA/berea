// PORTRAIT FRAME: the arched frame that shows a person, used by the Persone gallery, the profile and the person
// card, so the frame is drawn the same way in one place. It shows the person's period portrait when there is one,
// and otherwise their initial: never an invented face (docs/STANDARD.md, section 11, rule 10). Its size and
// colours come from the style file (Border.frame and Border.frame.small).

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Berea.App.Feed;

namespace Berea.App.Controls;

/// <summary>
/// An arched frame with a person's portrait or initial.
/// </summary>
public sealed class PortraitFrame : Border
{
    /// <summary>Defines the <see cref="Person"/> property.</summary>
    public static readonly StyledProperty<PersonSource?> PersonProperty =
        AvaloniaProperty.Register<PortraitFrame, PersonSource?>(nameof(Person));

    /// <summary>The folder inside the app's own files that holds the portraits.</summary>
    private static readonly Uri Folder = new("avares://Berea.App/Assets/People/Portraits/");

    /// <summary>
    /// Create the frame. Its content is clipped to the arch, so a portrait follows the frame's shape.
    /// </summary>
    public PortraitFrame()
    {
        ClipToBounds = true;
    }

    /// <summary>Gets or sets the person shown.</summary>
    public PersonSource? Person
    {
        get => GetValue(PersonProperty);
        set => SetValue(PersonProperty, value);
    }

    /// <summary>
    /// Show the new person's portrait or initial.
    /// </summary>
    /// <param name="change">Which property changed.</param>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == PersonProperty)
        {
            Child = Person is null ? null : CreateContent(Person);
        }
    }

    /// <summary>
    /// The frame's content: the portrait filling the arch, or the initial in the style file's lettering.
    /// </summary>
    /// <param name="person">The person shown.</param>
    /// <returns>The picture or the letter.</returns>
    private static Control CreateContent(PersonSource person)
    {
        if (person.Portrait is { } portrait)
        {
            using Stream stream = AssetLoader.Open(new Uri(Folder, portrait.File));
            return new Image { Source = new Bitmap(stream), Stretch = Stretch.UniformToFill };
        }

        TextBlock initial = new() { Text = person.Name[..1].ToUpperInvariant() };
        initial.Classes.Add("initial");
        return initial;
    }
}
