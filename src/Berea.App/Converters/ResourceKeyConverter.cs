// RESOURCE KEY CONVERTER: turns the name of a resource in the style file (e.g. "IconFeed") into the resource itself,
// so a view model can say which icon to show by name and never touches the UI framework (docs/STANDARD.md,
// section 7).

using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;

namespace Berea.App.Converters;

/// <summary>
/// Looks up a resource by its name.
/// </summary>
public sealed class ResourceKeyConverter : IValueConverter
{
    /// <summary>Gets the one instance the views use.</summary>
    public static ResourceKeyConverter Instance { get; } = new();

    /// <summary>
    /// Find the resource with the given name in the app's resources.
    /// </summary>
    /// <param name="value">The resource's name.</param>
    /// <param name="targetType">The type the view wants.</param>
    /// <param name="parameter">Not used.</param>
    /// <param name="culture">Not used.</param>
    /// <returns>The resource; null if there is no such name.</returns>
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is string key && Application.Current?.TryGetResource(key, null, out object? resource) == true
            ? resource
            : null;
    }

    /// <summary>
    /// Not supported: a resource is only ever shown, never turned back into its name.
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
