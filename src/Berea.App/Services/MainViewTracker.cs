// MAIN VIEW TRACKER: remembers the view Berea is showing on a phone, so services that need the phone's screen (the
// browser launcher) can find it. Android hands Avalonia a view factory rather than a main view, so the lifetime's own
// MainView property stays empty there; the app records each view it creates here instead.

using Avalonia.Controls;

namespace Berea.App.Services;

/// <summary>
/// Holds the view the phone is showing.
/// </summary>
public sealed class MainViewTracker
{
    /// <summary>
    /// Gets or sets the view the phone is showing: the newest one the app created. Null on the desktop, where the
    /// main window is used instead, and in tests.
    /// </summary>
    public Control? View { get; set; }
}
