# Changelog

All notable changes to the Berea app are recorded here, newest first. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions follow
[Semantic Versioning](https://semver.org/spec/v2.0.0.html). Content packs keep their own change notes.

## [Unreleased]

0.4.1: the new-version button fixed on Android, the grain fixed, and the 95 Theses on the shelf.
0.4.2: the 95 Theses read on the open scroll.
0.4.3: the Gelofte as a scroll, common questions from every work, Deel Berea, the new download names.
0.4.4: Laai af through Android's downloader, Zwingli's 67 Articles as a scroll, the scroll's title page held, and the
"what changed" note back after updates.
0.4.5: the app is renamed Waterpoort, with "Waarom Waterpoort?" on the Erkennings page, and the layout fits at the
large text sizes.
0.4.6: no words broken at the large text sizes on a narrow phone, Martin Luther, and "program" for "app".
0.4.28: the lock now asks for the phone's unlock screen (the USE_BIOMETRIC permission was missing, so Android
refused to show it and the setting switched itself off); the menu's names shrink to fit their tab on a narrow phone.
0.4.27: Ondersoek, a fifth tab for study: a Sondag of the Heidelberg, a chapter of Dordt or a part of a Luther
work at a time, with the work's own question, its Scripture references to read and tick off, the answer hidden until
asked for, and the person's own notes, kept on the device only and encrypted (AES-256-GCM; on Android the key is locked
by the Android Keystore); copies of the notes locked with a password of the person's own, to move them to a new phone;
a setting to lock Waterpoort with the phone's own lock; studies kept out of screenshots; a Bestudeer button on the
feed's cards; the first tap on each menu button now as quick as the rest; the privacy policy updated.
0.4.26: the tails of g and y no longer cut off in the titles on the shelf; "en watse goeie Christene was hulle
nie!" in the Vermaning.
0.4.25: the three Luther works (Vermaning tot die sakrament, Sendbrief, school sermon) rewritten in plain
Afrikaans with short sentences and Afrikaans word order; "Christendom", "aandag", "priesters" and "pousgesindes"
replace "Christenheid", "andag" and "papies"; words and idioms checked in the project's dictionaries and
Malherbe's Afrikaanse Spreekwoorde (1924).
0.4.24: a third Luther scroll, the Vermahnung zum Sakrament (1530); five cards from Luther's glosses on the Ten
Commandments; "septer" for "skepter" in the Calvin card; Luther's form of address "erbar und fürsichtig" now
rendered "agbare en wyse" in the Sendbrief and the school sermon.
0.4.23: two new Luther scrolls on the shelf, translated from the Weimar edition (WA 30 II): the Sendbrief vom
Dolmetschen (1530) and the sermon on keeping children at school (1530, with the 1541 preface); scrolls read at the
books' own text sizes.
0.4.22: Vlugskrif cards printed like 1600s pamphlets (printed border with fleurons, thick and thin rule, imprint-style
source); the day's cards dealt in a shuffled order; the main pages built once so the menu switches at once; eight more
Kruger cards and five Engelbrecht cards; the reader's section commands guard themselves.
0.4.21: books show one passage per page (scroll within it, the arrows turn to the next or previous passage, exact
page numbers), remember the page and ask on opening whether to continue there; Stroom renamed Vlugskrif (Pamphlet);
the cards dealt afresh when the app is opened again after being closed (Android kept the app in memory); five more
Weet jy? cards from Kruger's Gedenkschriften.
0.4.20: nine Weet jy? cards from Paul Kruger's Gedenkschriften (1902), each with its page; two new scenes
(huisgodsdiens, ballingskap); content rules on politics where faith shapes it and on a person's own account; books
scroll smoothly by hand, with no jump back to a line (page turns by the arrows still show whole lines).
0.4.19: the feed shuffled every time the app opens, with no card repeated until all have been shown, and seasons of
the church year in their own file; the Weet jy? cards rewritten to say what each fact meant, eight dropped; smaller
round and icon buttons inside full-size touch targets.
0.4.18: names under the menu and card icons, the open tab marked with a gold bar, darker gold headings in the light
theme, the ox-wagon scene corrected (direction, a Boer beside the oxen), and a page turn in a book always starts on a
whole line.
0.4.17: small moving cartoon scenes on some fact cards (printing press, synod, ox-wagon, ships), still with
animations off; a guide step about them.
0.4.16: long press chooses sentences (quill underline, pointing hand) to copy or share with their source; the
book menu as a printer's leaf in the top right corner; the guide brought up to date, with new steps offered after an
update.
0.4.15: an "Eienaarskap en kopiereg" (ownership and copyright) section at the top of the Erkennings page.
0.4.14: the shelf restored as it was before 0.4.13.
0.4.13: display fixes only (shelf edges on a tablet, scroll on a low window, dark verse picker, feedback form, Groter, references).
0.4.12: the Athanasian Creed's verses are shared together through a verse picker.
0.4.11: a shared letter fits its whole passage; Athanasian verses name their creed.
0.4.10: the three creeds as a scroll next to the Catechism.
0.4.9: whole lines on every page and a slim running head with a menu.
0.4.8: fixes only (text size scaled twice, page-by-page books with contents, shared card picture, narrow screens, old name).
0.4.7: Burgon's The Revision Revised, part 1, with the whole English book as a PDF; a daily card from the other works;
the downloaded update opens Android's installer.

- Licensed under the GNU GPL version 3.

### Fixed
- 0.4.14: the shelf margin and centred last row added in 0.4.13 are removed; on a phone the margin pushed the third
  book of each row to the next row (owner's screenshot). The shelf is as in 0.4.12. Its design changes only with the
  owner's say-so; DisplayCheckTests.APhoneShelfHoldsThreeBooksARow guards it. The 0.4.13 note is reworded to state
  plainly what changed.
- 0.4.13 (display check of every screen at four window sizes, both themes and three text sizes): on a tablet the
  shelf's books reached the screen's edge and a short last row stood to the left; the shelves now keep 12 clear of
  each side and centre every row (WrapPanel.shelf ItemsAlignment). On a wide, low window a scroll's rolls took most
  of its height; ScrollReaderView.WidthFor draws it no wider than keeps the rolls within 45 % of the height (the book
  opening uses the same width). The verse picker's buttons took the paper's dark red ink and could hardly be read on
  the dark theme's card; they take the theme's red. The feedback form's check step showed GitHub's "###" heading
  marks (FeedbackViewModel.Readable); its "how often" drop-down opened an unstyled grey pop-up over the help text and
  is now round option marks; the suggestion's example wraps in its box; "issue" reads "melding". Main buttons and
  options wrap their words instead of losing letters at Groter. An empty update line no longer leaves a gap in
  Instellings. A Bible reference no longer breaks inside itself (no-break spaces). Tests: DisplayCheckTests.

### Added
- 0.4.12: a verse picker for parts of a scroll made of many short verses (shelf.json "shareTogether"; for now the
  Athanasian Creed). Those verses have no Deel button each; the part's first passage carries one, which opens
  VersePickerViewModel over the scroll (ScrollReaderView). The ticked verses are shared on one letter, headed by
  VersePickerViewModel.HeadingOf (e.g. "Athanasius, verse 3–5"). Tests: TheAthanasianVersesAreSharedTogether,
  ChosenVersesAreHeadedWithTheirRange.

### Fixed
- 0.4.11: a letter shared from a scroll was cut off at the window's height (the overlay it is drawn in is only as
  tall as the window), so the Nicene Creed stopped mid-sentence. ShareButton.FitLetter lays the letter out with no
  limit on its height, at the narrowest of 540, 640, 760 and 900 that keeps it at most 1.9 times as tall as wide.
  ShareTests.EveryLetterHoldsItsWholePassage checks every scroll passage.
- 0.4.11: the Athanasian Creed's verses are labelled "Athanasius, vers N" and the backgrounds "Agtergrond: Nicea" /
  "Agtergrond: Athanasius", so a shared letter says which creed it is from (pack 1.0.1).

### Added
- 0.4.10: Die Drie Geloofsbelydenisse (content/geloofsbelydenisse, pack 1.0.0, order 0 so it stands next to the
  Catechism): the Apostles' Creed (wording from a church card), the Nicene Creed (NG Kerk, Handboek vir die
  Erediens, 1988) and the Athanasian Creed (40 verses, from a copy naming no source; three print errors corrected and
  two omitted words restored from the Latin, listed in the pack's licence). English: Schaff, Creeds of Christendom
  II (1877). A scroll on the shelf (shelf.json), three common questions, and an entry on the Erkennings page.

### Changed
- 0.4.10: the back button is a broad arrow (IconBack) instead of the printers' pointing hand.

### Fixed
- 0.4.9: a book's page began and ended halfway through a line (tester's screenshot). ReaderView.axaml.cs now finds
  every line and button of the passages on screen (Rows), cuts the list off under the last whole line (a clip), starts
  the next page with the line that was cut off, ends the page before just above the current first line, and after
  scrolling by hand settles on the nearest whole line. A screen test turns Burgon's Voorwoord at Groter and dark.
- 0.4.9: the reader's header took almost half the phone's screen (title, section, Inhoud and the PDF button). It is
  now a slim running head: a menu button (new IconMenu) and one line each for the work and the section. The work's
  title and the PDF button moved into the contents pane.
- 0.4.8: the text sizes scaled the pages twice: the desktop "fluid" and shelf LayoutTransformControls took the text
  size's LayoutTransform from the one around them, so Groot drew at 1.32 and Groter at 1.69 instead of 1.15 and 1.3
  (issue #11). Both now start at no scaling in the style file; a screen test checks 1.0, 1.15 and 1.3.
- 0.4.8: the shared card picture: rendered at 2.5 × 96 dpi, the frame was drawn at size but everything inside it 2.5
  times too large. It is now drawn at 96 dpi through a VisualBrush scaled 2.5, laid out at least 360 wide, keeps its
  margin, and is called waterpoort-kaartjie.png. A test compares it with a plain drawing of the card.
- 0.4.8: a new section starts at its top (it kept the last section's scroll position).
- 0.4.8: narrow phones at large text sizes: WordFit shrinks a heading just enough that no word is broken; the feedback
  form's areas wrap; the page headings of Privaatheidsbeleid and Erkennings shrink to fit; text box hints end in "…";
  the timeline's year column is as wide as a year; the end card's logo fits its card; the guide's buttons wrap; the
  guide and pop-ups follow the text size.
- 0.4.8: the old name: the end card's logo (new waterpoort-logo.png and -gilt.png: the same mark, the word
  Waterpoort), the download notification's title, the feedback's device line, the trial release's title and the
  Linux download's folder (waterpoort/). The relay's issue footer says Waterpoort in relay/berea-relay.gs, which
  takes effect once the script is pasted into Apps Script again.
- 0.4.8: words that described only the Catechism (guide, bookmarks, reader buttons, feedback area) now fit every
  work; the update notice no longer says the browser downloads the update; two quotation marks in a Heidelberg note
  (pack 1.1.2).

### Added
- 0.4.8: books turn page by page (ReaderView.axaml.cs): a page is a screenful less a line; at a section's end the
  next arrow opens the next section, at its start the previous arrow the previous section's end. The label shows the
  page of the whole book, counted in letters per page as e-readers do (ReaderViewModel.Pages.cs). An "Inhoud" pane
  lists every section, the open section's passages, and a slider to any page.
- 0.4.7: Burgon, The Revision Revised (1883), as a green book on the shelf (pack `burgon-hersiening` 1.0.0): part 1 in
  Waterpoort's own Afrikaans (Scrivener's verdict, the Dedication, the Preface and Article I to p. 20, about 15,000
  words, 68 passages with footnotes), the English alongside, three common questions. The whole English book, newly
  typeset (461 pages, `books/`, made with `tools/books/revision-revised/`), is offered under the title in the reader
  through the shelf file's new `pdf` address.
- 0.4.7: a daily "Uit die Biblioteek" card (LibraryCardViewModel): one passage from the other works on the shelf, the
  works in turn day by day.
- 0.4.7, Android (GitHub copy only): when the downloaded APK is complete, the app gives it to Android's
  PackageInstaller (InstallSession.cs), which opens Android's own update page; this copy now holds
  REQUEST_INSTALL_PACKAGES. Before, tapping the downloader's notification asked for an installer and then did nothing.
- 0.4.6: a page-width container (`page`, in ShellView) measured after the text size is applied, with a NARROW PAGE
  rule under 360: tighter card margins and padding, and full-width buttons in Instellings. The buttons under feed
  cards sit in a wrapping row. The Groter screen test now also checks a 340-wide phone: no word in an Instellings
  button is broken mid-word and no card button runs off its card.

### Changed
- 0.4.6: Luther's full name is Martin Luther (People). The words the app shows say "program" (Afrikaans) and
  "programme" (English) instead of "toep" and "app", in Instellings, the privacy policy, the Erkennings page and the
  What's New notes, which also no longer use the old name. "Toepassing" in the Canons of Dort (II, rejection of
  errors 6) is the doctrinal term (application of Christ's merits) and stays.

### Added
- The app's name is now Waterpoort, everywhere a person sees it: the window and app label, the Biblioteek, shared
  text, the privacy policy, the Erkennings page, the Linux menu entry and the downloads
  (`waterpoort_p<version>_<proef>`). "Waarom Waterpoort?" opens the Erkennings page. Internal names stay as they were
  so nothing breaks for installed copies: the code's `Berea.*` names, the app ID `io.github.jannielombardsa.berea`, the
  data folders and the GitHub repository. The Heidelberg and Gelofte packs are 1.1.1 and 1.0.2 (their notes named the
  app).
- A screen test at the largest text size (Groter), on a normal and a narrow phone, that checks no button's words run
  past its edge and that a scroll's passage heading stays on one line.
- Zwingli's 67 Articles (1523) on the shelf as a scroll, between the 95 Theses and the Gelofte: the preface, the 67
  articles under Zwingli's own headings, and the closing, in Berea's own Afrikaans and English from Schaff's German
  (with Zwingli's Swiss readings) and the Latin of 1523, checked against Jackson's English of 1901. The Gelofte pack
  is 1.0.1 (it moved one place along the shelf).
- On Android, Laai af hands the new APK to Android's own downloader (`IDownloadService`,
  `AndroidDownloadService`): it downloads in the notification bar and tapping the finished download installs it. The
  browser had opened the link in a small window inside Berea, where the APK never finished. The desktop still opens
  the download in the browser.
- A test that the newest "what changed" note names this version.
- The Gelofte (16 December 1838) on the shelf as a scroll, read on the open scroll: the background (from 28 November
  to the battle on 16 December, in Berea's own words), the Afrikaans wording, and the Dutch wording as on the
  memorial plaque on the battlefield, each with an English translation of Berea's own.
- The common questions on the search screen come from the works themselves: each pack carries its own, so a new
  work brings its questions without any change to the app. Questions for the Dordtse Leerreëls, Calvyn, the 95
  Theses and the Gelofte now stand beside the Catechism's, each work's under its title, and each opens its own
  work's answer. The packs are 1.1.0, so phones that already have them take the new ones.
- "Deel Berea met iemand" in Instellings shares an invitation with the download link (issue #9).
- The trial downloads are named `berea_p<version>_<proef>` (e.g. `berea_p0.4.3_31.apk`), and the earlier builds'
  downloads are taken off the trial page.
- Deel on a scroll shares the passage as an old letter: handwriting on worn paper with a wax seal, the place and date of
  the work, and a short caption (`Views/LetterView`, `ViewModels/LetterViewModel`). Only scrolls do this; cards are still
  shared as they look. A new scroll gets its place and date from `"letter"` in `shelf.json`.
- The 95 Theses are read on the open scroll itself (`Views/ScrollReaderView`): after unrolling it stays open, filling
  the page against the shelf's wall, with the top roll and the bottom roll with the seal fixed and the theses
  scrolling on the paper between them, in ink, with English, bookmark and share on each. Search and bookmarks open
  it at the right thesis.
- Luther's 95 Theses (1517), on the shelf as a scroll: it lifts off the shelf and unrolls, with its title written on
  the paper, instead of a cover swinging open. The Afrikaans is Berea's own translation from the Latin of the
  Nuremberg print (Hieronymus Höltzel, 1517), checked against the English of 1915 and the traditional German; the
  English beside it is the Philadelphia edition (1915), public domain. Numbered 1 to 95, with the heading as the
  first page and the print's groups of 25 as the sections.
- Alpha 3 (0.4.0). The Biblioteek is a bookshelf: one old book per work (pictures made with Grok, titles laid on in
  the pictures' own perspective by `CoverGeometry` and `QuadDecorator`), and on the shelf below the bookmarks, the
  Persone (a real period portrait in a gilt frame) and the new Erkennings page. Tapping a book plays it coming off
  the shelf, its cover opening and the view zooming into an old-style title page before the reader shows; going
  back closes it onto the shelf. A tap skips it; with animations off it is a short fade.
- Erkennings: contributors, works and sources, pictures (the AI images marked as such), fonts and software, with a
  place for Jan's own thank-you once written (`Assets/Library/credits.json`).
- A privacy policy in Afrikaans and English, in the app (Instellings, Erkennings) and as `PRIVACY.md` for Google
  Play; a test keeps the two the same. The feedback form now says that a report becomes a public GitHub issue.
- A Google Play build: `-p:BereaStore=Play` makes an Android App Bundle that never checks for updates itself. CI
  builds it on every push (artifact only) and checks every native library for 16 KB page alignment.
- Alpha 2 (0.3.0). The Canons of Dort (1619): all five heads, the 59 articles and the 34 rejections of errors, in
  Berea's own Afrikaans translated from the Latin of 1619 and checked against the English and an Afrikaans
  translation for meaning; references only where the sources print them, never Bible text.
- Calvin's Institutes, Book 1: the Argument and chapters 1-3, in Johann Snyman's Afrikaans translation from
  Beveridge's English (1845), used with his permission; each section opens with Calvin's own one-line topic.
- The Biblioteek shows a tile for every work, each with its own reader that remembers its own place; search results
  and bookmarks cover every work. Packs are schema 3: a passage carries its own label ("Artikel 3",
  "Verwerping 2", "Afdeling 1"), a work its description and its place in the library. Older packs still open.
- Alpha 1 (0.2.0). The whole Heidelberg Catechism (Q1–129, Sondag 1–52) in Berea's own Afrikaans, with the
  public-domain English and the Catechism's references; where it quotes Scripture at length (Q77, 92, 119) the
  Afrikaans gives the content and the reference, not Bible text.
- The feed keeps going: after today's cards (and the card that offers to go deeper), the next days' cards are
  added as the reader goes, with nothing but the Catechism repeated in a session until everything has been shown.
- Fifteen more "Op hierdie dag" days, nine facts and the timeline "Opbou ná 1880" (Engelbrecht 1953).
- The Android start screen shows the Ratel Taai Software logo instead of Avalonia's.
- On wide windows (1,200 dp and up) the feed opens like a book, two cards side by side; from 1,600 dp everything is
  drawn 15 % larger; Instellings' cards stand two by two.
- The report form marks each choice with a round option mark, and names each empty required field where it is.
- Nine new "Op hierdie dag" days, five facts and a timeline of the Hervormde Kerk in Transvaal (Engelbrecht 1953).

### Fixed
- At Groot and Groter: a scroll's passage heading was squeezed beside its buttons ("Ag/ter/gr/ond"); the buttons now
  move to the next line. Buttons with an icon and words (Instellings) cut their words off; the words now wrap. The
  size and language choices' circles sat above their words; they are level now. The Biblioteek heading broke in the
  middle of the word on a narrow phone, and the book titles could be cut off; both now shrink to fit instead.
- No "what changed" note was shown after 0.4.1, 0.4.2 and 0.4.3: none had been written. Note 10 covers 0.4.1 to 0.4.4.
- A scroll's title page now stays still for 1.5 seconds once unrolled, so it can be read before the text comes.
- Search: "Terug na die vrae" above the results leads back to the common questions; before, the words had to be
  deleted by hand (issue #5).
- A work whose id shares its first part with another's (luther-stellings and a later luther-…) could hide it,
  and versions were compared as text (1.10 before 1.9). Packs are now grouped by the whole id and compared by
  version number; a test keeps it so.
- Deel did nothing on the 95 Theses: the button looked for the card around it, and a scroll has none.
- On a scroll it was not plain which passage the buttons belonged to, because they stood between two passages. They now
  stand on their own passage's heading, a thin line parts the passages, and the English carries its passage's label.
- Opening and closing the 95 Theses froze on a phone, so the animation never showed and the scroll suddenly
  appeared: the scroll built all 95 theses at once (1,800 controls). The readers now build only the passages on
  screen (a virtualising list): opening the scroll went from 1.2 s to 0.13 s and going back from 3.7 s to 0.05 s
  on a desktop, and the Dordtse Leerreëls from 0.56 s to 0.18 s. A test keeps it so.
- The new-version pop-up's button did nothing on Android: the browser launcher looked for the phone's view where
  Android leaves it empty (Berea gives Avalonia a view factory). The app now records each view it creates
  (`MainViewTracker`) and the launcher uses that. The button now downloads the new version itself (the APK on
  Android, the archive on Linux) in the browser, falling back to the download page; the person installs it.
- The paper and leather grain showed only in scattered squares on Android, where a tiled image brush drew only some
  of its tiles. The grain is now drawn tile by tile (`GrainPainter`, used by the page's `GrainLayer` and every card).
- Closing a book no longer shows the shelf for a moment before the book closes: the closing starts straight from
  the title page.

### Changed
- Berea no longer installs updates itself, on Android or Linux (Google Play's rules forbid it for apps on Play).
  0.4.0 is the last version delivered that way. The copy from GitHub checks for a new version every time it opens
  and, when one is out, shows its version and download size with a button to the download page. Android no longer
  asks for permission to install apps (`REQUEST_INSTALL_PACKAGES` removed). The installers, the downloader and the
  program-folder swap are gone.
- "Rondleiding" is now the "stap-vir-stap gids" everywhere (the setting keeps its stored name).
- Layout that follows the window's width, on Android and the desktop alike (Google's window size classes): a
  navigation rail from 600 dp, the Biblioteek's tiles side by side and the Catechism's Sondae beside the text from
  840 dp, Afrikaans and English side by side from 1,200 dp. The desktop window opens at a share of the screen
  instead of a fixed phone size.
- Linux: a download with its own installer (double-click `install.sh`, no password), and in-app updates that work
  as on the phone: Berea downloads the new version, checks it, puts it in place and starts again.
- Portraits in Persone (issue #1): period engravings, woodcuts, paintings and a photograph, public domain, with the
  source on each profile; De Brès keeps his initial, as no true likeness is known.
- The old-book look in both themes: gilt double rules, gold tooling, corner pieces, headpieces on the feed's cards,
  a red initial on each answer, paper and leather grain.
- Tema in Instellings: lig (parchment), donker (the same old book by candlelight), or follow the device.
- "Wat het verander of bygekom": a pop-up after each update showing what is new, once.
- Soek shows questions people often ask before anything is typed; tapping one opens the Catechism's own answer.
- Icons on the Biblioteek tiles: a clasped book (Kategismus), the ribbon (Boekmerke), a framed portrait (Persone).
- "Op hierdie dag": a card a day from the faith history of the Christian Afrikaner (13 dated entries to start:
  the Voortrekkers' first kerkraad, Erasmus Smit, the school and deaths on Tregardt's trek, ds. Van der Hoff,
  Andries Pretorius's farewell letter, the Gelofte and others), each with its source.
- Icons on every button, in the same woodcut style as the menu: sealed letter (Deel), ribbon (Boekmerk), facing
  pages (Wys Engels), pointing hand (Terug), bell and candle (feedback), printing press (updates).
- A short first-start tutorial, which can be skipped and opened again from Instellings.
- Full screen on Android; the side edges no longer trigger the back gesture, and back moves back inside Berea.
- Boekmerk under every question (feed, reader, search) and a Boekmerke page in the Biblioteek. Bookmarks are
  kept on the device only and survive pack updates.
- Teksgrootte in Instellings: Gewoon, Groot or Groter. It works at once and enlarges the pages, text and
  buttons together.
- The menu bar shows icons in the style of a 16th-century woodcut instead of words: a scroll (Stroom), a book
  on a lectern (Biblioteek), a reading glass (Soek) and a key (Instellings). Screen readers still hear each name.
- Report a problem and Suggest something (Instellings → Terugvoer): fill in, check exactly what will be sent, then
  Stuur sends it straight away with no account, closes the form and says thank you, through Berea's own relay.
- A daily feed of 9 to 12 cards that changes every day: the day's Sondag of the Heidelberg Catechism, the person of
  the day, three "Weet jy?" facts, a timeline and, every third day, the map. The end card leads deeper: the day's
  Sondag in the Biblioteek, the Persone, or search.
- Biblioteek tab: the Catechism reader (Sondag by Sondag, remembers where the user was) and the Persone gallery
  with factual profiles of eleven people.
- Deel (share) on every card: a picture of the card as it looks, with its text formatted for WhatsApp, through
  Android's share sheet; on the desktop the picture is copied to the clipboard.
- Heidelberg pack 0.2.0: questions 1-19 (Sondag 1-6) with the Catechism's own Scripture references, from the
  traditional English translation from the Dutch.
- Pack schema 2: Scripture references per passage.
- Instellings screen (language, animations, updates); Afrikaans whatever the device's language; updating from
  inside the app through the trial channel.

### Fixed
- Issue #8: a large empty space under the English text on a phone. Afrikaans and English now each take only the
  height of their own text (`Controls/LanguagesPanel`), side by side on wide windows as before.
- The Biblioteek's tiles are all as tall as the tallest in their row, so the gaps between them are even.
- A long chapter name in a card's top line wraps instead of running past the card's edge.
- Report and Suggest send to Berea's own relay ("Berea terugvoer", Apps Script), now deployed and in the app.
- Feedback no longer goes to another project's relay: Berea has its own (`relay/berea-relay.gs`) with its own key.
  Until its address is in the app, Stuur says this version cannot send feedback yet.
- Problem reports no longer show internal names such as `Area_Other`.
- View models no longer touch the UI framework; services are registered in groups (architecture guides).
- The empty band at the top: Avalonia's automatic safe-area padding is off; only the camera cut-out is kept clear.
- The top of the screen was lost on Android: only the camera cut-out, measured by the phone, is now kept clear.
- *Kyk* on the new-version pop-up now opens Instellings with the update card in the middle, also the first time.
- The offline notice no longer appears just after an update: a failed start-up check is tried twice more first.
- Buttons keep their colours and border after being tapped, instead of turning Fluent grey.
- No white band at the top on Android: Berea now draws edge to edge, keeping only a camera cut-out clear.
- The feedback form said "Stuur stuur"; it now says "Berea stuur dit dadelik".

### Changed
- The dark theme is now "Leerband by kerslig": oxblood leather by candlelight, with a gilt logo.
- Berea now checks for a new version every time it opens; the switch is gone. A new version shows a pop-up that
  leads to the update card; a failed check shows a notice with the way to report it.
- Opening a search result (Wys meer) shows the whole passage once, as a card shows it, with its references, note,
  English and Deel; before, the answer appeared twice.
- Text can no longer be selected on cards (it worked poorly on phones); Deel replaces it.

- Development standard (`docs/STANDARD.md`) and release plan (`docs/RELEASE-PLAN.md`).
- Shared build settings, central package versions, code-style rules and the CI workflow.
- Trial build 0.1: solution with Core, App, Desktop and Android projects.
- Content pack format (schema 1) and the pack builder; a trial pack with Heidelberg Catechism questions 1-8
  (Schaff's English, 1877, with the project's own Afrikaans).
- Card feed with a catechism card, an animated route on de Stoop's 1542 map, a timeline and an end card.
- Search in Afrikaans and English, with matches marked.
- "Animations off" read from Android, KDE, GNOME and Windows.
- 33 tests, including phone-sized screen pictures.
