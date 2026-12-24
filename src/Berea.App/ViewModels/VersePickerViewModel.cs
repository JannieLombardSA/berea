// VERSE PICKER: for a part of a scroll made of many short verses (the Athanasian Creed), one Deel button opens this
// list instead of a button on every verse. The reader ticks the verses to share, and they go out together on one
// letter, headed with the verses chosen, e.g. "Athanasius, verse 3–7" (tester's request, 24 December 2026).

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Text;
using Berea.App.Feed;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Berea.App.ViewModels;

/// <summary>
/// The verses of one part of a scroll, to choose from and share together on one letter.
/// </summary>
public sealed partial class VersePickerViewModel : ViewModelBase
{
    /// <summary>The singular word for a verse in a label, e.g. "Athanasius, vers 3".</summary>
    private const string VerseWord = "vers ";

    /// <summary>The plural used when a letter carries more than one verse, e.g. "Athanasius, verse 3–7".</summary>
    private const string VersesWord = "verse ";

    /// <summary>The work's title, for the letter's foot and the shared words.</summary>
    private readonly string _workTitle;

    /// <summary>What the scroll's letters say about the work; null if the shelf file has none.</summary>
    private readonly LetterSource? _look;

    /// <summary>Closes the picker; given by the reader that opened it.</summary>
    private readonly Action _close;

    /// <summary>
    /// Gets or sets the letter for the verses now ticked; null while none is ticked.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasChoice))]
    private LetterViewModel? _letter;

    /// <summary>
    /// Prepare the picker for one part of a scroll.
    /// </summary>
    /// <param name="section">The part's heading, e.g. "Geloofsbelydenis van Athanasius".</param>
    /// <param name="workTitle">The work's title.</param>
    /// <param name="passages">The part's passages, in order.</param>
    /// <param name="look">What the scroll's letters say about the work; null if none.</param>
    /// <param name="close">What closes the picker.</param>
    public VersePickerViewModel(
        string section,
        string workTitle,
        IEnumerable<PassageViewModel> passages,
        LetterSource? look,
        Action close)
    {
        ArgumentNullException.ThrowIfNull(passages);
        ArgumentNullException.ThrowIfNull(close);
        Section = section;
        _workTitle = workTitle;
        _look = look;
        _close = close;
        Choices = new ObservableCollection<VerseChoiceViewModel>(
            passages.Select(passage => new VerseChoiceViewModel(passage.Label, passage.Answer)));
        foreach (VerseChoiceViewModel choice in Choices)
        {
            choice.PropertyChanged += OnChoiceChanged;
        }
    }

    /// <summary>Gets the part's heading, shown over the list.</summary>
    public string Section { get; }

    /// <summary>Gets the verses to choose from.</summary>
    public ObservableCollection<VerseChoiceViewModel> Choices { get; }

    /// <summary>Gets a value indicating whether any verse is ticked, so there is something to share.</summary>
    public bool HasChoice => Letter is not null;

    /// <summary>
    /// Put the chosen labels together as one heading: a run of verses becomes a range and "vers" becomes "verse",
    /// e.g. "Athanasius, vers 3", "Athanasius, vers 4" and "Athanasius, vers 5" give "Athanasius, verse 3–5".
    /// Labels that are not numbered alike are simply listed.
    /// </summary>
    /// <param name="labels">The chosen labels, in order.</param>
    /// <returns>The heading.</returns>
    public static string HeadingOf(IReadOnlyList<string> labels)
    {
        ArgumentNullException.ThrowIfNull(labels);
        if (labels.Count == 1)
        {
            return labels[0];
        }

        // Every label must be the same words followed by a number, or there is no range to make.
        List<(string Prefix, int Number)> parts = [];
        foreach (string label in labels)
        {
            int start = label.Length;
            while (start > 0 && char.IsAsciiDigit(label[start - 1]))
            {
                start--;
            }

            if (start == label.Length || !int.TryParse(label[start..], NumberStyles.None, CultureInfo.InvariantCulture, out int number))
            {
                return string.Join("; ", labels);
            }

            parts.Add((label[..start], number));
        }

        string prefix = parts[0].Prefix;
        if (parts.Any(part => part.Prefix != prefix))
        {
            return string.Join("; ", labels);
        }

        if (prefix.EndsWith(VerseWord, StringComparison.Ordinal))
        {
            prefix = string.Concat(prefix.AsSpan(0, prefix.Length - VerseWord.Length), VersesWord);
        }

        // Runs of following numbers become ranges: 3, 4, 5, 9 gives "3–5, 9".
        StringBuilder numbers = new();
        int index = 0;
        while (index < parts.Count)
        {
            int first = parts[index].Number;
            int last = first;
            while (index + 1 < parts.Count && parts[index + 1].Number == last + 1)
            {
                index++;
                last = parts[index].Number;
            }

            if (numbers.Length > 0)
            {
                numbers.Append(", ");
            }

            numbers.Append(first.ToString(CultureInfo.InvariantCulture));
            if (last != first)
            {
                numbers.Append('–').Append(last.ToString(CultureInfo.InvariantCulture));
            }

            index++;
        }

        return prefix + numbers;
    }

    /// <summary>
    /// Tick every verse.
    /// </summary>
    [RelayCommand]
    private void ChooseAll()
    {
        SetAll(true);
    }

    /// <summary>
    /// Untick every verse.
    /// </summary>
    [RelayCommand]
    private void ChooseNone()
    {
        SetAll(false);
    }

    /// <summary>
    /// Close the picker.
    /// </summary>
    [RelayCommand]
    private void Close()
    {
        _close();
    }

    /// <summary>
    /// Tick or untick every verse, making the letter once at the end rather than for each verse.
    /// </summary>
    /// <param name="chosen">Whether the verses are ticked.</param>
    private void SetAll(bool chosen)
    {
        foreach (VerseChoiceViewModel choice in Choices)
        {
            choice.PropertyChanged -= OnChoiceChanged;
            choice.IsChosen = chosen;
            choice.PropertyChanged += OnChoiceChanged;
        }

        MakeLetter();
    }

    /// <summary>
    /// A verse was ticked or unticked: make the letter again.
    /// </summary>
    /// <param name="sender">The verse.</param>
    /// <param name="e">Which property changed.</param>
    private void OnChoiceChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(VerseChoiceViewModel.IsChosen))
        {
            MakeLetter();
        }
    }

    /// <summary>
    /// Make the letter for the ticked verses: their texts one under the other, under one heading.
    /// </summary>
    private void MakeLetter()
    {
        List<VerseChoiceViewModel> chosen = [.. Choices.Where(choice => choice.IsChosen)];
        Letter = chosen.Count == 0
            ? null
            : new LetterViewModel(
                _workTitle,
                HeadingOf([.. chosen.Select(choice => choice.Label)]),
                string.Join('\n', chosen.Select(choice => choice.Text)),
                _look);
    }
}

/// <summary>
/// One verse in the picker.
/// </summary>
public sealed partial class VerseChoiceViewModel : ViewModelBase
{
    /// <summary>
    /// Gets or sets a value indicating whether the verse is ticked to share.
    /// </summary>
    [ObservableProperty]
    private bool _isChosen;

    /// <summary>
    /// Prepare a verse.
    /// </summary>
    /// <param name="label">Its label, e.g. "Athanasius, vers 3".</param>
    /// <param name="text">Its text.</param>
    public VerseChoiceViewModel(string label, string text)
    {
        Label = label;
        Text = text;
    }

    /// <summary>Gets the verse's label.</summary>
    public string Label { get; }

    /// <summary>Gets the verse's text.</summary>
    public string Text { get; }
}
