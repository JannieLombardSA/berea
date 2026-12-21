// SHARE BUTTON ("Deel"): makes a picture of a card exactly as it looks (parchment, fonts, colours) and shares it
// with the card's text: on Android through the share sheet, on the desktop by copying the picture to the
// clipboard. While the picture is taken, the card's buttons are hidden and Berea's name is shown at the bottom
// (style classes "capturing" and "captureOnly" in the style file).
//
// This is view code, not view-model code, because only the view can draw a control into a picture. The platform's
// share service is given to the button once at start-up (App.axaml.cs), as views are created by XAML.

using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Berea.App.Resources;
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

    /// <summary>Defines the <see cref="ShareText"/> property.</summary>
    public static readonly StyledProperty<string?> ShareTextProperty =
        AvaloniaProperty.Register<ShareButton, string?>(nameof(ShareText));

    /// <summary>
    /// The picture's resolution: 2.5 times the screen's logical pixels, so text stays sharp in WhatsApp.
    /// </summary>
    private const double PictureScale = 2.5;

    /// <summary>The resolution of one logical pixel, in dots per inch.</summary>
    private const double LogicalDpi = 96;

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
        Control? target = Target ?? EnclosingCard();
        if (target is null)
        {
            return;
        }

        try
        {
            IsEnabled = false;
            await ShareAsync(target).ConfigureAwait(true);
        }
        catch (IOException)
        {
            // The picture could not be written (for example a full phone): nothing is shared, and nothing breaks.
            ShowMessage(Strings.Share_Failed);
        }
        finally
        {
            IsEnabled = true;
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
    /// Draw the target into a PNG file and hand it to the share service, or copy it to the clipboard.
    /// </summary>
    /// <param name="target">The control to take a picture of.</param>
    /// <returns>A task that finishes when the picture has been handed over.</returns>
    private async Task ShareAsync(Control target)
    {
        using RenderTargetBitmap picture = Capture(target);
        if (Service is not null)
        {
            Directory.CreateDirectory(Service.PictureFolder);
            string path = Path.Combine(Service.PictureFolder, "berea-kaartjie.png");
            picture.Save(path, PngBitmapEncoderOptions.Default);
            if (await Service.ShareAsync(ShareText ?? string.Empty, path).ConfigureAwait(true))
            {
                return;
            }
        }

        IClipboard? clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
        if (clipboard is not null)
        {
            await clipboard.SetBitmapAsync(picture).ConfigureAwait(true);
            ShowMessage(Strings.Share_Copied);
        }
    }

    /// <summary>
    /// Draw the target as it would look shared: buttons hidden, Berea's name shown.
    /// </summary>
    /// <param name="target">The control to take a picture of.</param>
    /// <returns>The picture.</returns>
    private static RenderTargetBitmap Capture(Control target)
    {
        target.Classes.Add("capturing");
        try
        {
            // Hiding the buttons changes the card's height: lay it out again before drawing.
            target.Measure(new Size(target.Bounds.Width, double.PositiveInfinity));
            target.Arrange(new Rect(target.Bounds.Position, new Size(target.Bounds.Width, target.DesiredSize.Height)));

            PixelSize size = new(
                (int)Math.Ceiling(target.Bounds.Width * PictureScale),
                (int)Math.Ceiling(target.Bounds.Height * PictureScale));
            RenderTargetBitmap picture = new(size, new Vector(LogicalDpi * PictureScale, LogicalDpi * PictureScale));
            picture.Render(target);
            return picture;
        }
        finally
        {
            target.Classes.Remove("capturing");
            target.InvalidateMeasure();
        }
    }

    /// <summary>
    /// Show a short message under the button, for example that the picture was copied.
    /// </summary>
    /// <param name="message">The message.</param>
    private void ShowMessage(string message)
    {
        Flyout flyout = new() { Content = new TextBlock { Text = message, Classes = { "body" } } };
        flyout.ShowAt(this);
    }
}
