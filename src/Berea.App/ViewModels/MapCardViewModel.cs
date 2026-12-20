// MAP CARD: a journey drawn step by step on an old map. The drawing itself is done by RouteMapControl; this view
// model only holds the card's content and says when to play.

using Berea.App.Feed;
using Berea.App.Resources;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Berea.App.ViewModels;

/// <summary>
/// A feed card with an animated route on a map.
/// </summary>
public sealed partial class MapCardViewModel : CardViewModel
{
    /// <summary>
    /// Gets or sets a number that changes every time the route should be drawn again from the start.
    /// </summary>
    [ObservableProperty]
    private int _playCount;

    /// <summary>
    /// Create the card from its feed entry.
    /// </summary>
    /// <param name="source">The card's entry in the feed file; must be of kind <c>map</c>.</param>
    public MapCardViewModel(CardSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        Heading = source.Heading ?? string.Empty;
        Title = source.Title ?? string.Empty;
        Caption = source.Caption ?? string.Empty;
        Credit = source.Credit ?? string.Empty;
        ImageName = source.Image ?? string.Empty;
        ImageWidth = source.ImageWidth ?? 1;
        ImageHeight = source.ImageHeight ?? 1;
        Route = source.Route ?? [];
        Towns = source.Towns ?? [];
        ShareText = "*" + Title + "*\n\n" + Caption + "\n\n_" + Credit + "_\n\n" + Strings.Share_Attribution;
    }

    /// <summary>Gets the small heading, e.g. "April 1521".</summary>
    public string Heading { get; }

    /// <summary>Gets the card's title.</summary>
    public string Title { get; }

    /// <summary>Gets the sentence under the map.</summary>
    public string Caption { get; }

    /// <summary>Gets the map's source and licence.</summary>
    public string Credit { get; }

    /// <summary>Gets the map image's file name in Assets/Images.</summary>
    public string ImageName { get; }

    /// <summary>Gets the map image's width in pixels.</summary>
    public int ImageWidth { get; }

    /// <summary>Gets the map image's height in pixels.</summary>
    public int ImageHeight { get; }

    /// <summary>Gets the route as [x, y] points in image pixels, in travel order.</summary>
    public IReadOnlyList<double[]> Route { get; }

    /// <summary>Gets the places on the route, in travel order.</summary>
    public IReadOnlyList<TownSource> Towns { get; }

    /// <summary>Gets the text that goes with a shared picture, formatted for WhatsApp.</summary>
    public string ShareText { get; }

    /// <summary>
    /// Draw the route again from the start.
    /// </summary>
    [RelayCommand]
    private void Replay()
    {
        PlayCount++;
    }

    /// <summary>
    /// Start drawing the route.
    /// </summary>
    protected override void OnActivated()
    {
        PlayCount++;
    }

    /// <summary>
    /// Nothing to reset here: the map control clears the route itself when the card becomes inactive.
    /// </summary>
    protected override void OnDeactivated()
    {
    }
}
