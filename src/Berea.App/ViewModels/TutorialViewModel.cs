// TUTORIAL: the short tour shown the first time Berea opens, one step at a time: an icon from the app, a title and
// a sentence or two. It can be skipped at any step, and opened again from Instellings.

using System.Globalization;
using System.Text;
using Avalonia;
using Avalonia.Media;
using Berea.App.Feed;
using Berea.App.Resources;
using Berea.App.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Berea.App.ViewModels;

/// <summary>
/// The first-start tutorial.
/// </summary>
public sealed partial class TutorialViewModel : ViewModelBase
{
    /// <summary>"{0} van {1}", prepared once.</summary>
    private static readonly CompositeFormat PositionFormat = CompositeFormat.Parse(Strings.Tour_Position);

    /// <summary>The steps, in order.</summary>
    private readonly IReadOnlyList<TutorialStepSource> _steps;

    /// <summary>Gets or sets the step showing, counted from 0.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Icon), nameof(Title), nameof(Text), nameof(Position), nameof(IsFirst),
        nameof(NextLabel))]
    private int _index;

    /// <summary>
    /// Start the tour at its first step.
    /// </summary>
    /// <param name="file">The steps.</param>
    public TutorialViewModel(TutorialFile file)
    {
        ArgumentNullException.ThrowIfNull(file);
        _steps = file.Steps;
    }

    /// <summary>Raised when the tour is finished or skipped.</summary>
    public event EventHandler? Closed;

    /// <summary>Gets the step's icon, one of the app's own (the style file's geometries).</summary>
    public Geometry? Icon =>
        Application.Current?.TryGetResource(_steps[Index].Icon, null, out object? icon) == true ? icon as Geometry : null;

    /// <summary>Gets the step's title.</summary>
    public string Title => Words.Get(_steps[Index].Words + "_Title");

    /// <summary>Gets the step's text.</summary>
    public string Text => Words.Get(_steps[Index].Words + "_Text");

    /// <summary>Gets e.g. "3 van 8".</summary>
    public string Position => string.Format(CultureInfo.CurrentCulture, PositionFormat, Index + 1, _steps.Count);

    /// <summary>Gets a value indicating whether this is the first step (no "Terug").</summary>
    public bool IsFirst => Index == 0;

    /// <summary>Gets "Volgende", or "Begin" on the last step.</summary>
    public string NextLabel => Index == _steps.Count - 1 ? Strings.Tour_Done : Strings.Tour_Next;

    /// <summary>
    /// Go to the next step; after the last, close the tour.
    /// </summary>
    [RelayCommand]
    private void Next()
    {
        if (Index < _steps.Count - 1)
        {
            Index++;
        }
        else
        {
            Closed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Go back a step.
    /// </summary>
    [RelayCommand]
    private void Previous()
    {
        Index = Math.Max(0, Index - 1);
    }

    /// <summary>
    /// Close the tour now.
    /// </summary>
    [RelayCommand]
    private void Skip()
    {
        Closed?.Invoke(this, EventArgs.Empty);
    }
}
