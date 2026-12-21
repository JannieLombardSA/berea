// INITIAL TEXT: a paragraph whose first letter is a large red initial, as in printed books of the 1500s and 1600s.
// Used for the Catechism's answers. The letter's size, font and colour come from the style file.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;

namespace Berea.App.Controls;

/// <summary>
/// A paragraph that opens with a large initial letter.
/// </summary>
public sealed class InitialTextBlock : TextBlock
{
    /// <summary>Defines the <see cref="Paragraph"/> property.</summary>
    public static readonly StyledProperty<string?> ParagraphProperty =
        AvaloniaProperty.Register<InitialTextBlock, string?>(nameof(Paragraph));

    /// <summary>Defines the <see cref="InitialBrush"/> property.</summary>
    public static readonly StyledProperty<IBrush?> InitialBrushProperty =
        AvaloniaProperty.Register<InitialTextBlock, IBrush?>(nameof(InitialBrush));

    /// <summary>Defines the <see cref="InitialFontFamily"/> property.</summary>
    public static readonly StyledProperty<FontFamily?> InitialFontFamilyProperty =
        AvaloniaProperty.Register<InitialTextBlock, FontFamily?>(nameof(InitialFontFamily));

    /// <summary>Defines the <see cref="InitialFontSize"/> property.</summary>
    public static readonly StyledProperty<double> InitialFontSizeProperty =
        AvaloniaProperty.Register<InitialTextBlock, double>(nameof(InitialFontSize), defaultValue: 40);

    /// <summary>Gets or sets the paragraph; its first letter becomes the initial.</summary>
    public string? Paragraph
    {
        get => GetValue(ParagraphProperty);
        set => SetValue(ParagraphProperty, value);
    }

    /// <summary>Gets or sets the initial's colour.</summary>
    public IBrush? InitialBrush
    {
        get => GetValue(InitialBrushProperty);
        set => SetValue(InitialBrushProperty, value);
    }

    /// <summary>Gets or sets the initial's typeface.</summary>
    public FontFamily? InitialFontFamily
    {
        get => GetValue(InitialFontFamilyProperty);
        set => SetValue(InitialFontFamilyProperty, value);
    }

    /// <summary>Gets or sets the initial's size.</summary>
    public double InitialFontSize
    {
        get => GetValue(InitialFontSizeProperty);
        set => SetValue(InitialFontSizeProperty, value);
    }

    /// <summary>
    /// Rebuild the text when the paragraph or the initial's look changes.
    /// </summary>
    /// <param name="change">Which property changed.</param>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ParagraphProperty || change.Property == InitialBrushProperty
            || change.Property == InitialFontFamilyProperty || change.Property == InitialFontSizeProperty)
        {
            Build();
        }
    }

    /// <summary>
    /// Split the paragraph into the initial and the rest, as two runs.
    /// </summary>
    private void Build()
    {
        Inlines ??= [];
        Inlines.Clear();
        if (string.IsNullOrEmpty(Paragraph))
        {
            return;
        }

        Run initial = new(Paragraph[..1]) { FontSize = InitialFontSize, BaselineAlignment = BaselineAlignment.Baseline };
        if (InitialBrush is { } brush)
        {
            initial.Foreground = brush;
        }

        if (InitialFontFamily is { } font)
        {
            initial.FontFamily = font;
        }

        Inlines.Add(initial);
        Inlines.Add(new Run(Paragraph[1..]));
    }
}
