// CODE-BEHIND for LibraryView.axaml: loads the XAML and starts the book opening (Views/BookOpening) when the view
// model says a book is opening or closing. This is here because XAML cannot express it: the opening starts from
// where the book's picture stands on the laid-out shelf, and a tap on the layer must skip it. Everything else the
// view shows comes from its view model.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Berea.App.ViewModels;

namespace Berea.App.Views;

/// <summary>
/// The view for the Biblioteek.
/// </summary>
public partial class LibraryView : UserControl
{
    /// <summary>Plays the book opening and closing.</summary>
    private readonly BookOpening _opening;

    /// <summary>The library whose changes are being followed; null before the view has one.</summary>
    private LibraryViewModel? _library;

    /// <summary>
    /// Create the view, load its XAML and get the opening ready.
    /// </summary>
    public LibraryView()
    {
        InitializeComponent();
        _opening = new BookOpening(
            OpeningLayer,
            OpeningBook,
            Cover,
            CoverFront,
            CoverInside,
            ShelfView,
            TitlePage,
            FindOnShelf);
        OpeningLayer.PointerPressed += (_, _) => _opening.Skip();
    }

    /// <summary>Gets the opening, so tests can draw single moments of it.</summary>
    internal BookOpening Opening => _opening;

    /// <summary>
    /// Follow the new view model's book opening.
    /// </summary>
    /// <param name="e">Not used.</param>
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_library is not null)
        {
            _library.PropertyChanged -= OnLibraryChanged;
        }

        _library = DataContext as LibraryViewModel;
        if (_library is not null)
        {
            _library.PropertyChanged += OnLibraryChanged;
        }
    }

    /// <summary>
    /// Play the opening or closing when the view model asks for it.
    /// </summary>
    /// <param name="sender">The library.</param>
    /// <param name="e">Which property changed.</param>
    private void OnLibraryChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(LibraryViewModel.Animating) || _library?.Animating is null)
        {
            return;
        }

        LibraryViewModel library = _library;
        bool plain = this.FindAncestorOfType<Border>() is { } page && IsReducedMotion(page);
        _opening.Play(library.IsClosing, plain, () => library.FinishAnimationCommand.Execute(null));
    }

    /// <summary>
    /// Whether animations are off: the shell gives the page the class "reduced-motion" when they are.
    /// </summary>
    /// <param name="start">Where to start looking up the tree.</param>
    /// <returns>True when an element above has the class.</returns>
    private static bool IsReducedMotion(Visual start)
    {
        for (Visual? visual = start; visual is not null; visual = visual.GetVisualParent())
        {
            if (visual is StyledElement element && element.Classes.Contains("reduced-motion"))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Where the opening book stands on the shelf, in the opening layer's coordinates.
    /// </summary>
    /// <returns>
    /// The book's picture's place, from the shelf's last layout (so it is known even just after the shelf was hidden);
    /// null when the shelf has never been laid out.
    /// </returns>
    private Rect? FindOnShelf()
    {
        WorkTileViewModel? book = _library?.Animating;
        Panel? area = this.GetVisualDescendants()
            .OfType<Button>()
            .FirstOrDefault(button => button.Classes.Contains("book") && ReferenceEquals(button.DataContext, book))?
            .GetVisualDescendants()
            .OfType<Panel>()
            .FirstOrDefault(panel => panel.Classes.Contains("book-area"));
        if (area is null || area.Bounds.Width <= 0)
        {
            return null;
        }

        Point? topLeft = area.TranslatePoint(default, OpeningLayer);
        Point? bottomRight = area.TranslatePoint(new Point(area.Bounds.Width, area.Bounds.Height), OpeningLayer);
        return topLeft is { } a && bottomRight is { } b ? new Rect(a, b) : null;
    }
}
