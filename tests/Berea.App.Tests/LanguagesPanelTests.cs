// LANGUAGES PANEL TESTS: the Afrikaans and English of a passage sit one under the other at their own heights on a
// phone, so a short English text leaves no empty space under it (issue #8), and side by side on a wide card.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Berea.App.Controls;

namespace Berea.App.Tests;

/// <summary>
/// Tests for <see cref="LanguagesPanel"/>.
/// </summary>
public sealed class LanguagesPanelTests
{
    /// <summary>
    /// One under the other, the panel is exactly as tall as both children together, not twice the taller one.
    /// </summary>
    [AvaloniaFact]
    public void StackedChildrenKeepTheirOwnHeights()
    {
        LanguagesPanel panel = Build(sideBySide: false);
        panel.Measure(new Size(400, double.PositiveInfinity));
        panel.Arrange(new Rect(panel.DesiredSize));

        Assert.Equal(300 + 60, panel.DesiredSize.Height);
        Assert.Equal(60, panel.Children[1].Bounds.Height);
        Assert.Equal(300, panel.Children[1].Bounds.Top);
    }

    /// <summary>
    /// Side by side, each child gets half the width and the panel is as tall as the taller child.
    /// </summary>
    [AvaloniaFact]
    public void SideBySideSharesTheWidth()
    {
        LanguagesPanel panel = Build(sideBySide: true);
        panel.Measure(new Size(800, double.PositiveInfinity));
        panel.Arrange(new Rect(0, 0, 800, panel.DesiredSize.Height));

        Assert.Equal(300, panel.DesiredSize.Height);
        Assert.Equal(400, panel.Children[1].Bounds.Left);
        Assert.Equal(400, panel.Children[1].Bounds.Width);
    }

    /// <summary>
    /// With the English hidden, the Afrikaans alone sets the panel's height.
    /// </summary>
    [AvaloniaFact]
    public void HiddenEnglishTakesNoRoom()
    {
        LanguagesPanel panel = Build(sideBySide: false);
        panel.Children[1].IsVisible = false;
        panel.Measure(new Size(400, double.PositiveInfinity));

        Assert.Equal(300, panel.DesiredSize.Height);
    }

    /// <summary>
    /// A panel with a tall first child (the Afrikaans) and a short second one (the English).
    /// </summary>
    /// <param name="sideBySide">Whether the children sit next to each other.</param>
    /// <returns>The panel.</returns>
    private static LanguagesPanel Build(bool sideBySide)
    {
        LanguagesPanel panel = new() { SideBySide = sideBySide };
        panel.Children.Add(new Border { Height = 300 });
        panel.Children.Add(new Border { Height = 60 });
        return panel;
    }
}
