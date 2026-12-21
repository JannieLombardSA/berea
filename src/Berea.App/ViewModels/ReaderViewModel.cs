// READER: the Catechism Sondag by Sondag, with the English source, the Scripture references and the notes. Berea
// remembers the Sondag that was open last, so the reader carries on where the user left off.

using System.Globalization;
using System.Text;
using Berea.App.Resources;
using Berea.App.Services;
using Berea.Core.Packs;
using Berea.Core.Settings;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Berea.App.ViewModels;

/// <summary>
/// The Catechism reader.
/// </summary>
public sealed partial class ReaderViewModel : ViewModelBase
{
    /// <summary>The marked passages.</summary>
    private readonly Bookmarks _bookmarks;

    /// <summary>"{0} van {1}", prepared once.</summary>
    private static readonly CompositeFormat PositionFormat = CompositeFormat.Parse(Strings.Feed_Position);

    /// <summary>The Catechism's passages, grouped by Sondag in order.</summary>
    private readonly List<IGrouping<string, Passage>> _sections;

    /// <summary>The Catechism's title.</summary>
    private readonly string _title;

    /// <summary>Where the reading position is kept.</summary>
    private readonly SettingsStore _settings;

    /// <summary>Gets or sets the index of the Sondag being read.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Section), nameof(Position))]
    [NotifyCanExecuteChangedFor(nameof(PreviousCommand), nameof(NextCommand))]
    private int _index;

    /// <summary>
    /// Create the reader at the Sondag read last.
    /// </summary>
    /// <param name="catechism">The Catechism.</param>
    /// <param name="settings">Where the reading position is kept.</param>
    /// <param name="bookmarks">The marked passages.</param>
    public ReaderViewModel(CatechismSource catechism, SettingsStore settings, Bookmarks bookmarks)
    {
        ArgumentNullException.ThrowIfNull(bookmarks);
        _bookmarks = bookmarks;
        ArgumentNullException.ThrowIfNull(catechism);
        ArgumentNullException.ThrowIfNull(settings);
        _title = catechism.Title;
        _settings = settings;
        _sections = catechism.Passages.GroupBy(passage => passage.Section).ToList();
        _index = Math.Max(0, IndexOf(settings.Load().CatechismSection));
        _passages = MakePassages();
    }

    /// <summary>Gets the Catechism's title.</summary>
    public string Title => _title;

    /// <summary>Gets the Sondag being read, e.g. "Sondag 3"; empty if the Catechism is missing.</summary>
    public string Section => _sections.Count == 0 ? string.Empty : _sections[Index].Key;

    /// <summary>Gets every Sondag's name in order, for the list beside the text on wide windows.</summary>
    public IReadOnlyList<string> Sections => _sections.Select(section => section.Key).ToList();

    /// <summary>Gets the position, e.g. "3 van 6".</summary>
    public string Position => string.Format(CultureInfo.CurrentCulture, PositionFormat, Index + 1, _sections.Count);

    /// <summary>
    /// Gets the Sondag's questions and answers. Made once per Sondag (when the Sondag changes), so the screen and
    /// anything else asking get the same passages, and nothing is rebuilt each time the list is read.
    /// </summary>
    [ObservableProperty]
    private IReadOnlyList<PassageViewModel> _passages = [];

    /// <summary>
    /// Open a Sondag by name; an unknown name leaves the reader where it is.
    /// </summary>
    /// <param name="section">The Sondag, e.g. "Sondag 3".</param>
    public void OpenSection(string section)
    {
        int found = IndexOf(section);
        if (found >= 0)
        {
            Index = found;
        }
    }

    /// <summary>
    /// Remember the Sondag being read, so the reader opens there next time.
    /// </summary>
    /// <param name="value">The new index.</param>
    partial void OnIndexChanged(int value)
    {
        Passages = MakePassages();
        _settings.Save(_settings.Load() with { CatechismSection = Section });
    }

    /// <summary>
    /// Make the view models for the current Sondag's questions and answers.
    /// </summary>
    /// <returns>The passages; empty if the Catechism is missing.</returns>
    private List<PassageViewModel> MakePassages()
    {
        return _sections.Count == 0
            ? []
            : _sections[Index].Select(passage => new PassageViewModel(CatechismSource.PackId, _title, passage, _bookmarks)).ToList();
    }

    /// <summary>Go to the previous Sondag.</summary>
    [RelayCommand(CanExecute = nameof(CanGoPrevious))]
    private void Previous()
    {
        Index--;
    }

    /// <summary>Go to the next Sondag.</summary>
    [RelayCommand(CanExecute = nameof(CanGoNext))]
    private void Next()
    {
        Index++;
    }

    /// <summary>Whether there is a Sondag before this one.</summary>
    /// <returns>True when this is not the first Sondag.</returns>
    private bool CanGoPrevious()
    {
        return Index > 0;
    }

    /// <summary>Whether there is a Sondag after this one.</summary>
    /// <returns>True when this is not the last Sondag.</returns>
    private bool CanGoNext()
    {
        return Index < _sections.Count - 1;
    }

    /// <summary>
    /// Find a Sondag's index.
    /// </summary>
    /// <param name="section">The Sondag's name; null finds nothing.</param>
    /// <returns>Its index, or -1 if there is no such Sondag.</returns>
    private int IndexOf(string? section)
    {
        for (int i = 0; i < _sections.Count; i++)
        {
            if (_sections[i].Key == section)
            {
                return i;
            }
        }

        return -1;
    }
}
