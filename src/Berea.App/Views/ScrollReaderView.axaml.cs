// SCROLL READER (code-behind): goes to the open section when the scroll is shown or another section is asked for
// (search and bookmarks open a work at a section), by bringing that section's first passage into view.

using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Threading;
using Berea.App.ViewModels;

namespace Berea.App.Views;

/// <summary>
/// A work read as an open scroll.
/// </summary>
public partial class ScrollReaderView : UserControl
{
    /// <summary>
    /// The widest the scroll is drawn, in device-independent pixels. The book opening zooms the scroll to this width
    /// (or the window's, if narrower), so the opening ends on the scroll as the reader shows it.
    /// </summary>
    public const double MaxScrollWidth = 720;

    /// <summary>The reader this view shows, while it is listened to.</summary>
    private ReaderViewModel? _reader;

    /// <summary>
    /// Create the view and load its XAML.
    /// </summary>
    public ScrollReaderView()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Follow the reader: listen to the new one and go to its open section.
    /// </summary>
    /// <param name="e">Not used.</param>
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_reader is not null)
        {
            _reader.PropertyChanged -= OnReaderChanged;
        }

        _reader = DataContext as ReaderViewModel;
        if (_reader is { IsScroll: true })
        {
            _reader.PropertyChanged += OnReaderChanged;
            GoToSection();
        }
    }

    /// <summary>
    /// Go to the section the reader moved to.
    /// </summary>
    /// <param name="sender">The reader.</param>
    /// <param name="e">Which property changed.</param>
    private void OnReaderChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ReaderViewModel.SectionStart))
        {
            GoToSection();
        }
    }

    /// <summary>
    /// Bring the open section's first passage into view once the passages are laid out; the top for the first
    /// section, so the heading and the title show.
    /// </summary>
    private void GoToSection()
    {
        Dispatcher.UIThread.Post(
            () =>
            {
                if (_reader is null)
                {
                    return;
                }

                if (_reader.SectionStart == 0)
                {
                    Writing.Offset = default;
                    return;
                }

                Theses.ContainerFromIndex(_reader.SectionStart)?.BringIntoView();
            },
            DispatcherPriority.Loaded);
    }
}
