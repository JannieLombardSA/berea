// CATECHISM CARD: one question and answer from a pack. The question appears first, then the answer; the English
// source can be shown underneath so readers can check the translation themselves.

using System.Globalization;
using System.Text;
using Berea.App.Resources;
using Berea.Core.Packs;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Berea.App.ViewModels;

/// <summary>
/// A feed card showing one question and answer.
/// </summary>
public sealed partial class CatechismCardViewModel : CardViewModel
{
    /// <summary>
    /// The words-file pattern for the question label, e.g. "Vraag {0}", read once.
    /// </summary>
    private static readonly CompositeFormat QuestionFormat = CompositeFormat.Parse(Strings.Card_Question);

    /// <summary>
    /// Gets or sets a value indicating whether the question and answer have appeared.
    /// </summary>
    [ObservableProperty]
    private bool _isRevealed;

    /// <summary>
    /// Gets or sets a value indicating whether the English source is shown under the Afrikaans.
    /// </summary>
    [ObservableProperty]
    private bool _showEnglish;

    /// <summary>
    /// Create the card for one passage.
    /// </summary>
    /// <param name="workTitle">The title of the work, e.g. "Die Heidelbergse Kategismus (1563)".</param>
    /// <param name="passage">The question and answer to show.</param>
    public CatechismCardViewModel(string workTitle, Passage passage)
    {
        ArgumentNullException.ThrowIfNull(passage);
        WorkTitle = workTitle;
        QuestionLabel = string.Format(CultureInfo.CurrentCulture, QuestionFormat, passage.Number);
        Section = passage.Section;
        Question = passage.QuestionAf;
        Answer = passage.AnswerAf;
        QuestionEn = passage.QuestionEn;
        AnswerEn = passage.AnswerEn;
    }

    /// <summary>Gets the title of the work.</summary>
    public string WorkTitle { get; }

    /// <summary>Gets the label above the question, e.g. "Vraag 1".</summary>
    public string QuestionLabel { get; }

    /// <summary>Gets the section the question falls under, e.g. "Sondag 1".</summary>
    public string Section { get; }

    /// <summary>Gets the question in Afrikaans.</summary>
    public string Question { get; }

    /// <summary>Gets the answer in Afrikaans.</summary>
    public string Answer { get; }

    /// <summary>Gets the question in the English source.</summary>
    public string QuestionEn { get; }

    /// <summary>Gets the answer in the English source.</summary>
    public string AnswerEn { get; }

    /// <summary>
    /// Show or hide the English source.
    /// </summary>
    [RelayCommand]
    private void ToggleEnglish()
    {
        ShowEnglish = !ShowEnglish;
    }

    /// <summary>
    /// Let the question and answer appear; the style file decides how (fade and rise, or at once).
    /// </summary>
    protected override void OnActivated()
    {
        IsRevealed = true;
    }

    /// <summary>
    /// Hide the question and answer again, so they appear afresh next time.
    /// </summary>
    protected override void OnDeactivated()
    {
        IsRevealed = false;
    }
}
