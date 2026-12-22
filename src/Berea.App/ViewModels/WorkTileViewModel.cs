// WORK TILE: one work as a book on the Biblioteek's shelf: its pictures (from the side on the shelf, from the front as
// it opens), the title and year tooled on its cover, and its title page in the old style. Opening it opens the work
// where the reader last was; the view plays the book opening over it.

using Berea.App.Feed;
using Berea.App.Library;
using CommunityToolkit.Mvvm.Input;

namespace Berea.App.ViewModels;

/// <summary>
/// A work's book on the library's shelf.
/// </summary>
public sealed partial class WorkTileViewModel : ViewModelBase
{
    /// <summary>The width the shelf shows a book at, in device-independent pixels (the style file's book size).</summary>
    public const double ShelfBookWidth = 110;

    /// <summary>The flat box the cover's title is laid out in before the perspective (as wide as the style file's text).</summary>
    public const double TitleBoxHeight = 76;

    /// <summary>The flat box the cover's year is laid out in.</summary>
    public const double YearBoxHeight = 40;

    /// <summary>The folder inside the app's own files that holds the shelf's pictures.</summary>
    private const string Folder = "avares://Berea.App/Assets/Library/";

    /// <summary>The "colour" in the shelf file that makes a work a scroll rather than a leather book.</summary>
    public const string ScrollColour = "scroll";

    /// <summary>Opens a work inside the library.</summary>
    private readonly Action<WorkTileViewModel> _open;

    /// <summary>
    /// Create the book for a work.
    /// </summary>
    /// <param name="reader">The work's reader, which the book opens.</param>
    /// <param name="look">How the book looks.</param>
    /// <param name="open">Opens a work inside the library.</param>
    public WorkTileViewModel(ReaderViewModel reader, ShelfBookSource look, Action<WorkTileViewModel> open)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(look);
        Reader = reader;
        Look = look;
        _open = open;

        // The title near the top of the gilt frame, the year in the band under the ornament (measured on the pictures).
        TitleCorners = CoverGeometry.Band(look.Frame, 0.08, 0.27, ShelfBookWidth);
        YearCorners = CoverGeometry.Band(look.Frame, 0.625, 0.715, ShelfBookWidth);
    }

    /// <summary>Gets the work's reader.</summary>
    public ReaderViewModel Reader { get; }

    /// <summary>Gets how the book looks.</summary>
    public ShelfBookSource Look { get; }

    /// <summary>Gets the work's full title, e.g. "Die Dordtse Leerreëls (1619)", which screen readers say.</summary>
    public string Title => Reader.Title;

    /// <summary>Gets one line about the work; empty when its pack has none.</summary>
    public string Description => Reader.Description;

    /// <summary>Gets the book seen from the side, as it stands on the shelf.</summary>
    public string ShelfPicture => $"{Folder}shelf-{Look.Colour}.webp";

    /// <summary>Gets the book seen from the front, as it comes off the shelf to open.</summary>
    public string FrontPicture => $"{Folder}front-{Look.Colour}.webp";

    /// <summary>Gets a value indicating whether the work is a scroll (the 95 Theses) rather than a bound book.</summary>
    public bool IsScroll => Look.Colour == ScrollColour;

    /// <summary>Gets the scroll unrolled, the page its title is written on; only scrolls have one.</summary>
    public string OpenPicture => $"{Folder}open-{Look.Colour}.webp";

    /// <summary>Gets the title tooled on the cover.</summary>
    public string CoverTitle => Look.CoverTitle;

    /// <summary>Gets the year under the cover's ornament.</summary>
    public string Year => Look.Year;

    /// <summary>Gets where the cover's title lies on the shelf picture.</summary>
    public IReadOnlyList<double> TitleCorners { get; }

    /// <summary>Gets where the cover's year lies on the shelf picture.</summary>
    public IReadOnlyList<double> YearCorners { get; }

    /// <summary>Gets a value indicating whether the title page has a second line.</summary>
    public bool HasTitleBottom => Look.TitleBottom.Length > 0;

    /// <summary>Gets a value indicating whether the title page names where the book was printed.</summary>
    public bool HasImprint => Look.Imprint.Length > 0;

    /// <summary>
    /// Make the look for a work the shelf file does not describe: the next leather in turn, with the work's own
    /// title and the year from its brackets, e.g. "(1561)".
    /// </summary>
    /// <param name="title">The work's full title.</param>
    /// <param name="packId">The work's pack.</param>
    /// <param name="pattern">A described book of the same leather, whose frame matches the picture.</param>
    /// <returns>The look.</returns>
    public static ShelfBookSource PlainLook(string title, string packId, ShelfBookSource pattern)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(pattern);
        int bracket = title.LastIndexOf(" (", StringComparison.Ordinal);
        string name = bracket > 0 ? title[..bracket] : title;
        string year = bracket > 0 ? title[(bracket + 2)..].TrimEnd(')') : string.Empty;
        return pattern with
        {
            PackId = packId,
            CoverTitle = name,
            Year = year,
            TitleTop = name,
            TitleBottom = string.Empty,
            Imprint = string.Empty,
            YearRoman = year,
        };
    }

    /// <summary>Open the work where the user last was.</summary>
    [RelayCommand]
    private void Open()
    {
        _open(this);
    }
}
