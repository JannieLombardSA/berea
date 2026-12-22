// LANGUAGES PANEL: holds a passage's Afrikaans and, when asked for, its English. On a narrow screen the two sit one
// under the other, each only as tall as its own text. On a wide card (the style file sets SideBySide) they sit next
// to each other in two equal columns, as tall as the taller of the two. A UniformGrid did this job before, but it
// gives every cell the same height, so on a phone the short English was given the Afrikaans' height and left a large
// empty space under it (issue #8). A hidden child takes no room, so with the English off the Afrikaans fills the
// panel alone.

using System;
using Avalonia;
using Avalonia.Controls;

namespace Berea.App.Controls;

/// <summary>
/// Lays out its visible children one under the other at their own heights, or, with <see cref="SideBySide"/>, in
/// equal columns next to each other.
/// </summary>
public sealed class LanguagesPanel : Panel
{
    /// <summary>Defines the <see cref="SideBySide"/> property.</summary>
    public static readonly StyledProperty<bool> SideBySideProperty =
        AvaloniaProperty.Register<LanguagesPanel, bool>(nameof(SideBySide));

    /// <summary>Defines the <see cref="Spacing"/> property.</summary>
    public static readonly StyledProperty<double> SpacingProperty =
        AvaloniaProperty.Register<LanguagesPanel, double>(nameof(Spacing));

    static LanguagesPanel()
    {
        // A change to either property changes the size the panel asks for, not only where children go.
        AffectsMeasure<LanguagesPanel>(SideBySideProperty, SpacingProperty);
    }

    /// <summary>Gets or sets a value indicating whether the children sit next to each other.</summary>
    public bool SideBySide
    {
        get => GetValue(SideBySideProperty);
        set => SetValue(SideBySideProperty, value);
    }

    /// <summary>Gets or sets the gap between two children, across or down.</summary>
    public double Spacing
    {
        get => GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        int count = VisibleCount();
        if (count == 0)
        {
            return default;
        }

        if (SideBySide)
        {
            // Each column gets an equal share of the width left after the gaps; the panel is as tall as the tallest.
            double columnWidth = ColumnWidth(availableSize.Width, count);
            double tallest = 0;
            double widest = 0;
            foreach (Control child in Children)
            {
                if (!child.IsVisible)
                {
                    continue;
                }

                child.Measure(new Size(columnWidth, availableSize.Height));
                tallest = Math.Max(tallest, child.DesiredSize.Height);
                widest = Math.Max(widest, child.DesiredSize.Width);
            }

            return new Size((widest * count) + (Spacing * (count - 1)), tallest);
        }

        // One under the other: the full width each, and the heights add up.
        double height = 0;
        double width = 0;
        foreach (Control child in Children)
        {
            if (!child.IsVisible)
            {
                continue;
            }

            child.Measure(new Size(availableSize.Width, double.PositiveInfinity));
            height += child.DesiredSize.Height;
            width = Math.Max(width, child.DesiredSize.Width);
        }

        return new Size(width, height + (Spacing * (count - 1)));
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        int count = VisibleCount();
        double offset = 0;
        double columnWidth = ColumnWidth(finalSize.Width, count);
        foreach (Control child in Children)
        {
            if (!child.IsVisible)
            {
                continue;
            }

            if (SideBySide)
            {
                child.Arrange(new Rect(offset, 0, columnWidth, finalSize.Height));
                offset += columnWidth + Spacing;
            }
            else
            {
                child.Arrange(new Rect(0, offset, finalSize.Width, child.DesiredSize.Height));
                offset += child.DesiredSize.Height + Spacing;
            }
        }

        return finalSize;
    }

    /// <summary>The width of one column when the children sit side by side.</summary>
    /// <param name="width">The panel's whole width.</param>
    /// <param name="count">How many children are visible.</param>
    /// <returns>The column width, never below zero.</returns>
    private double ColumnWidth(double width, int count)
    {
        if (count == 0 || double.IsInfinity(width))
        {
            return double.PositiveInfinity;
        }

        return Math.Max(0, (width - (Spacing * (count - 1))) / count);
    }

    /// <summary>Counts the children that take part in the layout.</summary>
    /// <returns>The number of visible children.</returns>
    private int VisibleCount()
    {
        int count = 0;
        foreach (Control child in Children)
        {
            if (child.IsVisible)
            {
                count++;
            }
        }

        return count;
    }
}
