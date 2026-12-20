// END CARD: the last card of the day's feed. The feed has a natural end: no streaks, no counters, no pressure
// (docs/STANDARD.md, section 8). Instead of more of the same, it offers the way deeper: the day's Sondag in full in
// the Biblioteek, the people, or a search.

using System.Globalization;
using System.Text;
using Berea.App.Resources;
using CommunityToolkit.Mvvm.Input;

namespace Berea.App.ViewModels;

/// <summary>
/// The end of the day's feed.
/// </summary>
public sealed partial class EndCardViewModel : CardViewModel
{
    /// <summary>"Lees {0} in die Biblioteek", prepared once.</summary>
    private static readonly CompositeFormat ReadOnFormat = CompositeFormat.Parse(Strings.End_ReadOn);

    /// <summary>Opens the day's Sondag in the reader.</summary>
    private readonly Action _openReader;

    /// <summary>Opens the Persone gallery.</summary>
    private readonly Action _openPeople;

    /// <summary>Opens the search screen.</summary>
    private readonly Action _openSearch;

    /// <summary>
    /// Create the end card.
    /// </summary>
    /// <param name="section">The day's Sondag, e.g. "Sondag 3".</param>
    /// <param name="openReader">Opens that Sondag in the reader.</param>
    /// <param name="openPeople">Opens the Persone gallery.</param>
    /// <param name="openSearch">Opens the search screen.</param>
    public EndCardViewModel(string section, Action openReader, Action openPeople, Action openSearch)
    {
        ReadOnLabel = string.Format(CultureInfo.CurrentCulture, ReadOnFormat, section);
        _openReader = openReader;
        _openPeople = openPeople;
        _openSearch = openSearch;
    }

    /// <summary>Gets the reader button's words, e.g. "Lees Sondag 3 in die Biblioteek".</summary>
    public string ReadOnLabel { get; }

    /// <summary>Open the day's Sondag in the reader.</summary>
    [RelayCommand]
    private void OpenReader()
    {
        _openReader();
    }

    /// <summary>Open the Persone gallery.</summary>
    [RelayCommand]
    private void OpenPeople()
    {
        _openPeople();
    }

    /// <summary>Open the search screen.</summary>
    [RelayCommand]
    private void OpenSearch()
    {
        _openSearch();
    }

    /// <inheritdoc />
    protected override void OnActivated()
    {
    }

    /// <inheritdoc />
    protected override void OnDeactivated()
    {
    }
}
