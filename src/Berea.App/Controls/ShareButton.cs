// SHARE BUTTON ("Deel"): makes a picture of a card exactly as it looks (parchment, fonts, colours) and shares it
// with the card's text: on Android through the share sheet, on the desktop by copying the picture to the
// clipboard. While the picture is taken, the card's buttons are hidden and Waterpoort's name is shown at the bottom
// (style classes "capturing" and "captureOnly" in the style file). A passage on a scroll has no card around it: there the
// button is given a letter, and the picture is that letter (Views/LetterView), drawn just outside the window.
//
// This is view code, not view-model code, because only the view can draw a control into a picture. The platform's
// share service is given to the button once at start-up (App.axaml.cs), as views are created by XAML.

using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Berea.App.Resources;
using Berea.App.ViewModels;
using Berea.App.Views;
using Berea.Core.Platform;
using IconShape = Avalonia.Controls.Shapes.Path;

namespace Berea.App.Controls;

/// <summary>
/// A button that shares a picture of a card.
/// </summary>
public class ShareButton : Button
{
    /// <summary>Defines the <see cref="Target"/> property.</summary>
    public static readonly StyledProperty<Control?> TargetProperty =
        AvaloniaProperty.Register<ShareButton, Control?>(nameof(Target));

    /// <summary>Defines the <see cref="WordsOnly"/> property.</summary>
    public static readonly StyledProperty<bool> WordsOnlyProperty =
        AvaloniaProperty.Register<ShareButton, bool>(nameof(WordsOnly));

    /// <summary>Defines the <see cref="ShareText"/> property.</summary>
    public static readonly StyledProperty<string?> ShareTextProperty =
        AvaloniaProperty.Register<ShareButton, string?>(nameof(ShareText));

    /// <summary>Defines the <see cref="Letter"/> property.</summary>
    public static readonly StyledProperty<LetterViewModel?> LetterProperty =
        AvaloniaProperty.Register<ShareButton, LetterViewModel?>(nameof(Letter));

    /// <summary>
    /// The picture's resolution: 2.5 times the screen's logical pixels, so text stays sharp in WhatsApp.
    /// </summary>
    private const double PictureScale = 2.5;

    /// <summary>How far left of the window a letter is put while it is drawn: more than its own width.</summary>
    private const double OffScreen = 10_000;

    /// <summary>The resolution of one logical pixel, in dots per inch.</summary>
    private const double LogicalDpi = 96;

    /// <summary>
    /// The narrowest a card is laid out for its picture, in logical pixels: a phone's card at the usual text size. At
    /// Groot or Groter, or in a narrow window, the card on screen is narrower than this; its picture is laid out at
    /// this width instead, so a shared card always looks like a card and not like a narrow strip.
    /// </summary>
    private const double PictureMinWidth = 360;

    /// <summary>
    /// The widths a letter may be laid out at, in logical pixels, narrowest first. A long passage takes the first
    /// width at which the letter is no taller than <see cref="LetterMaxAspect"/> times its width, so it stays a
    /// letter rather than a strip; the widest is used however long the text is.
    /// </summary>
    private static readonly double[] LetterWidths = [540, 640, 760, 900];

    /// <summary>How many times taller than wide a letter may be before a wider one is tried.</summary>
    private const double LetterMaxAspect = 1.9;

    /// <summary>
    /// Gets or sets the platform's share service. Set once at start-up; until then the button copies to the
    /// clipboard, as on the desktop.
    /// </summary>
    public static IShareService? Service { get; set; }

    /// <summary>
    /// Gets or sets the control to take a picture of. Left empty, the button takes the card it sits in: the nearest
    /// enclosing control with the class "card" (a CardFrame). So a view needs no extra wiring to share its card.
    /// </summary>
    public Control? Target
    {
        get => GetValue(TargetProperty);
        set => SetValue(TargetProperty, value);
    }

    /// <summary>Gets or sets the card's text, formatted for WhatsApp, which goes with the picture.</summary>
    public string? ShareText
    {
        get => GetValue(ShareTextProperty);
        set => SetValue(ShareTextProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether only <see cref="ShareText"/> is shared, without a picture (the
    /// invitation to Waterpoort in Instellings). Where there is no share menu the words are copied instead.
    /// </summary>
    public bool WordsOnly
    {
        get => GetValue(WordsOnlyProperty);
        set => SetValue(WordsOnlyProperty, value);
    }

    /// <summary>
    /// Gets or sets the letter to share instead of a card, with its own caption. Only the passages on a scroll have one.
    /// </summary>
    public LetterViewModel? Letter
    {
        get => GetValue(LetterProperty);
        set => SetValue(LetterProperty, value);
    }

    /// <summary>
    /// Create the button with its icon, the sealed letter, and its name "Deel" for screen readers and as a tooltip,
    /// so a view only says what to share.
    /// </summary>
    public ShareButton()
    {
        IconShape icon = new() { Classes = { "icon" } };
        icon.Bind(IconShape.DataProperty, icon.GetResourceObservable("IconShare"));
        Content = icon;
        AutomationProperties.SetName(this, Strings.Card_Share);
        ToolTip.SetTip(this, Strings.Card_Share);
    }

    /// <summary>Gets the type used for styling: a share button looks like any other button of its class.</summary>
    protected override Type StyleKeyOverride => typeof(Button);

    /// <summary>
    /// Take the picture and share it when the button is pressed.
    /// </summary>
    protected override async void OnClick()
    {
        base.OnClick();
        if (WordsOnly)
        {
            await ShareWordsAsync(this, ShareText ?? string.Empty).ConfigureAwait(true);
            return;
        }

        Control? target = Target ?? EnclosingCard();
        if (Letter is null && target is null)
        {
            return;
        }

        try
        {
            IsEnabled = false;
            using RenderTargetBitmap? picture = Letter is { } letter ? DrawLetter(this, letter) : Capture(target!);
            if (picture is null)
            {
                ShowMessage(this, Strings.Share_Failed);
                return;
            }

            await SharePictureAsync(this, picture, Letter?.Caption ?? ShareText ?? string.Empty).ConfigureAwait(true);
        }
        catch (IOException)
        {
            // The picture could not be written (for example a full phone): nothing is shared, and nothing breaks.
            ShowMessage(this, Strings.Share_Failed);
        }
        finally
        {
            IsEnabled = true;
        }
    }

    /// <summary>
    /// Share words alone: the share menu where there is one, otherwise the clipboard. Also used by the bar for chosen
    /// sentences (Views/ShellView).
    /// </summary>
    /// <param name="anchor">The control that asked, under which a message shows.</param>
    /// <param name="text">The words.</param>
    /// <returns>A task that finishes when the words are shared or copied.</returns>
    internal static async Task ShareWordsAsync(Control anchor, string text)
    {
        if (Service is not null && await Service.ShareTextAsync(text).ConfigureAwait(true))
        {
            return;
        }

        await CopyWordsAsync(anchor, text, Strings.Share_CopiedWords).ConfigureAwait(true);
    }

    /// <summary>
    /// Copy words to the clipboard and say so under the control that asked.
    /// </summary>
    /// <param name="anchor">The control that asked.</param>
    /// <param name="text">The words.</param>
    /// <param name="message">What to say once they are copied.</param>
    /// <returns>A task that finishes when the words are copied.</returns>
    internal static async Task CopyWordsAsync(Control anchor, string text, string message)
    {
        ArgumentNullException.ThrowIfNull(anchor);
        IClipboard? clipboard = TopLevel.GetTopLevel(anchor)?.Clipboard;
        if (clipboard is not null)
        {
            await clipboard.SetTextAsync(text).ConfigureAwait(true);
            ShowMessage(anchor, message);
        }
    }

    /// <summary>
    /// Find the card this button sits in.
    /// </summary>
    /// <returns>The nearest enclosing control with the class "card"; null if there is none.</returns>
    private Control? EnclosingCard()
    {
        for (StyledElement? parent = Parent; parent is not null; parent = parent.Parent)
        {
            if (parent is Control card && card.Classes.Contains("card"))
            {
                return card;
            }
        }

        return null;
    }

    /// <summary>
    /// Write the picture to a PNG file and hand it to the share service, or copy it to the clipboard.
    /// </summary>
    /// <param name="anchor">The control that asked, under which a message shows.</param>
    /// <param name="picture">The picture.</param>
    /// <param name="text">The text that goes with it.</param>
    /// <returns>A task that finishes when the picture has been handed over.</returns>
    internal static async Task SharePictureAsync(Control anchor, RenderTargetBitmap picture, string text)
    {
        ArgumentNullException.ThrowIfNull(anchor);
        ArgumentNullException.ThrowIfNull(picture);
        if (Service is not null)
        {
            Directory.CreateDirectory(Service.PictureFolder);
            string path = Path.Combine(Service.PictureFolder, "waterpoort-kaartjie.png");
            picture.Save(path, PngBitmapEncoderOptions.Default);
            if (await Service.ShareAsync(text, path).ConfigureAwait(true))
            {
                return;
            }
        }

        IClipboard? clipboard = TopLevel.GetTopLevel(anchor)?.Clipboard;
        if (clipboard is not null)
        {
            await clipboard.SetBitmapAsync(picture).ConfigureAwait(true);
            ShowMessage(anchor, Strings.Share_Copied);
        }
    }

    /// <summary>
    /// Draw a letter. A control has its styles only while it is in a window, so the letter is put in the window's
    /// overlay for the moment it takes to draw it, beyond the window's edge where nobody sees it.
    /// </summary>
    /// <param name="anchor">A control in the window to draw in.</param>
    /// <param name="letter">The letter.</param>
    /// <returns>The picture; null if the window has no overlay to draw it in.</returns>
    internal static RenderTargetBitmap? DrawLetter(Visual anchor, LetterViewModel letter) =>
        DrawAside(anchor, new LetterView { DataContext = letter }, FitLetter);

    /// <summary>
    /// Draw a view that is never on screen (a letter, a card of chosen words): it is put in the window's overlay, where
    /// it has its styles, for the moment it takes to draw it, beyond the window's edge where nobody sees it.
    /// </summary>
    /// <param name="anchor">A control in the window to draw in.</param>
    /// <param name="view">The view.</param>
    /// <param name="fit">Lays the view out at the size it is drawn.</param>
    /// <returns>The picture; null if the window has no overlay to draw it in.</returns>
    internal static RenderTargetBitmap? DrawAside(Visual anchor, Control view, Action<Control> fit)
    {
        ArgumentNullException.ThrowIfNull(fit);
        OverlayLayer? overlay = OverlayLayer.GetOverlayLayer(anchor);
        if (overlay is null)
        {
            return null;
        }

        Canvas.SetLeft(view, -OffScreen);
        overlay.Children.Add(view);
        try
        {
            overlay.UpdateLayout();
            fit(view);
            return Draw(view);
        }
        finally
        {
            overlay.Children.Remove(view);
        }
    }

    /// <summary>
    /// Lay a view out at a fixed width and whatever height its text needs.
    /// </summary>
    /// <param name="view">The view, already in the window's overlay.</param>
    /// <param name="width">The width, in logical pixels.</param>
    internal static void FitWidth(Control view, double width)
    {
        ArgumentNullException.ThrowIfNull(view);
        view.Width = width;
        view.Measure(new Size(width, double.PositiveInfinity));
        view.Arrange(new Rect(new Point(Canvas.GetLeft(view), 0), view.DesiredSize));
    }

    /// <summary>
    /// Lay a letter out to fit its whole text, in width and in length. The overlay it is drawn in is only as tall
    /// as the window, and cut a long letter off at the screen's foot (tester's report, 24 December 2026: the Nicene
    /// Creed stopped mid-sentence). So the letter is laid out here with no limit on its height, at the narrowest of
    /// <see cref="LetterWidths"/> that keeps it no taller than <see cref="LetterMaxAspect"/> times its width.
    /// </summary>
    /// <param name="view">The letter, already in the window's overlay so that it has its styles.</param>
    internal static void FitLetter(Control view)
    {
        ArgumentNullException.ThrowIfNull(view);
        foreach (double width in LetterWidths)
        {
            view.Width = width;
            view.Measure(new Size(width, double.PositiveInfinity));
            if (view.DesiredSize.Height <= width * LetterMaxAspect)
            {
                break;
            }
        }

        view.Arrange(new Rect(new Point(Canvas.GetLeft(view), 0), view.DesiredSize));
    }

    /// <summary>
    /// Draw the target as it would look shared: buttons hidden, Waterpoort's name shown, laid out at least
    /// <see cref="PictureMinWidth"/> wide.
    /// </summary>
    /// <param name="target">The control to take a picture of.</param>
    /// <returns>The picture.</returns>
    internal static RenderTargetBitmap Capture(Control target)
    {
        target.Classes.Add("capturing");
        try
        {
            // Hiding the buttons changes the card's height: lay it out again before drawing, at least the width of a
            // phone's card. Its own layout comes back afterwards (InvalidateMeasure below).
            // Layout sizes include the card's margin, its bounds do not: the margin is added so the card keeps its
            // width instead of losing the margin each time.
            Thickness margin = target.Margin;
            double width = Math.Max(target.Bounds.Width, PictureMinWidth) + margin.Left + margin.Right;
            Point slot = new(target.Bounds.X - margin.Left, target.Bounds.Y - margin.Top);
            target.Measure(new Size(width, double.PositiveInfinity));
            target.Arrange(new Rect(slot, new Size(width, target.DesiredSize.Height)));

            return Draw(target);
        }
        finally
        {
            target.Classes.Remove("capturing");
            target.InvalidateMeasure();
        }
    }

    /// <summary>
    /// Draw a control that is laid out into a picture.
    /// </summary>
    /// <remarks>
    /// The picture is made at the screen's ordinary resolution and the control is painted into it enlarged, through a
    /// brush that shows the control. A picture made at a higher resolution instead (2.5 times 96 dots per inch) drew
    /// the card's frame at the right size but everything inside it 2.5 times too large, so the shared card showed
    /// only its top-left corner, with the words cut off on the right (tester's report, 24 December 2026).
    /// </remarks>
    /// <param name="control">The control.</param>
    /// <returns>The picture, <see cref="PictureScale"/> times the control's size.</returns>
    private static RenderTargetBitmap Draw(Control control)
    {
        Size area = control.Bounds.Size;
        PixelSize size = new(
            (int)Math.Ceiling(area.Width * PictureScale),
            (int)Math.Ceiling(area.Height * PictureScale));
        RenderTargetBitmap picture = new(size, new Vector(LogicalDpi, LogicalDpi));
        VisualBrush look = new(control)
        {
            Stretch = Stretch.None,
            AlignmentX = AlignmentX.Left,
            AlignmentY = AlignmentY.Top,
        };
        using (DrawingContext canvas = picture.CreateDrawingContext())
        using (canvas.PushTransform(Matrix.CreateScale(PictureScale, PictureScale)))
        {
            canvas.FillRectangle(look, new Rect(area));
        }

        return picture;
    }

    /// <summary>
    /// Show a short message under a control, for example that the picture was copied.
    /// </summary>
    /// <param name="anchor">The control.</param>
    /// <param name="message">The message.</param>
    internal static void ShowMessage(Control anchor, string message)
    {
        Flyout flyout = new() { Content = new TextBlock { Text = message, Classes = { "body" } } };
        flyout.ShowAt(anchor);
    }
}
