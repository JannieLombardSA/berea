// LIBRARY SOURCE: the shapes of the Biblioteek's data files: the shelf (Assets/Library/shelf.json), which says how
// each work looks as a book; the Erkennings page (Assets/Library/credits.json), which thanks everyone whose work is in
// Berea; and the privacy policy (Assets/Legal/privacy.json), shown from the Erkennings page and Instellings. Read by ContentLoader through ContentJsonContext, like the other content files.

namespace Berea.App.Feed;

/// <summary>
/// The Biblioteek shelf (Assets/Library/shelf.json).
/// </summary>
/// <param name="PeoplePortrait">The portrait in the frame that stands for Persone on the shelf, e.g. <c>calvyn.jpg</c>.</param>
/// <param name="Books">How each work looks as a book; a work missing here still gets a book.</param>
public sealed record ShelfFile(string PeoplePortrait, IReadOnlyList<ShelfBookSource> Books);

/// <summary>
/// One work as a book on the shelf.
/// </summary>
/// <param name="PackId">The work's pack, e.g. <c>dordt</c>.</param>
/// <param name="Colour">The leather's colour, which names its pictures: <c>shelf-red.webp</c> and <c>front-red.webp</c>.</param>
/// <param name="Frame">Where the gilt frame lies on the shelf picture.</param>
/// <param name="CoverTitle">The title tooled on the cover.</param>
/// <param name="Year">The year under the cover's ornament.</param>
/// <param name="TitleTop">The title page's first line, in red.</param>
/// <param name="TitleBottom">The title page's second line.</param>
/// <param name="Imprint">Where the first edition was printed, and by whom where known.</param>
/// <param name="YearRoman">The first edition's year in Roman numerals, as old title pages give it.</param>
/// <param name="Letter">What a scroll's shared letters say about the work; only scrolls have it.</param>
/// <param name="Pdf">Where the whole book can be downloaded as a PDF, in its original language; most works have none.</param>
/// <param name="ShareTogether">The parts of a scroll made of many short verses (e.g. the Athanasian Creed), shared through
/// one Deel button that lets the reader choose the verses, rather than a button on every verse; most works have none.</param>
public sealed record ShelfBookSource(
    string PackId,
    string Colour,
    CoverFrameSource Frame,
    string CoverTitle,
    string Year,
    string TitleTop,
    string TitleBottom,
    string Imprint,
    string YearRoman,
    LetterSource? Letter = null,
    string? Pdf = null,
    IReadOnlyList<string>? ShareTogether = null);

/// <summary>
/// What the letters shared from a scroll say about the work.
/// </summary>
/// <param name="PlaceAndDate">Where and when the work was written, e.g. "Wittenberg, 31 Oktober 1517".</param>
/// <param name="Source">The work's name at the foot of the letter, e.g. "Luther: Die 95 Stellings".</param>
public sealed record LetterSource(string PlaceAndDate, string Source);

/// <summary>
/// The gilt frame on a 390 x 640 shelf picture, in the picture's own pixels. The cover is seen at an angle, so its top
/// and bottom edges slope: each is given by its height at the frame's left and right sides.
/// </summary>
/// <param name="Left">The frame's left side.</param>
/// <param name="Right">The frame's right side.</param>
/// <param name="TopLeft">The top edge's height at the left side.</param>
/// <param name="TopRight">The top edge's height at the right side.</param>
/// <param name="BottomLeft">The bottom edge's height at the left side.</param>
/// <param name="BottomRight">The bottom edge's height at the right side.</param>
public sealed record CoverFrameSource(
    double Left,
    double Right,
    double TopLeft,
    double TopRight,
    double BottomLeft,
    double BottomRight);

/// <summary>
/// The Erkennings page (Assets/Library/credits.json).
/// </summary>
/// <param name="ThanksAf">Jan's thank-you in Afrikaans; empty until written, and then left off the page.</param>
/// <param name="ThanksEn">The same in English.</param>
/// <param name="Sections">The page's parts, in order.</param>
public sealed record CreditsFile(string ThanksAf, string ThanksEn, IReadOnlyList<CreditSectionSource> Sections);

/// <summary>
/// One part of the Erkennings page.
/// </summary>
/// <param name="HeadingAf">Its heading in Afrikaans.</param>
/// <param name="HeadingEn">Its heading in English.</param>
/// <param name="Entries">Who or what is thanked, in order.</param>
public sealed record CreditSectionSource(string HeadingAf, string HeadingEn, IReadOnlyList<CreditEntrySource> Entries);

/// <summary>
/// One person or thing thanked.
/// </summary>
/// <param name="Name">The name; empty for a line that stands on its own.</param>
/// <param name="Af">What they did, in Afrikaans.</param>
/// <param name="En">The same in English.</param>
public sealed record CreditEntrySource(string Name, string Af, string En);

/// <summary>
/// The privacy policy (Assets/Legal/privacy.json), the same text as PRIVACY.md at the top of the repository.
/// </summary>
/// <param name="DateAf">The date it took effect, in Afrikaans.</param>
/// <param name="DateEn">The same in English.</param>
/// <param name="Sections">Its parts, in order.</param>
public sealed record PrivacyFile(string DateAf, string DateEn, IReadOnlyList<PrivacySectionSource> Sections);

/// <summary>
/// One part of the privacy policy.
/// </summary>
/// <param name="HeadingAf">Its heading in Afrikaans.</param>
/// <param name="HeadingEn">Its heading in English.</param>
/// <param name="Af">Its text in Afrikaans.</param>
/// <param name="En">Its text in English.</param>
public sealed record PrivacySectionSource(string HeadingAf, string HeadingEn, string Af, string En);
