// STEP-BY-STEP GUIDE: the short step-by-step guide shown the first time Waterpoort opens, one step at a time: an icon
// from the app, a title and a sentence or two. It can be skipped at any step, and opened again from Instellings. After
// an update the pop-up on what changed offers only the steps that are new since the notes last seen ("Wys my hoe").

using System.Globalization;
using System.Text;
using Berea.App.Feed;
using Berea.App.Resources;
using Berea.App.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Berea.App.ViewModels;

/// <summary>
/// The first-start guide.
/// </summary>
public sealed partial class GuideViewModel : ViewModelBase
{
    /// <summary>"{0} van {1}", prepared once.</summary>
    private static readonly CompositeFormat PositionFormat = CompositeFormat.Parse(Strings.Guide_Position);

    /// <summary>The steps, in order.</summary>
    private readonly IReadOnlyList<GuideStepSource> _steps;

    /// <summary>Gets or sets the step showing, counted from 0.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IconKey), nameof(Title), nameof(Text), nameof(Position), nameof(IsFirst),
        nameof(NextLabel))]
    private int _index;

    /// <summary>
    /// Start the guide at its first step.
    /// </summary>
    /// <param name="file">The steps.</param>
    /// <param name="newerThan">Show only the steps brought by update notes newer than this one; 0 for every step.</param>
    public GuideViewModel(GuideFile file, int newerThan = 0)
    {
        ArgumentNullException.ThrowIfNull(file);
        List<GuideStepSource> newer = [.. file.Steps.Where(step => step.Since > newerThan)];

        // A new installation, or nothing newer: the whole guide rather than an empty one.
        _steps = newerThan <= 0 || newer.Count == 0 ? file.Steps : newer;
    }

    /// <summary>
    /// Whether any step of the guide is newer than an update note, so the pop-up after an update offers them.
    /// </summary>
    /// <param name="file">The steps.</param>
    /// <param name="note">The newest note seen before the update.</param>
    /// <returns>True when at least one step came after that note.</returns>
    public static bool HasStepsNewerThan(GuideFile file, int note)
    {
        ArgumentNullException.ThrowIfNull(file);
        return file.Steps.Any(step => step.Since > note);
    }

    /// <summary>Raised when the guide is finished or skipped.</summary>
    public event EventHandler? Closed;

    /// <summary>
    /// Gets the name of the step's icon in the style file, e.g. "IconFeed"; the view looks it up
    /// (ResourceKeyConverter), so this view model never touches the UI framework.
    /// </summary>
    public string IconKey => _steps[Index].Icon;

    /// <summary>Gets the step's title.</summary>
    public string Title => Words.Get(_steps[Index].Words + "_Title");

    /// <summary>Gets the step's text.</summary>
    public string Text => Words.Get(_steps[Index].Words + "_Text");

    /// <summary>Gets e.g. "3 van 8".</summary>
    public string Position => string.Format(CultureInfo.CurrentCulture, PositionFormat, Index + 1, _steps.Count);

    /// <summary>Gets a value indicating whether this is the first step (no "Terug").</summary>
    public bool IsFirst => Index == 0;

    /// <summary>Gets "Volgende", or "Begin" on the last step.</summary>
    public string NextLabel => Index == _steps.Count - 1 ? Strings.Guide_Done : Strings.Guide_Next;

    /// <summary>
    /// Go to the next step; after the last, close the guide.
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
    /// Close the guide now.
    /// </summary>
    [RelayCommand]
    private void Skip()
    {
        Closed?.Invoke(this, EventArgs.Empty);
    }
}
