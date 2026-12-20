// TIMELINE ENTRY: one year on a timeline card, which slides in when it is shown.

using CommunityToolkit.Mvvm.ComponentModel;

namespace Berea.App.ViewModels;

/// <summary>
/// One year on a timeline card.
/// </summary>
/// <param name="year">The year or years as shown, e.g. "1618–19".</param>
/// <param name="text">What happened, in a few words.</param>
public sealed partial class TimelineEntryViewModel(string year, string text) : ViewModelBase
{
    /// <summary>
    /// Gets or sets a value indicating whether the year has appeared.
    /// </summary>
    [ObservableProperty]
    private bool _isShown;

    /// <summary>Gets the year or years.</summary>
    public string Year { get; } = year;

    /// <summary>Gets what happened.</summary>
    public string Text { get; } = text;
}
