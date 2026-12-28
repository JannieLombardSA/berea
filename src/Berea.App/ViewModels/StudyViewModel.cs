// ONDERSOEK (the study tab): the works that can be studied, the study opened last, and the study pages themselves.
// Its home lists one card per work (Services/StudyCatalog); a work opens its list of studies; a study opens its page
// (StudyUnitViewModel). Back goes from a study to its work and from a work to the home, like the Biblioteek.

using System.Globalization;
using System.Text;
using Berea.App.Resources;
using Berea.App.Services;
using Berea.Core.Notes;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Berea.App.ViewModels;

/// <summary>
/// The study tab.
/// </summary>
public sealed partial class StudyViewModel : ViewModelBase
{
    /// <summary>"{0} studies · {1} done".</summary>
    private static readonly CompositeFormat CountFormat = CompositeFormat.Parse(Strings.Study_WorkCount);

    /// <summary>The page over the home: a work's list of studies or a study; null on the home itself.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsHome))]
    private ViewModelBase? _page;

    /// <summary>The studies.</summary>
    private readonly StudyCatalog _catalog;

    /// <summary>The marks made while studying.</summary>
    private readonly StudyProgress _progress;

    /// <summary>The notes.</summary>
    private readonly NoteBook _notes;

    /// <summary>
    /// Create the tab.
    /// </summary>
    /// <param name="catalog">The studies.</param>
    /// <param name="progress">The marks made while studying.</param>
    /// <param name="notes">The person's notes.</param>
    public StudyViewModel(StudyCatalog catalog, StudyProgress progress, NoteBook notes)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(progress);
        ArgumentNullException.ThrowIfNull(notes);
        _catalog = catalog;
        _progress = progress;
        _notes = notes;
        Works = [.. catalog.Paths.Select(path => new StudyWorkViewModel(path, progress, OpenUnit))];
        Refresh();
    }

    /// <summary>Gets the works that can be studied.</summary>
    public IReadOnlyList<StudyWorkViewModel> Works { get; }

    /// <summary>Gets a value indicating whether the home shows (no work or study open).</summary>
    public bool IsHome => Page is null;

    /// <summary>Gets the study opened last, offered on the home to carry on with; null before any.</summary>
    public StudyUnit? Continue { get; private set; }

    /// <summary>Gets a value indicating whether there is a study to carry on with.</summary>
    public bool HasContinue => Continue is not null;

    /// <summary>Gets the line under "Gaan voort": the work and the section.</summary>
    public string ContinueLine => Continue is null ? string.Empty : Continue.WorkTitle + " · " + Continue.Section;

    /// <summary>
    /// Open a study by its work and section, e.g. from a card's Bestudeer button.
    /// </summary>
    /// <param name="packId">The work's pack id.</param>
    /// <param name="section">The section.</param>
    /// <returns>True when there is such a study.</returns>
    public bool Open(string packId, string section)
    {
        StudyUnit? unit = _catalog.Find(StudyCatalog.KeyOf(packId, section));
        if (unit is null)
        {
            return false;
        }

        OpenUnit(unit);
        return true;
    }

    /// <summary>
    /// Whether a section of a work can be studied (it has passages with references).
    /// </summary>
    /// <param name="packId">The work's pack id.</param>
    /// <param name="section">The section.</param>
    /// <returns>True when there is such a study.</returns>
    public bool CanStudy(string packId, string section)
    {
        return _catalog.Find(StudyCatalog.KeyOf(packId, section)) is not null;
    }

    /// <summary>
    /// Leave whatever study is open, saving its note, and show the home. Used when another tab is chosen and when
    /// the app is locked, so no note is left on screen.
    /// </summary>
    public void Close()
    {
        if (Page is StudyUnitViewModel open)
        {
            open.SaveNow();
        }

        Page = null;
    }

    /// <summary>
    /// Go back one step: from a study to its work, from a work to the home.
    /// </summary>
    [RelayCommand]
    private void Back()
    {
        if (Page is StudyUnitViewModel unit)
        {
            unit.SaveNow();
            Page = Works.FirstOrDefault(work => work.PackId == unit.Unit.PackId);
        }
        else
        {
            Page = null;
        }
    }

    /// <summary>
    /// Open a work's list of studies.
    /// </summary>
    /// <param name="work">The work.</param>
    [RelayCommand]
    private void OpenWork(StudyWorkViewModel work)
    {
        Page = work;
    }

    /// <summary>
    /// Carry on with the study opened last.
    /// </summary>
    [RelayCommand]
    private void OpenContinue()
    {
        if (Continue is not null)
        {
            OpenUnit(Continue);
        }
    }

    /// <summary>
    /// Show a study's page, saving the note of any study open before it.
    /// </summary>
    /// <param name="unit">The study.</param>
    private void OpenUnit(StudyUnit unit)
    {
        if (Page is StudyUnitViewModel open)
        {
            open.SaveNow();
        }

        _progress.SetLastStudy(unit.Key);
        Page = new StudyUnitViewModel(unit, _progress, _notes, _catalog.Next(unit), OpenUnit);
    }

    /// <summary>
    /// When a page closes, bring the home and the works' counts up to date.
    /// </summary>
    /// <param name="value">The new page.</param>
    partial void OnPageChanged(ViewModelBase? value)
    {
        Refresh();
    }

    /// <summary>
    /// Bring the counts and the "carry on" card up to date.
    /// </summary>
    private void Refresh()
    {
        foreach (StudyWorkViewModel work in Works)
        {
            work.Refresh();
        }

        Continue = _progress.LastStudy is { } last ? _catalog.Find(last) : null;
        OnPropertyChanged(nameof(Continue));
        OnPropertyChanged(nameof(HasContinue));
        OnPropertyChanged(nameof(ContinueLine));
    }

    /// <summary>
    /// The line under a work: how many studies and how many done.
    /// </summary>
    /// <param name="count">Studies in the work.</param>
    /// <param name="done">Studies marked done.</param>
    /// <returns>The line.</returns>
    internal static string CountLine(int count, int done)
    {
        return string.Format(CultureInfo.CurrentCulture, CountFormat, count, done);
    }
}

/// <summary>
/// One work in the study tab, and the list of its studies.
/// </summary>
public sealed partial class StudyWorkViewModel : ViewModelBase
{
    /// <summary>The marks made while studying.</summary>
    private readonly StudyProgress _progress;

    /// <summary>
    /// Create the work's card and list.
    /// </summary>
    /// <param name="path">The work's studies.</param>
    /// <param name="progress">The marks made while studying.</param>
    /// <param name="open">Opens a study.</param>
    public StudyWorkViewModel(StudyPath path, StudyProgress progress, Action<StudyUnit> open)
    {
        ArgumentNullException.ThrowIfNull(path);
        _progress = progress;
        PackId = path.PackId;
        Title = path.Title;
        Units = [.. path.Units.Select(unit => new StudyUnitItemViewModel(unit, open))];
        Refresh();
    }

    /// <summary>Gets the work's pack id.</summary>
    public string PackId { get; }

    /// <summary>Gets the work's title.</summary>
    public string Title { get; }

    /// <summary>Gets the work's studies.</summary>
    public IReadOnlyList<StudyUnitItemViewModel> Units { get; }

    /// <summary>Gets the line under the title: how many studies, how many done.</summary>
    public string CountLine { get; private set; } = string.Empty;

    /// <summary>Gets how far through the work the person is, from 0 to 1, for the progress bar.</summary>
    public double Fraction { get; private set; }

    /// <summary>
    /// Bring the done marks and the counts up to date.
    /// </summary>
    public void Refresh()
    {
        int done = 0;
        foreach (StudyUnitItemViewModel unit in Units)
        {
            unit.IsDone = _progress.IsDone(unit.Unit.Key);
            done += unit.IsDone ? 1 : 0;
        }

        CountLine = StudyViewModel.CountLine(Units.Count, done);
        Fraction = Units.Count == 0 ? 0 : (double)done / Units.Count;
        OnPropertyChanged(nameof(CountLine));
        OnPropertyChanged(nameof(Fraction));
    }
}

/// <summary>
/// One study in a work's list.
/// </summary>
/// <param name="unit">The study.</param>
/// <param name="open">Opens it.</param>
public sealed partial class StudyUnitItemViewModel(StudyUnit unit, Action<StudyUnit> open) : ViewModelBase
{
    /// <summary>Whether the study is marked done.</summary>
    [ObservableProperty]
    private bool _isDone;

    /// <summary>Gets the study.</summary>
    public StudyUnit Unit { get; } = unit;

    /// <summary>Gets the section's name, e.g. "Sondag 1".</summary>
    public string Title => Unit.Section;

    /// <summary>
    /// Open the study.
    /// </summary>
    [RelayCommand]
    private void Open()
    {
        open(Unit);
    }
}
