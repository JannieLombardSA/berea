// MARKED TEXT: a text block that shows search snippets, with every matched word in bold on a light background.
// The search marks matches with two control characters (SearchHit.MarkStart and MarkEnd); this control turns the
// marked parts into bold runs and never shows the marks themselves.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using Berea.Core.Search;

namespace Berea.App.Controls;

/// <summary>
/// A text block for search snippets with marked matches.
/// </summary>
public sealed class MarkedTextBlock : TextBlock
{
    /// <summary>
    /// Defines the <see cref="MarkedText"/> property.
    /// </summary>
    public static readonly StyledProperty<string?> MarkedTextProperty =
        AvaloniaProperty.Register<MarkedTextBlock, string?>(nameof(MarkedText));

    /// <summary>
    /// Defines the <see cref="MarkBackground"/> property.
    /// </summary>
    public static readonly StyledProperty<IBrush?> MarkBackgroundProperty =
        AvaloniaProperty.Register<MarkedTextBlock, IBrush?>(nameof(MarkBackground));

    /// <summary>
    /// Gets or sets the snippet, with matches between <see cref="SearchHit.MarkStart"/> and
    /// <see cref="SearchHit.MarkEnd"/>.
    /// </summary>
    public string? MarkedText
    {
        get => GetValue(MarkedTextProperty);
        set => SetValue(MarkedTextProperty, value);
    }

    /// <summary>
    /// Gets or sets the background behind a matched word; set in the style file.
    /// </summary>
    public IBrush? MarkBackground
    {
        get => GetValue(MarkBackgroundProperty);
        set => SetValue(MarkBackgroundProperty, value);
    }

    /// <summary>
    /// Rebuild the text whenever the snippet or the mark colour changes.
    /// </summary>
    /// <param name="change">Which property changed.</param>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == MarkedTextProperty || change.Property == MarkBackgroundProperty)
        {
            Rebuild();
        }
    }

    /// <summary>
    /// Split the snippet at its marks: plain parts become plain runs, marked parts bold runs.
    /// </summary>
    private void Rebuild()
    {
        InlineCollection inlines = [];
        string text = MarkedText ?? string.Empty;
        int position = 0;
        while (position < text.Length)
        {
            int start = text.IndexOf(SearchHit.MarkStart, position);
            if (start < 0)
            {
                inlines.Add(new Run(text[position..]));
                break;
            }

            if (start > position)
            {
                inlines.Add(new Run(text[position..start]));
            }

            // A start mark without an end mark would only come from a damaged snippet: mark to the end.
            int end = text.IndexOf(SearchHit.MarkEnd, start + 1);
            int stop = end < 0 ? text.Length : end;
            inlines.Add(new Run(text[(start + 1)..stop]) { FontWeight = FontWeight.Bold, Background = MarkBackground });
            position = end < 0 ? text.Length : end + 1;
        }

        Inlines = inlines;
    }
}
