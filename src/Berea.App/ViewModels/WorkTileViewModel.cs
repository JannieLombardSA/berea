// WORK TILE: one work on the library's home page: its title, one line about it, and where the reader is in it.

using CommunityToolkit.Mvvm.Input;

namespace Berea.App.ViewModels;

/// <summary>
/// A work's tile on the library's home page.
/// </summary>
/// <param name="reader">The work's reader, which the tile opens.</param>
/// <param name="open">Opens a reader inside the library.</param>
public sealed partial class WorkTileViewModel(ReaderViewModel reader, Action<ReaderViewModel> open) : ViewModelBase
{
    /// <summary>Gets the work's reader.</summary>
    public ReaderViewModel Reader { get; } = reader;

    /// <summary>Gets the work's title, e.g. "Die Dordtse Leerreëls (1619)".</summary>
    public string Title => Reader.Title;

    /// <summary>Gets one line about the work; empty when its pack has none.</summary>
    public string Description => Reader.Description;

    /// <summary>Gets a value indicating whether there is a line about the work to show.</summary>
    public bool HasDescription => Description.Length > 0;

    /// <summary>Open the work where the user last was.</summary>
    [RelayCommand]
    private void Open()
    {
        open(Reader);
    }
}
