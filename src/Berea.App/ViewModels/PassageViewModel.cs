// PASSAGE: one question and answer as Berea shows it, in the feed and in the reader alike: the Afrikaans, the
// English source on request, the Catechism's own Scripture references (references only, never Bible text) and any
// editorial note. Also the text that goes with a shared picture.

using System.Globalization;
using System.Text;
using Berea.App.Resources;
using Berea.Core.Packs;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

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

    /// <summary>What separates references on screen.</summary>
    private const string ReferenceSeparator = "  ·  ";

    /// <summary>Gets or sets a value indicating whether the English source is shown under the Afrikaans.</summary>
    [ObservableProperty]
    private bool _showEnglish;

    /// <summary>
    /// Prepare a passage for showing.
    /// </summary>
    /// <param name="workTitle">The work's title, e.g. "Die Heidelbergse Kategismus (1563)".</param>
    /// <param name="passage">The passage from its pack.</param>
    public PassageViewModel(string workTitle, Passage passage)
    {
        ArgumentNullException.ThrowIfNull(passage);
        WorkTitle = workTitle;
        Label = string.Format(CultureInfo.CurrentCulture, QuestionFormat, passage.Number);
        Section = passage.Section;
        Question = passage.QuestionAf;
        Answer = passage.AnswerAf;
        QuestionEn = passage.QuestionEn;
        AnswerEn = passage.AnswerEn;
        References = string.Join(ReferenceSeparator, passage.ScriptureRefs);
        Note = passage.NoteAf ?? string.Empty;
        ShareText = BuildShareText(passage);
    }

    /// <summary>Gets the work's title.</summary>
    public string WorkTitle { get; }

    /// <summary>Gets the label, e.g. "Vraag 3".</summary>
    public string Label { get; }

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

    /// <summary>Gets the text that goes with a shared picture, formatted for WhatsApp.</summary>
    public string ShareText { get; }

    /// <summary>
    /// Show or hide the English source.
    /// </summary>
    [RelayCommand]
    private void ToggleEnglish()
    {
        ShowEnglish = !ShowEnglish;
    }

    /// <summary>
    /// Build the shared text: question in bold, the answer, the source in italics, then Berea's name.
    /// </summary>
    /// <param name="passage">The passage.</param>
    /// <returns>The text, e.g. "*Vraag 3: Waaruit ken jy jou ellende?*\n\nUit die wet van God. …".</returns>
    private string BuildShareText(Passage passage)
    {
        StringBuilder text = new();
        text.Append('*').Append(Label).Append(": ").Append(Question).Append("*\n\n");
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
