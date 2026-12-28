// PASSAGE: one question and answer as Berea shows it, in the feed and in the reader alike: the Afrikaans, the
// English source on request, the Catechism's own Scripture references (references only, never Bible text) and any
// editorial note. Also the text that goes with a shared picture.

using System.Globalization;
using System.Text;
using Berea.App.Resources;
using Berea.App.Services;
using Berea.Core.Packs;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;

namespace Berea.App.ViewModels;

/// <summary>
/// One question and answer, ready to show.
/// </summary>
public sealed partial class PassageViewModel : ViewModelBase
{
    /// <summary>"Vraag {0}", prepared once.</summary>
    private static readonly CompositeFormat QuestionFormat = CompositeFormat.Parse(Strings.Card_Question);

    /// <summary>"Slaan na: {0}", prepared once.</summary>
    private static readonly CompositeFormat LookUpFormat = CompositeFormat.Parse(Strings.Share_LookUp);

    /// <summary>"{0} · Engels", prepared once.</summary>
    private static readonly CompositeFormat EnglishFormat = CompositeFormat.Parse(Strings.Scroll_English);

    /// <summary>What separates references on screen. The spaces before the dot do not break, so a line never starts
    /// with a dot.</summary>
    private const string ReferenceSeparator = "\u00A0\u00A0·  ";

    /// <summary>A space that never breaks a line, between the parts of one reference.</summary>
    private const char NoBreakSpace = '\u00A0';

    /// <summary>Gets or sets a value indicating whether the English source is shown under the Afrikaans.</summary>
    [ObservableProperty]
    private bool _showEnglish;

    /// <summary>The marked passages, shared by every view.</summary>
    private readonly Bookmarks _bookmarks;

    /// <summary>This passage's bookmark key.</summary>
    private readonly string _key;

    /// <summary>
    /// Prepare a passage for showing.
    /// </summary>
    /// <param name="packId">The pack the passage comes from, e.g. "heidelberg".</param>
    /// <param name="workTitle">The work's title, e.g. "Die Heidelbergse Kategismus (1563)".</param>
    /// <param name="passage">The passage from its pack.</param>
    /// <param name="bookmarks">The marked passages.</param>
    public PassageViewModel(string packId, string workTitle, Passage passage, Bookmarks bookmarks)
    {
        ArgumentNullException.ThrowIfNull(passage);
        ArgumentNullException.ThrowIfNull(bookmarks);
        _bookmarks = bookmarks;
        _key = Bookmarks.KeyOf(packId, passage);

        // When this passage is marked or unmarked anywhere (the feed, the reader, search), show it here too.
        WeakReferenceMessenger.Default.Register<PassageViewModel, BookmarkChanged>(this, static (self, changed) =>
        {
            if (changed.Key == self._key)
            {
                self.OnPropertyChanged(nameof(IsMarked));
                self.OnPropertyChanged(nameof(MarkLabel));
            }
        });
        WorkTitle = workTitle;
        Label = LabelOf(passage);
        Section = passage.Section;
        Question = passage.QuestionAf;
        Answer = passage.AnswerAf;
        QuestionEn = passage.QuestionEn;
        AnswerEn = passage.AnswerEn;
        // Inside a reference the spaces do not break ("1 Kor. 6:11" stays on one line); the lines break only between
        // references (display check, 24 December 2026).
        References = string.Join(ReferenceSeparator, passage.ScriptureRefs.Select(reference => reference.Replace(' ', NoBreakSpace)));
        Note = passage.NoteAf ?? string.Empty;
        ShareText = BuildShareText(passage);
    }

    /// <summary>Gets a value indicating whether the reader has marked this passage.</summary>
    public bool IsMarked => _bookmarks.Contains(_key);

    /// <summary>Gets the bookmark button's label: "Boekmerk", or "Gemerk" once marked.</summary>
    public string MarkLabel => IsMarked ? Strings.Card_Bookmarked : Strings.Card_Bookmark;

    /// <summary>Gets the work's title.</summary>
    public string WorkTitle { get; }

    /// <summary>Gets the label, e.g. "Vraag 3" or "Artikel 7".</summary>
    public string Label { get; }

    /// <summary>Gets a value indicating whether the passage has a question (a catechism) above its text.</summary>
    public bool HasQuestion => Question.Length > 0;

    /// <summary>Gets a value indicating whether the English source has a question above its text.</summary>
    public bool HasQuestionEn => QuestionEn.Length > 0;

    /// <summary>Gets the section, e.g. "Sondag 2".</summary>
    public string Section { get; }

    /// <summary>Gets the question in Afrikaans.</summary>
    public string Question { get; }

    /// <summary>Gets the answer in Afrikaans.</summary>
    public string Answer { get; }

    /// <summary>Gets the question in the English source.</summary>
    public string QuestionEn { get; }

    /// <summary>Gets the answer in the English source.</summary>
    public string AnswerEn { get; }

    /// <summary>Gets the Scripture references to look up, e.g. "Rom. 3:20  ·  Gal. 3:10"; empty when none.</summary>
    public string References { get; }

    /// <summary>Gets a value indicating whether there are references to show.</summary>
    public bool HasReferences => References.Length > 0;

    /// <summary>Gets the editorial note; empty when there is none.</summary>
    public string Note { get; }

    /// <summary>Gets a value indicating whether there is a note to show.</summary>
    public bool HasNote => Note.Length > 0;

    /// <summary>Gets a value indicating whether this is the work's first passage, which the scroll heads with the title.</summary>
    public bool IsFirst { get; init; }

    /// <summary>
    /// Gets the passage as the letter a scroll shares; null where passages are shown on cards, and for a verse of a
    /// part shared through the verse picker.
    /// </summary>
    public LetterViewModel? Letter { get; init; }

    /// <summary>Gets a value indicating whether the passage has a Deel button of its own.</summary>
    public bool CanShareAlone => Letter is not null;

    /// <summary>
    /// Gets what opens the verse picker for the passage's part; set only on the first passage of a part whose verses
    /// are shared together (the Athanasian Creed), which carries the part's one Deel button.
    /// </summary>
    public IRelayCommand? ShareVersesCommand { get; init; }

    /// <summary>Gets a value indicating whether the passage carries its part's Deel button.</summary>
    public bool CanShareVerses => ShareVersesCommand is not null;

    /// <summary>Gets the heading over the English on a scroll, e.g. "Stelling 2 · Engels".</summary>
    public string EnglishLabel => string.Format(CultureInfo.CurrentCulture, EnglishFormat, Label);

    /// <summary>Gets the text that goes with a shared picture, formatted for WhatsApp.</summary>
    public string ShareText { get; }

    /// <summary>
    /// Gets the command that opens this passage's study in Ondersoek (the card's Bestudeer button); null where there
    /// is none (the reader, search, or a section without Scripture references), and the button is then hidden.
    /// </summary>
    public IRelayCommand? StudyCommand { get; init; }

    /// <summary>Gets a value indicating whether this passage can be studied in Ondersoek.</summary>
    public bool CanStudy => StudyCommand is not null;

    /// <summary>
    /// Gets where the passage stands, as one line under words chosen from it (TextSelection): the work, the section
    /// and the passage, e.g. "Calvyn: Institusie …, Boek 1, hoofstuk 1 · Afdeling 1". The section is left out where
    /// it says no more than the label, and the label where the section already ends with it ("Boek 1: Oorsig").
    /// </summary>
    public string SourceLine => Section.Length == 0 || Section == Label
        ? $"{WorkTitle} · {Label}"
        : Section.EndsWith(Label, StringComparison.Ordinal) ? $"{WorkTitle}, {Section}" : $"{WorkTitle}, {Section} · {Label}";

    /// <summary>
    /// What a passage is called: its own label from the pack, or "Vraag" and its number for a catechism, whose
    /// packs have no labels.
    /// </summary>
    /// <param name="passage">The passage.</param>
    /// <returns>The label, e.g. "Vraag 3" or "Artikel 7".</returns>
    public static string LabelOf(Passage passage)
    {
        ArgumentNullException.ThrowIfNull(passage);
        return passage.LabelAf.Length > 0
            ? passage.LabelAf
            : string.Format(CultureInfo.CurrentCulture, QuestionFormat, passage.Number);
    }

    /// <summary>
    /// Show or hide the English source.
    /// </summary>
    [RelayCommand]
    private void ToggleEnglish()
    {
        ShowEnglish = !ShowEnglish;
    }

    /// <summary>
    /// Mark the passage, or remove its mark.
    /// </summary>
    [RelayCommand]
    private void ToggleMark()
    {
        _bookmarks.Toggle(_key);
    }

    /// <summary>
    /// Build the shared text: the label and question in bold, the text, the source in italics, then Berea's name.
    /// </summary>
    /// <param name="passage">The passage.</param>
    /// <returns>The text, e.g. "*Vraag 3: Waaruit ken jy jou ellende?*\n\nUit die wet van God. …".</returns>
    private string BuildShareText(Passage passage)
    {
        StringBuilder text = new();
        text.Append('*').Append(Label);
        if (HasQuestion)
        {
            text.Append(": ").Append(Question);
        }

        text.Append("*\n\n");
        text.Append(Answer).Append("\n\n");
        text.Append('_').Append(WorkTitle).Append(", ").Append(Section).Append("_\n");
        if (passage.ScriptureRefs.Count > 0)
        {
            text.Append('_')
                .Append(string.Format(CultureInfo.CurrentCulture, LookUpFormat, string.Join("; ", passage.ScriptureRefs)))
                .Append("_\n");
        }

        text.Append('\n').Append(Strings.Share_Attribution);
        return text.ToString();
    }
}
