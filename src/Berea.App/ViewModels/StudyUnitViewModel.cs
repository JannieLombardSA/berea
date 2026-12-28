// ONE STUDY (Ondersoek): a section of a work, studied in four steps, all from what the work itself says:
//   1. the question (where the work asks one), to answer for yourself first;
//   2. its Scripture references, to read in your own Bible and tick off (references only, never Bible text);
//   3. the work's own answer, hidden until asked for (shown at once where the work asks no question);
//   4. your own notes, kept on the device only and encrypted (Berea.Core/Notes/NoteBook).
// At the end the study can be marked done, and the next one opened.

using System.Globalization;
using System.Text;
using Berea.App.Resources;
using Berea.App.Services;
using Berea.Core.Notes;
using Berea.Core.Packs;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Berea.App.ViewModels;

/// <summary>
/// The page of one study.
/// </summary>
public sealed partial class StudyUnitViewModel : ViewModelBase
{
    /// <summary>How long after the last key press a note is saved, so it is not written on every letter.</summary>
    private static readonly TimeSpan SaveDelay = TimeSpan.FromSeconds(1.5);

    /// <summary>The note's text, as typed.</summary>
    [ObservableProperty]
    private string _note;

    /// <summary>Whether the study is marked done.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DoneLabel))]
    private bool _isDone;

    /// <summary>The marks made while studying.</summary>
    private readonly StudyProgress _progress;

    /// <summary>The notes.</summary>
    private readonly NoteBook _notes;

    /// <summary>The study after this one, or null after the last.</summary>
    private readonly StudyUnit? _next;

    /// <summary>Opens another study.</summary>
    private readonly Action<StudyUnit> _open;

    /// <summary>Cancels a save that is waiting, when another key is pressed first.</summary>
    private CancellationTokenSource? _pendingSave;

    /// <summary>The note as last saved, so an unchanged note is not written again.</summary>
    private string _saved;

    /// <summary>
    /// Create the page.
    /// </summary>
    /// <param name="unit">The study.</param>
    /// <param name="progress">The marks made while studying.</param>
    /// <param name="notes">The person's notes.</param>
    /// <param name="next">The study after this one, or null.</param>
    /// <param name="open">Opens another study.</param>
    public StudyUnitViewModel(StudyUnit unit, StudyProgress progress, NoteBook notes, StudyUnit? next, Action<StudyUnit> open)
    {
        ArgumentNullException.ThrowIfNull(unit);
        ArgumentNullException.ThrowIfNull(progress);
        ArgumentNullException.ThrowIfNull(notes);
        Unit = unit;
        _progress = progress;
        _notes = notes;
        _next = next;
        _open = open;
        IReadOnlySet<string> read = progress.ReferencesRead(unit.Key);
        Passages = [.. unit.Passages.Select(passage => new StudyPassageViewModel(passage, read, SetReferenceRead))];
        NotesAvailable = notes.IsAvailable;
        _saved = NotesAvailable ? notes.Get(unit.Key) : string.Empty;
        _note = _saved;
        _isDone = progress.IsDone(unit.Key);
    }

    /// <summary>Gets the study.</summary>
    public StudyUnit Unit { get; }

    /// <summary>Gets the work's title.</summary>
    public string WorkTitle => Unit.WorkTitle;

    /// <summary>Gets the section's name, e.g. "Sondag 1".</summary>
    public string Title => Unit.Section;

    /// <summary>Gets the passages.</summary>
    public IReadOnlyList<StudyPassageViewModel> Passages { get; }

    /// <summary>Gets a value indicating whether the notes could be opened on this device.</summary>
    public bool NotesAvailable { get; }

    /// <summary>Gets the done button's words.</summary>
    public string DoneLabel => IsDone ? Strings.Study_Done : Strings.Study_MarkDone;

    /// <summary>Gets a value indicating whether there is a study after this one.</summary>
    public bool HasNext => _next is not null;

    /// <summary>
    /// Save the note now if it changed, for example when the page is left.
    /// </summary>
    public void SaveNow()
    {
        _pendingSave?.Cancel();
        Save();
    }

    /// <summary>
    /// Save the note a moment after typing stops.
    /// </summary>
    /// <param name="value">The note as typed.</param>
    partial void OnNoteChanged(string value)
    {
        _pendingSave?.Cancel();
        _pendingSave?.Dispose();
        CancellationTokenSource waiting = new();
        _pendingSave = waiting;
        _ = SaveLaterAsync(waiting.Token);
    }

    /// <summary>
    /// Wait, then save, unless another key press came first.
    /// </summary>
    /// <param name="cancel">Cancelled by the next key press.</param>
    /// <returns>A task that ends once saved or cancelled.</returns>
    private async Task SaveLaterAsync(CancellationToken cancel)
    {
        try
        {
            await Task.Delay(SaveDelay, cancel).ConfigureAwait(true);
            Save();
        }
        catch (OperationCanceledException)
        {
            // Another key press: that one saves.
        }
    }

    /// <summary>
    /// Write the note if it changed. A failed write leaves the note on screen, to be saved at the next change.
    /// </summary>
    private void Save()
    {
        string text = Note;
        if (!NotesAvailable || text == _saved)
        {
            return;
        }

        try
        {
            if (_notes.Set(Unit.Key, text))
            {
                _saved = text;
            }
        }
        catch (IOException)
        {
            // The storage is full or busy: the note stays on screen and is tried again at the next change.
        }
        catch (UnauthorizedAccessException)
        {
            // As above.
        }
    }

    /// <summary>
    /// Tick a reference off, or take the tick away.
    /// </summary>
    /// <param name="reference">The reference.</param>
    /// <param name="read">True for read.</param>
    private void SetReferenceRead(string reference, bool read)
    {
        _progress.SetReferenceRead(Unit.Key, reference, read);
    }

    /// <summary>
    /// Mark the study done, or open again.
    /// </summary>
    [RelayCommand]
    private void ToggleDone()
    {
        IsDone = !IsDone;
        _progress.SetDone(Unit.Key, IsDone);
    }

    /// <summary>
    /// Open the next study in the work.
    /// </summary>
    [RelayCommand]
    private void OpenNext()
    {
        if (_next is not null)
        {
            SaveNow();
            _open(_next);
        }
    }
}

/// <summary>
/// One passage in a study: its question, references and answer.
/// </summary>
public sealed partial class StudyPassageViewModel : ViewModelBase
{
    /// <summary>"{0} of {1} read".</summary>
    private static readonly CompositeFormat ReadFormat = CompositeFormat.Parse(Strings.Study_RefsRead);

    /// <summary>Whether the answer shows.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAnswerHidden))]
    private bool _isAnswerShown;

    /// <summary>
    /// Create the passage.
    /// </summary>
    /// <param name="passage">The passage.</param>
    /// <param name="read">The references already ticked in this study.</param>
    /// <param name="setRead">Saves a tick.</param>
    public StudyPassageViewModel(Passage passage, IReadOnlySet<string> read, Action<string, bool> setRead)
    {
        ArgumentNullException.ThrowIfNull(passage);
        ArgumentNullException.ThrowIfNull(read);
        Label = PassageViewModel.LabelOf(passage);
        Question = passage.QuestionAf;
        Answer = passage.AnswerAf;

        // Where the work asks no question there is nothing to answer first, so the text shows at once.
        _isAnswerShown = !HasQuestion;
        References = [.. passage.ScriptureRefs.Select(reference => new StudyReferenceViewModel(
            reference,
            read.Contains(reference),
            (text, isRead) =>
            {
                setRead(text, isRead);
                OnPropertyChanged(nameof(ReadLine));
            }))];
    }

    /// <summary>Gets the passage's label, e.g. "Vraag 1" or "Artikel 3".</summary>
    public string Label { get; }

    /// <summary>Gets the work's question, or an empty text where it asks none.</summary>
    public string Question { get; }

    /// <summary>Gets a value indicating whether the work asks a question here.</summary>
    public bool HasQuestion => Question.Length > 0;

    /// <summary>Gets the work's answer or text.</summary>
    public string Answer { get; }

    /// <summary>Gets a value indicating whether the answer is still hidden.</summary>
    public bool IsAnswerHidden => !IsAnswerShown;

    /// <summary>Gets the Scripture references.</summary>
    public IReadOnlyList<StudyReferenceViewModel> References { get; }

    /// <summary>Gets the line after "Lees in jou Bybel": how many of the references are ticked.</summary>
    public string ReadLine => string.Format(
        CultureInfo.CurrentCulture, ReadFormat, References.Count(reference => reference.IsRead), References.Count);

    /// <summary>
    /// Show the answer.
    /// </summary>
    [RelayCommand]
    private void ShowAnswer()
    {
        IsAnswerShown = true;
    }
}

/// <summary>
/// One Scripture reference in a study, ticked off once read in the person's own Bible.
/// </summary>
public sealed partial class StudyReferenceViewModel : ViewModelBase
{
    /// <summary>"Mark {0} as read".</summary>
    private static readonly CompositeFormat MarkFormat = CompositeFormat.Parse(Strings.Study_RefMark);

    /// <summary>Whether it is ticked.</summary>
    [ObservableProperty]
    private bool _isRead;

    /// <summary>Saves the tick.</summary>
    private readonly Action<string, bool> _setRead;

    /// <summary>
    /// Create the reference.
    /// </summary>
    /// <param name="text">The reference, e.g. "Rom. 3:20".</param>
    /// <param name="isRead">Whether it was ticked before.</param>
    /// <param name="setRead">Saves a tick.</param>
    public StudyReferenceViewModel(string text, bool isRead, Action<string, bool> setRead)
    {
        Text = text;
        _isRead = isRead;
        _setRead = setRead;
    }

    /// <summary>Gets the reference.</summary>
    public string Text { get; }

    /// <summary>Gets the screen-reader name of its button.</summary>
    public string Name => string.Format(CultureInfo.CurrentCulture, MarkFormat, Text);

    /// <summary>
    /// Tick it, or take the tick away.
    /// </summary>
    [RelayCommand]
    private void Toggle()
    {
        IsRead = !IsRead;
        _setRead(Text, IsRead);
    }
}
