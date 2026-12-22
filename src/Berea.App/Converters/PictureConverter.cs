// PICTURE CONVERTER: turns a picture's place inside the app (an avares:// address in a view model) into the picture
// itself, so view models hold plain text and stay free of Avalonia. Each picture is read once and kept, because the
// shelf shows the same few pictures again and again.

using System.Collections.Concurrent;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace Berea.App.Converters;

/// <summary>
/// Converts an avares:// address to the picture it names.
/// </summary>
public sealed class PictureConverter : IValueConverter
{
    /// <summary>Gets the one instance the views use.</summary>
    public static PictureConverter Instance { get; } = new();

    /// <summary>The pictures read so far, by address.</summary>
    private static readonly ConcurrentDictionary<string, Bitmap> Cache = new(StringComparer.Ordinal);

    /// <summary>
    /// Read the picture, or take it from the ones already read.
    /// </summary>
    /// <param name="value">The picture's avares:// address.</param>
    /// <param name="targetType">Not used.</param>
    /// <param name="parameter">Not used.</param>
    /// <param name="culture">Not used.</param>
    /// <returns>The picture; null when there is no address.</returns>
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is string { Length: > 0 } address
            ? Cache.GetOrAdd(address, static key =>
            {
                using Stream stream = AssetLoader.Open(new Uri(key));
                return new Bitmap(stream);
            })
            : null;
    }

    /// <summary>
    /// Not supported: pictures only go one way.
    /// </summary>
    /// <param name="value">Not used.</param>
    /// <param name="targetType">Not used.</param>
    /// <param name="parameter">Not used.</param>
    /// <param name="culture">Not used.</param>
    /// <returns>Never returns.</returns>
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
