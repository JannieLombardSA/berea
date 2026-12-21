// TOP INSET CONVERTER: turns a height kept clear at the top (the camera cut-out, in device-independent pixels) into
// the padding the page uses, so the shell's view model only deals in a number and never in the UI framework's types.

using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;

namespace Berea.App.Converters;

/// <summary>
/// Makes top-only padding from a height.
/// </summary>
public sealed class TopInsetConverter : IValueConverter
{
    /// <summary>Gets the one instance the views use.</summary>
    public static TopInsetConverter Instance { get; } = new();

    /// <summary>
    /// Make padding with only a top.
    /// </summary>
    /// <param name="value">The height to keep clear at the top.</param>
    /// <param name="targetType">The type the view wants.</param>
    /// <param name="parameter">Not used.</param>
    /// <param name="culture">Not used.</param>
    /// <returns>The padding; none when the value is not a number.</returns>
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is double top ? new Thickness(0, top, 0, 0) : default(Thickness);
    }

    /// <summary>
    /// Not supported: padding is only ever shown.
    /// </summary>
    /// <param name="value">Not used.</param>
    /// <param name="targetType">Not used.</param>
    /// <param name="parameter">Not used.</param>
    /// <param name="culture">Not used.</param>
    /// <returns>Never returns.</returns>
    /// <exception cref="NotSupportedException">Always.</exception>
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
