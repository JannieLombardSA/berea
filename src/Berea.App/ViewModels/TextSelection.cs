// TEXT SELECTION: the sentences a reader has chosen with a long press, to copy or share just those (the bar at the foot
// of the screen, Views/ShellView). Whole sentences of one passage at a time: a long press in another passage starts a
// new choice there, so what is shared always comes from one place, with that place named under it. Sentences that do
// not follow one another are joined with " … ", so nobody reads a gap as the author's own words.
//
// One choice for the whole app, made by the shell (ShellViewModel) and found by the text controls through Current,
// because those controls are made by XAML and cannot be handed it, as ShareButton.Service is set once.

using System.Text;
using Berea.App.Resources;
using Berea.Core.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Berea.App.ViewModels;

/// <summary>
/// The chosen sentences of one passage.
/// </summary>
public sealed partial class TextSelection : ViewModelBase
{
    /// <summary>What stands between chosen sentences that do not follow one another.</summary>
    private const string Gap = " … ";

    /// <summary>The indexes of the chosen sentences, in the paragraph's order.</summary>
    private readonly SortedSet<int> _chosen = [];

    /// <summary>The paragraph's sentences.</summary>
    private IReadOnlyList<SentenceSpan> _sentences = [];

    /// <summary>The paragraph the sentences are chosen from.</summary>
    private string _paragraph = string.Empty;

    /// <summary>Gets or sets where the chosen sentences come from, e.g. "Calvyn: Institusie, Boek 1 · Afdeling 1".</summary>
    [ObservableProperty]
    private string _source = string.Empty;

    /// <summary>Gets the one choice the app's text controls work with; set by the shell.</summary>
    public static TextSelection? Current { get; internal set; }

    /// <summary>Raised whenever a sentence is chosen or let go, so the text controls draw their marks again.</summary>
    public event EventHandler? Changed;

    /// <summary>Gets what the sentences are chosen from (a passage); null when nothing is chosen.</summary>
    public object? Owner { get; private set; }

    /// <summary>Gets the passage's letter, when it is a scroll's; a shared card is then a letter with the chosen words.</summary>
    public LetterViewModel? Letter { get; private set; }

    /// <summary>Gets a value indicating whether any sentence is chosen (the bar shows).</summary>
    public bool HasSelection => _chosen.Count > 0;

    /// <summary>Gets the chosen sentences as one text, " … " where sentences in between were left out.</summary>
    public string Text
    {
        get
        {
            StringBuilder text = new();
            int previous = -2;
            foreach (int index in _chosen)
            {
                if (text.Length > 0)
                {
                    text.Append(index == previous + 1 ? " " : Gap);
                }

                SentenceSpan span = _sentences[index];
                text.Append(_paragraph, span.Start, span.Length);
                previous = index;
            }

            return text.ToString();
        }
    }

    /// <summary>
    /// Gets the text that is copied or shared: the chosen words between quotation marks, where they come from, and
    /// Waterpoort's name, formatted for WhatsApp.
    /// </summary>
    public string ShareText => new StringBuilder()
        .Append('“').Append(Text).Append("”\n\n")
        .Append('_').Append(Source).Append("_\n\n")
        .Append(Strings.Share_Attribution).ToString();

    /// <summary>
    /// Choose the sentence at a character of a paragraph, or let it go if it was chosen. A passage other than the one
    /// chosen from starts a new choice.
    /// </summary>
    /// <param name="owner">The passage the paragraph belongs to.</param>
    /// <param name="paragraph">The paragraph.</param>
    /// <param name="source">Where the paragraph comes from, shown on the bar and under shared words.</param>
    /// <param name="letter">The passage's letter, for a scroll's passage; otherwise null.</param>
    /// <param name="index">The index of a character in the sentence.</param>
    public void Toggle(object owner, string paragraph, string source, LetterViewModel? letter, int index)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(paragraph);
        if (!ReferenceEquals(owner, Owner) || paragraph != _paragraph)
        {
            _chosen.Clear();
            Owner = owner;
            _paragraph = paragraph;
            _sentences = Sentences.Split(paragraph);
            Letter = letter;
            Source = source ?? string.Empty;
        }

        int sentence = SentenceAt(index);
        if (sentence < 0)
        {
            return;
        }

        if (!_chosen.Remove(sentence))
        {
            _chosen.Add(sentence);
        }

        if (_chosen.Count == 0)
        {
            Owner = null;
            Letter = null;
        }

        Announce();
    }

    /// <summary>
    /// The chosen sentences of a paragraph, for its text control to mark.
    /// </summary>
    /// <param name="owner">The passage the control shows.</param>
    /// <param name="paragraph">The paragraph the control shows.</param>
    /// <returns>Where the chosen sentences stand; none when this paragraph has none chosen.</returns>
    public IReadOnlyList<SentenceSpan> ChosenIn(object? owner, string? paragraph)
    {
        if (owner is null || !ReferenceEquals(owner, Owner) || paragraph != _paragraph)
        {
            return [];
        }

        return [.. _chosen.Select(index => _sentences[index])];
    }

    /// <summary>
    /// Let every sentence go (the bar's ×, the back button, leaving the screen).
    /// </summary>
    [RelayCommand]
    public void Clear()
    {
        if (!HasSelection && Owner is null)
        {
            return;
        }

        _chosen.Clear();
        Owner = null;
        Letter = null;
        Announce();
    }

    /// <summary>
    /// The index of the sentence a character belongs to.
    /// </summary>
    /// <param name="index">The character's index.</param>
    /// <returns>The sentence's index; -1 when the character lies between sentences or outside the paragraph.</returns>
    private int SentenceAt(int index)
    {
        for (int sentence = 0; sentence < _sentences.Count; sentence++)
        {
            if (_sentences[sentence].Contains(index))
            {
                return sentence;
            }
        }

        // A press on the space just after a sentence's stop counts as that sentence.
        for (int sentence = _sentences.Count - 1; sentence >= 0; sentence--)
        {
            if (index >= _sentences[sentence].End && index <= _sentences[sentence].End + 1)
            {
                return sentence;
            }
        }

        return -1;
    }

    /// <summary>
    /// Tell the bar and the text controls that the choice changed.
    /// </summary>
    private void Announce()
    {
        OnPropertyChanged(nameof(HasSelection));
        OnPropertyChanged(nameof(Text));
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
