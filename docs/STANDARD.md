# Berea: development standard

Berea is a free, offline Afrikaans Bible study guide (Bybelstudiegids), for
Windows, Linux and Android. This document is the rulebook for its code,
its content and its releases. It applies to everyone who works on Berea.

- **It builds on two of Jan's project documents:**
  - the LL coding standard, whose **commenting standard applies in full**;
  - the Avalonia handover for his C# desktop apps.
- **Where this document differs from them, this document wins for Berea.**
  The differences are listed in section 0.
- **It rests on a technical research briefing of 20 Dec 2026.** Versions and
  platform facts were checked then. The platform watch list (section 15) says
  what to check again, and when.

Written 20 Dec 2026. All text is in British (South African) English, except
what the app shows its users, which is Afrikaans.

## 0. Differences from the other project documents

| Rule elsewhere | Berea | Why |
|---|---|---|
| Avalonia handover: Windows and Linux only, no Android; use the `avalonia.mvvm` template | Windows, Linux **and Android**; use the `avalonia.xplat` template, keeping only the Desktop and Android heads | Berea is a phone app first. This exception is for Berea only. |
| Avalonia handover: words files British English first, Afrikaans may follow | **Afrikaans first**: `Strings.resx` is Afrikaans, `Strings.en.resx` is English | Berea is an Afrikaans app. |
| Report and Suggest go through a Google Apps Script relay | **Berea's own relay** (`relay/berea-relay.gs`), with its own key that reaches only Berea's repository; nothing is shared with another project. It is the one exception to "no Google service handles user data" | Jan's decisions, 21 Dec 2026: the person sends only the text they checked; each project gets its own relay, written for it. |
| LL standard: constants in UPPER_CASE | Constants in PascalCase | The C# convention; analysers and contributors expect it. |

## 1. Decisions

| Area | Decision |
|---|---|
| Language and runtime | C# on **.NET 10 LTS**, pinned in `global.json`. Not .NET 11: it changes the Android runtime, and its cold start measured slower in early tests. |
| User interface | **Avalonia 12.2.x**, Fluent theme, MVVM with CommunityToolkit.Mvvm |
| Targets | Windows (x64), Linux (x64), Android 7.0 and later (minSdk 24, targetSdk 36) |
| Data | SQLite through Microsoft.Data.Sqlite with the bundled `e_sqlite3` engine (FTS5 full-text search) |
| Cryptography | NSec (libsodium): Ed25519 signatures for content packs; XChaCha20-Poly1305 and HKDF for sync from 1.1 |
| Animation | Drawn in code with Avalonia's own animation system. **No Lottie in 1.0**: the package depends on a preview build of SkiaSharp. Revisit after 1.0. |
| Card feed | A **paged** control: one card per swipe, with buttons for previous and next. Not a free-scrolling list: Avalonia issue #22749 makes kinetic scrolling stutter on Android. |
| Distribution | Own website and GitHub Releases (signed APKs), Obtainium, IzzyOnDroid; Flathub and a `.tar.gz` for Linux; a zip and an installer for Windows. **Not F-Droid**: it cannot build .NET apps from source. **Google Play** later: the app is kept ready for it (an App Bundle built with `-p:BereaStore=Play`, no self-updating, no install permission, a privacy policy in `PRIVACY.md`), but nothing is sent to Play until Jan decides. |
| Editor | VS Code with C# Dev Kit and the Avalonia extension, or JetBrains Rider (free for non-commercial use, which Berea is) |

## 2. Workstation setup (Kubuntu) and upgrades

1. **.NET 10 SDK, Microsoft's own build.** Install it with Microsoft's
   `dotnet-install.sh` script (Microsoft's "scripted install" for Linux), not
   with Ubuntu's `dotnet-sdk-10.0` package: Ubuntu builds .NET from source, and
   those builds cannot install the Android workload. `global.json` accepts any
   10.0 feature band, but no prerelease.
   - Add `export AVALONIA_TELEMETRY_OPTOUT=1` to `~/.bashrc`. Avalonia's build
     tools otherwise send anonymous statistics about the build machine; this is
     allowed without a paid licence. It concerns builds only, never the app's
     users.
2. **Android workload:** `dotnet workload install android`.
3. **JDK:** Microsoft OpenJDK 21, the version Microsoft tests .NET for
   Android against.
4. **Android SDK:** `dotnet build -t:InstallAndroidDependencies` on the
   Android project installs it.
5. **Templates:** `dotnet new install Avalonia.Templates`, then
   `dotnet new avalonia.xplat`. Delete the Browser and iOS heads, and build
   the fresh solution once **before** adding any code. The 12.0 templates were
   broken at release, so make sure the starting point works.
6. **Test devices:** one cheap Android phone and one recent one, both with USB
   debugging. `dotnet run` on the Android project deploys to a connected phone.

**Upgrade rule:**

- Avalonia, .NET and package versions change **only right after a release**,
  never while one is being prepared.
- A new major version is adopted only from its second or third point release
  (x.1 or x.2), not at x.0.

## 3. Solution structure

| Project | Target | Holds | May reference |
|---|---|---|---|
| `Berea.Core` | `net10.0` | Models, content-pack reader, search, user database, sync engine (1.1), interfaces for platform services | nothing with "Avalonia" in its name |
| `Berea.App` | `net10.0` | Views (`.axaml`), view models, `Styles/Berea.axaml`, `Strings.resx`, the composition root | `Berea.Core` |
| `Berea.Desktop` | `net10.0` | `Program.cs`, desktop start-up, desktop implementations of platform services, packaging | `Berea.App` |
| `Berea.Android` | `net10.0-android` | Application and activity classes, manifest, Android implementations of platform services | `Berea.App` |
| `Berea.Core.Tests` | `net10.0` | xUnit tests for Core | `Berea.Core` |
| `Berea.App.Tests` | `net10.0` | Avalonia.Headless tests for view models and views | `Berea.App` |
| `tools/Berea.PackBuilder` | `net10.0` | The content-pack builder (a build tool for developers; users never run it) | `Berea.Core` |

Folders: `src/` for the four app projects, `tests/` for the tests, `tools/`
for build tools, `docs/` for this standard and the release plan, `content/`
for the source texts the packs are built from.

**Platform differences sit behind interfaces in `Berea.Core`,** implemented
once per head and chosen at start-up. The rest of the code never asks which
platform it runs on. The interfaces so far:

- `IReducedMotionSource`, `IShareService` and `IScreenCutout` (in Alpha 1); `IThemeSwitch` and `ILinkOpener`
  sit in `Berea.App` instead, because what they use is Avalonia's (its theme, its launcher). Where updates come
  from is not an interface but a value, `UpdateSource`, which the Google Play build replaces
- `ILocalNetworkPermission` (1.2, for Wi-Fi sync)

Where .NET already works the same on every platform, no interface is made: the
pack library's folder, for example, comes from .NET's own "local application
data" folder on all three platforms.

**Avalonia 12 on Android differs from most tutorials online**, which still
show the 11.x pattern:

- The activity inherits the non-generic `AvaloniaMainActivity`.
- An `[Application]` class derives from `AvaloniaAndroidApplication<App>`.
- The view comes from `MainViewFactory`, because Android can recreate the
  activity at any time.

## 4. Build settings

`Directory.Build.props` and `Directory.Packages.props` hold these for every
project; each setting is commented in the file.

- **Nullable reference types on, and warnings are errors.** Nothing is
  released with a known warning.
- **Microsoft's recommended analysers,** with code style checked at build
  time (`.editorconfig`).
- **The XML documentation file is generated.** A public or protected member
  without a doc comment (CS1591) therefore stops the build. This enforces the
  commenting standard automatically.
- **Central package versions:** one version of each package for the whole
  solution. A project file names a package but never its version.
- **Lock files:** each project's `packages.lock.json` is committed. On CI, a
  restore that would change it fails.
- **Deterministic builds.**

## 5. Code style and naming

This follows Microsoft's .NET coding conventions. `.editorconfig` encodes
them, and CI checks them with `dotnet format --verify-no-changes`.

- **Identifiers are in English** (`ContentPack`, `SearchService`).
  Everything a user reads is Afrikaans and lives in the words files
  (section 8).
- **Names:**
  - PascalCase for types, methods, properties, events and constants
  - `_camelCase` for private fields
  - camelCase for parameters and locals
  - interfaces start with `I`
  - async methods end in `Async`
- **Layout:**
  - one type per file, named after the type
  - file-scoped namespaces matching the folder
  - braces always, each on its own line
  - lines of at most 120 characters
- **These carry over from the LL standard:**
  - at most 3 parameters (more go in one options record)
  - no nesting deeper than 3
  - no nested `? :`
  - no parameter given a new value
  - no unused code
  - no commented-out code
- **Types are always written out,** never `var`: every line shows what kind of
  value it holds, as in C (`ContentPack pack = ContentPack.Open(path);`).
- **Errors:**
  - Exceptions are for the unexpected. Expected outcomes (a pack not found, a
    search with no results) are return values.
  - Every `catch` either handles the error, or logs it and says why it
    carries on.
  - An empty `catch` has a comment saying why nothing needs doing.

## 6. Commenting standard, in C#

The LL commenting standard applies in full. In C# it looks like this.

**Every file** starts with a short header comment saying what the file is for
and where it fits:

```csharp
// SEARCH: full-text search over the installed content packs, in Afrikaans and English.
// Packs are ATTACHed to one connection so a single query covers every work.
```

**Every type and every member that is not private** gets XML documentation:

- `<summary>`: what it does, as a command.
- `<param>`: every parameter, with its unit and what null or empty means.
- `<returns>`: what comes back, including when nothing is found.
- `<exception>`: what it throws, and when.
- `<remarks>`: *why* something is the way it is. Platform workarounds name
  the issue number. Textual or theological decisions say where they were
  decided.

**Private members that are not obvious** get a summary too.

Example:

```csharp
/// <summary>
/// Open a content pack read-only and check that this version of Berea can read it.
/// </summary>
/// <param name="path">Full path of the <c>.berea</c> file on this device.</param>
/// <returns>The opened pack, ready for reading and searching.</returns>
/// <exception cref="PackTooNewException">
/// The pack's schema is newer than this app understands; the user must update Berea.
/// </exception>
/// <remarks>
/// Packs are opened with <c>Mode=ReadOnly</c>, so a fault in the app can never damage the texts.
/// </remarks>
public ContentPack OpenPack(string path)
```

**Inside the code**, comments explain why, not what:

- **Every regular expression** shows an example of what it matches:
  `// "Vraag 12" -> 12`.
- **Every constant** says what it is and where its value comes from.
- **Every number with a unit** says its unit: `// milliseconds`, `// dp`.
- **Every workaround** names its reason and issue:
  `// Paged, not scrolled: kinetic scrolling stutters on Android (Avalonia #22749)`.

**XAML files** start with an `<!-- -->` comment saying what the view shows.
Any part that is not obvious gets a comment.

**A wrong comment is a bug.** Change it in the same commit as the code.

## 7. Architecture

- **MVVM, strictly layered:**
  - **Models and services** (`Berea.Core`): plain C#, unit-tested.
  - **View models** (`Berea.App`): `ObservableObject` with
    `[ObservableProperty]` and `[RelayCommand]`. They hold display-ready
    state, make no Avalonia calls, and are tested headless.
  - **Views:** XAML with compiled bindings (`x:DataType` on every view) and
    no logic in code-behind. Code-behind is allowed only for what XAML cannot
    express, with a comment saying why.
- **Dependency injection:** `Microsoft.Extensions.DependencyInjection` with a
  single composition root in `App.OnFrameworkInitializationCompleted`. Each
  head registers its own platform services.
- **Views are paired with view models by hand,** in `App.axaml`'s
  `DataTemplates`, not found by name at run time: trimming on Android can then
  never remove a view.
- **Navigation** goes through one small `INavigationService`. View models
  never create views.
- **Nothing hard-coded that belongs in a file.** Words go in the words files,
  colours and sizes in the style file, texts in content packs, and lists that
  change in data files.
- **Validate once, at the source.** Input is checked where it enters the code:
  the view model that reads what the person typed, or the loader that reads a
  file or a download. Code that receives values already checked trusts them
  and does not check them again. If raw input can reach a method by more than
  one route, each route that takes it in is a source and checks it.
- **What a device has saved keeps working.** A new version must open whatever
  an older one saved. A new setting gets a default that matches how Berea
  behaved before it existed; a stored name never changes, even when the code's
  name does (the guide is still stored as `tutorialSeen`); nothing is removed
  while an older version could still write it. Packs follow the same rule
  through their schema number (section 10), and a published pack's ids and
  source references never change, because bookmarks are keyed by them.

**Checked against the two architecture guides Jan named (21 Dec 2026):** the
Avalonia guide *Architecture* (v11 docs, "Building cross-platform
applications") and *Avalonia and ReactiveUI: MVVM, DI, Clean Architecture*
(Medium, C# Programming).

- **Already followed:** the domain and business code (`Berea.Core`) knows
  nothing of the UI; platform features sit behind interfaces with an
  implementation per head (the Avalonia guide's provider pattern: share,
  reduced motion, screen cut-out); one DI container built at
  start-up, with lifetimes chosen deliberately; compiled bindings with
  `x:DataType`; long work runs asynchronously and updates the screen when done.
- **Chosen differently, on purpose:** CommunityToolkit.Mvvm, not ReactiveUI
  (the article itself calls the Toolkit the simpler choice; Berea's view models
  need nothing reactive); views paired by hand in `App.axaml` rather than a
  name-based ViewLocator (safe under Android trimming).
- **Known gaps, to fix next:**
  - the `INavigationService` above was never built: the shell navigates through
    events from the screens; navigation moves into that one service.
- **Fixed (21 Dec 2026, proef.16):** no view model touches Avalonia any more:
  the theme goes through `IThemeSwitch` (Avalonia's version in
  `AvaloniaThemeSwitch`), the shell gives the cut-out as a number
  (`CutoutTop`, made into padding by `TopInsetConverter`), and the step-by-step guide
  names its icon (`IconKey`, looked up by `ResourceKeyConverter`). Services are
  registered in groups, one method each (`AddPlatformDefaults`,
  `AddBereaCore`, `AddBereaContent`, `AddBereaScreens`); they stay in
  `Berea.App` so `Berea.Core` keeps no dependency on a DI package.

**Checked against three more references Jan named (21 Dec 2026):**

1. *Scaling with .NET: How to Build High-Performance Applications* (C# Corner).
2. *Avalonia UI Succinctly*, "Building the User Interface with XAML" (Syncfusion).
3. The C# guide's Avalonia UI chapter, from 10.1 *Introduction* onward (csharp.labinator.com).

- **Followed:**
  - **Asynchronous work.** Everything slow (network, packs, update downloads)
    is `async` all the way down, with no `.Result` or `.Wait()` anywhere.
  - **Fast searching.** The packs are SQLite with an FTS5 index.
  - **No exceptions for expected outcomes.** A failed update check, a
    mismatched checksum and a refused update archive come back as results.
    Exceptions are caught only where .NET itself throws them, as with
    network and file errors.
  - **Layout in XAML, logic outside it.** XAML holds the layout, and C# makes
    controls only where they draw themselves (`CardFrame`,
    `InitialTextBlock`).
  - **Commands, not handlers.** Buttons are bound to commands. Code-behind is
    kept for what belongs to a view alone, such as scrolling a card into view.
  - **Shared core.** One core project with thin heads (Desktop, Android).
  - **Platform interfaces.** Platform features sit behind interfaces, picked
    at start-up through DI. One example is the Linux update channel, chosen
    with `OperatingSystem.IsLinux()`.
  - **Class-based styling.** Styles use classes and pseudo-classes
    (`:pointerover`, `:pressed`) in one style file.
- **Not applicable:** the server advice in the first article. Berea is an
  offline app on one device with no server of its own, so these don't apply:
  - EF Core, stored procedures and connection pooling;
  - Redis and other distributed caches;
  - Docker and Kubernetes, Azure services and load balancers;
  - Application Insights, which would also break the no-tracking rule in
    section 10.
- **Kept in mind:** profile before optimising (dotnet-trace / dotnet-counters
  when a screen feels slow), and `OnPlatform` for the few values that should
  differ between phone and computer, rather than repeating styles.

## 8. User interface

**One style file.**

- `Styles/Berea.axaml` holds every colour, font, size, spacing and corner
  radius as a named resource, in light and dark `ThemeDictionaries`, plus the
  control themes.
- Views use only those names: no colour values, font sizes or margins
  written in a view.
- The retro look (parchment, ink, red, teal, gold; EB Garamond and IM Fell
  English SC) lives entirely in that file.

**Words files.**

- Every sentence a user reads lives in `Strings.resx`. Afrikaans is the
  neutral language, and English is in `Strings.en.resx`.
- Views reach the words through a typed accessor.
- No user-facing word appears in C# or XAML.
- The confessions and other texts are **content**, not words: they live in
  content packs, never in resx.

**Proper Afrikaans:**

- **Spelling:** the *Afrikaanse Woordelys en Spelreëls* (1936 and 1960).
- **Anglicisms:** checked against the 2020 *Afrikaanse Taalgids*.
- **Words are checked in the project's dictionaries and wordlists first:** the
  *Woordelys en Spelreëls* (1960), the *Verklarende Afrikaanse Woordeboek*, the
  Afrikaans–Nederlands and Afrikaans–English dictionaries and the list of
  anglicisms. Proverbs and idioms are checked in Malherbe's *Afrikaanse
  Spreekwoorde en Verwante Vorme* (1924), so that a saying in a translation is
  one Afrikaans already has. The web is used only where these do not cover a
  word.
- **Translations read as Afrikaans:** short sentences in Afrikaans word order,
  no German or Dutch sentence structure, no literal idioms, and the author's
  tone kept, neither softened nor sharpened.
- **Word choices already made:** *hervorming*, *hervormingsbeginsels*, *leuse*,
  *kodebeskrywings*, *kode-opmerkings*, *versyfer*.
- **The apostrophe in ’n** is the typographic ’ (U+2019).

**Responsive layout** uses one shell whose layout follows the window's width,
never a fixed screen size and never a check for phone, tablet or computer. The
shell's grid is the container `shell`; container queries at the end of
`Styles/Berea.axaml` switch the layout. The widths are Google's window size
classes. There are never separate views per platform, and Android and the
desktop get the same rules, so a tablet in either orientation gets them too.

| Width (window size class) | Layout |
|---|---|
| Under 600 dp (compact) | One column, navigation along the bottom. English under the Afrikaans. |
| 600–840 dp (medium) | Navigation becomes a rail down the left (80 dp). |
| 840–1,200 dp (expanded) | The Biblioteek's tiles side by side; the Catechism's Sondae listed beside the text. |
| 1,200 dp and wider (large) | The feed opens like a book, two cards side by side (the view model turns two at a time); Instellings' cards stand two by two; with Engels on, Afrikaans and English side by side on a wider card. |
| 1,600 dp and wider (extra-large) | Everything is drawn 15 % larger, for the distance people sit from a monitor. |

- **The desktop window** opens at a share of the screen it is on (75 % of the
  free width, 85 % of the free height) and can be resized freely. Its only
  size rule is a minimum, the narrowest layout below which nothing fits.
- **Reading measures:** text columns keep a maximum width (`ContentMaxWidth`,
  `BilingualMaxWidth`) so lines stay readable on a wide window. These are
  typographic limits, not screen sizes.
- **Tested:** `LayoutFollowsTheWindowWidth` draws the main screens at one
  width per class and checks the navigation and the Sondae list move.

**Accessibility,** checked on every screen:

- Icon-only and composite buttons have `AutomationProperties.Name`.
  TalkBack otherwise reads their words twice (Avalonia #22616).
- Focus and tab order are logical, and everything works by keyboard.
- Touch targets are at least 48 × 48 dp.
- Contrast is at least 4.5 : 1 for body text, in both themes.
- The layout survives 200% font size. There is also an in-app reading-size
  slider.
- No information is carried by motion alone.
- **Text is not selectable** on cards: selection works poorly on phones. Every card has a **Deel** button
  instead, which shares a picture of the card exactly as it looks (buttons hidden, "Berea · Bybelstudiegids" at
  the bottom) with its text formatted for WhatsApp (`Controls/ShareButton.cs`, `IShareService`). A passage on a scroll is
  shared as an old letter instead (`Views/LetterView`), with a short caption; only scrolls do this.

**Animation:**

- Small movements (a card's text appearing, a year sliding in) last at most
  about one second. A story animation, such as a route drawn on a map, may take
  up to about seven seconds, plays once, never loops, and has a "Speel weer"
  button. At most three animations run at once on a screen.
- No entrance animations on items in virtualised lists: recycled items would
  replay them while scrolling.
- **Setting "Animasies":** *Aan / Af / Volg stelsel* (on / off / follow the
  system), defaulting to *Volg stelsel*. `IReducedMotionSource` reads the
  system setting, because Avalonia does not expose it:
  - Android: `ANIMATOR_DURATION_SCALE` = 0
  - KDE and GNOME: their animation settings
  - Windows: `SPI_GETCLIENTAREAANIMATION`
- **Animations off** puts a `reduced-motion` class on the root. That class
  removes transitions and shows each animated card's final frame. Short
  opacity fades may stay.

**Icons** (`Styles/Berea.axaml`, one geometry each, drawn as woodcut-style line work on a 48 × 48 grid; every
object is one a reader of the 1500s would know):

| Action | Icon |
|---|---|
| Vlugskrif, Biblioteek, Soek, Instellings (menu) | scroll, book on a lectern, reading glass, key |
| Deel | sealed letter |
| Inhoud (a book's contents menu, top right) | printer's leaf, ❧ (replaced three bars in 0.4.16) |
| A chosen sentence (in the margin) | pointing hand (manicule), with a quill underline |
| Kopieer, Deel teks, Deel kaart (chosen sentences) | two written pages, quill, sealed letter |
| Boekmerk | ribbon in a closed book |
| Wys Engels | facing pages, A and E |
| Terug | broad arrow (replaced the printers' pointing hand in 0.4.10) |
| Meld 'n probleem aan, Stel iets voor | bell, candle |
| Kategismus, Persone (Biblioteek tiles; Boekmerke uses the ribbon) | clasped book, portrait in an oval frame |
| A common question (Soek), the step-by-step guide | quill question mark |
| Opdatering | printing press |

Icon-only buttons carry their name for screen readers (`AutomationProperties.Name`) and as a tooltip.

**Card scenes (0.4.17, Jan's choice of 25 Dec 2026).** Some cards carry a small, gentle cartoon that fits their
words (`Controls/SceneView`, `Controls/Scenes`), to draw people into reading; most cards stay plain pages. The rules:
figures are faceless and simple, as in the period's woodcuts; nothing is mocked and nothing is slapstick; God and
Christ are never drawn (Heidelberg Catechism, questions 96 to 98); a scene shows only what its card's source says (so,
for example, no hammer on the church door for 31 October 1517, where the letter to Albrecht is what is documented).
Scenes are drawn in code, move only while on screen, and stand still under *Animasies af*.

**Themes.** Every colour is a brush in the style file's `ThemeDictionaries`, once for *Light* (parchment) and once
for *Dark* ("Leerband by kerslig": an oxblood leather page lit by a candle, cream ink, vermilion rubrics, gilt
edges; never a plain black screen; Jan's choice of 21 Dec 2026, mix of options A and B), and is used through `DynamicResource`, so *Instellings > Tema* (lig, donker,
volg die toestel) works at once. A colour that serves both as a background and as text gets two keys (for example
`HoverBrush` beside `GoldLightBrush`), so each theme can keep its contrast.

**The old-book look is the same in both themes.** Every card is a `Controls/CardFrame`, which draws the face, the
paper or leather grain (`Assets/Images/grain-*.png`), a gilt double rule, a gold-tooled dotted line and a corner
piece in each corner; the feed's cards also get a headpiece (the `Headpiece` geometry). Answers open with a large
red initial (`Controls/InitialTextBlock`). The page has the grain and a candlelit gradient (`PageBrush`). The logo
is blue on parchment and gilt on leather (`waterpoort-logo-gilt.png`). Ornaments are shapes in code and geometries in the
style file; their colours come from the style file only.

**Every button style sets its hovered and pressed colours and border** (`:pointerover` and `:pressed` on the
template's ContentPresenter). On a phone a tapped button stays "hovered", so a missing state shows Fluent's grey
and loses the border.

**Soek, before anything is typed,** shows questions people often ask (`Assets/Search/questions.json`). Each one
names the Catechism question that answers it; tapping it searches and opens that answer first. Berea never
answers in its own words. A test checks that every question opens its own answer.

**On Android** Berea runs full screen (sticky immersive), asked for through Avalonia's insets manager
(`ShellView`: edge to edge, system bars hidden). Avalonia's "safe area" is **not** used: it also counts the hidden
bars and left a large empty band at the top. The activity measures only the camera cut-out
(`DisplayCutout.SafeInsetTop`) and passes it through `IScreenCutout`; the shell keeps just that strip clear. Both side edges are kept from the back gesture
(`MainActivity`), so turning a card never closes the app; the swipe home from the bottom always works. The
phone's back moves back inside Berea (`ShellViewModel.GoBack`) and only leaves the app from the feed's first
card.

**Start-up:**

- **The first time,** a short step-by-step guide (`Assets/Guide/guide.json`) shows everything: the menu icons,
  swiping, reading, Wys Engels, Boekmerk, Deel, choosing sentences and Instellings. It can be skipped and opened
  again from Instellings.
- **After an update,** a pop-up shows *Wat het verander of bygekom* (`Assets/Notes/notes.json`, one numbered
  note per build, Afrikaans and English), once, in neutral words that state what changed and why, never
  addressed to the reader (Jan, 25 Dec 2026). A new installation gets the guide instead. Pop-ups wait their
  turn, one at a time, so a notice never replaces another unseen.
- **The guide is kept up to date with every release (Jan, 25 Dec 2026).** Every feature people can see gets a
  guide step in the same release, and a step whose words no longer match the app is corrected in that release.
  Each step carries `since`: the number of the update note that brought it. After an update the pop-up offers
  *Wys my hoe*, which shows only the steps newer than the notes already seen; with no new steps there is no
  button. A test (`SelectionTests.EveryGuideStepIsComplete`) checks each step's icon, its words in both
  languages and that its `since` names an existing note; whether a feature was left out of the guide is checked
  by hand before each release.
- **Every time,** Berea checks for a new version. A new version shows a pop-up whose *Kyk* opens Instellings
  with the update card in the middle of the screen (a waiting request, `IsUpdateCardWanted`, which the settings
  view answers once laid out). A failed check is tried twice more (after 3 and 8 seconds), because just after
  an update is installed the first try often has no connection yet; only then is Jan's notice shown word for
  word (`Update_Offline`), with *Meld aan*.

**The feed:**

- Paged one card per sideways swipe, with previous and next buttons (two at a time on a wide window).
  Sideways, so up and down stay free for scrolling a long card.
- **It does not end** (Jan's decision, 21 Dec 2026: ten cards are finished too quickly). Today's cards come
  first, followed by a card that offers to go deeper ("Jy het vandag se Sondag deurgewerk"); as the reader
  comes within three pages of the end, the next days' cards are added. The Catechism moves on Sondag by Sondag;
  nothing else is repeated in a session until everything has been shown once. The position reads "Kaart 12",
  without a total.
- Still no streaks, counters, badges or reminders: the feed is there to read, not to keep people hooked.

## 9. Data

**Content packs.**

- **One SQLite file per work,** for example
  `heidelberg-1.1.0.berea`, built by `tools/Berea.PackBuilder` from the source texts
  in `content/`.
- **Each pack holds:**
  - a `pack_info` table with id, title, version, `pack_schema`, licence and
    attribution
  - the structure (sections and passages, each with its source reference)
  - Afrikaans and English text side by side
  - editorial notes in their own table, never mixed into the text
  - full-text indexes built when the pack is built, not on the phone
  - from schema 2, each passage's Scripture references (references only, never Bible text), in Afrikaans
    abbreviations such as `Rom. 3:20`
- **Packs are always opened read-only.** The app refuses a pack whose
  `pack_schema` is newer than it understands.
- **`catalogue.json`** lists every pack with id, version, schema, size,
  SHA-256 and attribution. It is signed with Ed25519. The public key is built
  into the app, and the private key is kept offline (section 14).
- **A download** is checked in this order: signature, then SHA-256, then
  `PRAGMA integrity_check`. Only then is the file moved into place, in one
  step. Because of the signature, packs can be hosted anywhere (GitHub
  Releases is enough).
- **The 1.0 packs are bundled with the app,** so it works fully offline on
  first launch. Downloads are for corrections and new works.

**The study notes (Ondersoek)** are kept in a file of their own, `notes.bin`,
apart from the settings:

- Always encrypted with AES-256-GCM (`Berea.Core/Notes/NoteCipher`). The key
  comes from the platform (`INoteKeySource`): on Android it is itself
  encrypted by a key in the Android Keystore, which cannot leave the phone; on
  the desktop it is a file only the user's account may read.
- Rewritten whole in one step on each save; an emptied note is removed; a note
  is at most 20 000 characters. No cache, log or old copy is kept, so the
  storage never grows beyond the notes themselves.
- If the key or the file cannot be read, the notes are never overwritten.
- Moving notes to another device goes only through an export file locked with
  the person's own password (PBKDF2-SHA256, 600 000 rounds, then AES-256-GCM).
  On import the newer note of a study wins.
- Android's backup stays off (`android:allowBackup="false"`); study pages and
  the locked app are kept out of screenshots (`IScreenPrivacy`).
- Text boxes for notes and passwords ask the keyboard not to learn from them
  (`TextInputOptions.IsSensitive`).

**The user database** holds bookmarks, reading position and settings.

- It is a separate SQLite file. User data is never written into a pack.
- Its schema is versioned with `PRAGMA user_version`.
- Migrations are numbered, run forward only, each in a transaction at
  start-up, and every one is tested from every released version.

**Search (FTS5).**

- **Tokeniser:** `unicode61 remove_diacritics 2`, so ê, ë, ô, î and û match
  their plain letters. This is deliberate: "sê" and "se" become one search
  term, but nobody fails to find a word for want of a circumflex.
- **Apostrophes:**
  - Packs are indexed exactly as written, so snippets keep the proper ’n: the
    tokeniser itself treats every apostrophe as a separator, so "’n" is
    indexed as "n".
  - What a user types is cleaned first: ’, ‘, ʼ, ' and ` become spaces, so
    every way of typing "’n" searches the same.
  - `'` is **not** added to `tokenchars`, or "’n" and "n" would stop matching
    each other.
- **No stemming:** none exists for Afrikaans, and a Dutch stemmer damages
  Afrikaans words. Prefix indexes (`prefix='2 3'`) allow searches such as
  `genade*`, and a small hand-kept table of word variants is added to the
  query.
- **Each language has its own index table,** so each can be tuned on its own.
- **Search finds passages and shows them.** It never writes its own answer.

## 10. Privacy and the network

**What may leave the device:**

| What | When | Where to |
|---|---|---|
| Pack downloads (request only, no identifier) | When the user downloads a work | The pack host |
| Update check: a plain download of `version.json` (Linux: `version-linux.json`), then of the APK or archive (no identifier) | Every time Berea opens (always on, Jan's decision of 21 Dec 2026), and when the user taps *Kyk vir opdaterings*. The check sends nothing about the user. | GitHub Releases |
| A problem report or suggestion | Only when the user presses Send | Berea's feedback endpoint |
| Weekly component counts | Only if the user switched them on (off by default) | Berea's counter endpoint |
| Encrypted sync data | Only if the user chose that sync method (1.1) | The chosen folder, the other device, or the sync server |

Nothing else leaves the device. In particular, these never do: what is read,
what is searched, notes, reading position, a device identifier, or an install
date.

**No Google, Firebase, crash-reporting or analytics library** may be added.
The **Report** and **Suggest** buttons (Instellings → Terugvoer):

- **The user writes** the message: for a problem, where it is, what happened
  and how often; for a suggestion, a name, the idea and (optionally) why. No
  name or email is asked for: feedback is anonymous.
- **A line about the device** (Berea version, platform, operating system) goes
  with every message. The check step shows the whole message, that line
  included, exactly as it will be sent.
- **Nothing is attached automatically:** no logs, no screenshots.
- **Stuur sends it straight away** and the form closes back to Instellings,
  which says thank you. The person needs no account and never sees another
  site. If sending fails, the form stays open with everything typed.
- **It becomes an issue** on the public repository, labelled `bug` or
  `enhancement`, filed by **Berea's own Google Apps Script relay**
  (`relay/berea-relay.gs`, set-up in `relay/README.md`), with Berea's own
  fine-grained key (the `berea` repository only, Issues only). Jan's decision
  of 21 Dec 2026: the relay sees only the message and the sender's network
  address, never anything stored in the app. Code or services from another
  project are never reused as they are: each project gets its own, adapted.
- **No relay address yet** (an empty `relayUrl`): Stuur says that this version
  cannot send feedback yet and that the next update puts it right.
- **The report shows words, not internal names:** the area is written as the
  person saw it, never as a words-file key.

**Component counts (from 1.1):**

- They are kept on the device per week, for example `search.opened` and
  `feed.completed`.
- If switched on, they are sent once a week with no identifier, then deleted
  from the device.
- Settings shows the exact JSON that is sent.

**Sync (from 1.1)** is designed in the project plan's *Sinkronisering*
section:

- It is off by default, with three methods, each switched on only by the
  user.
- **Code:** 128 random bits shown as a QR code and grouped text. Keys are
  derived with HKDF.
- **Encryption:** data is encrypted on the device with XChaCha20-Poly1305
  before it leaves.
- **Conflicts:**
  - bookmarks and settings: last writer wins, using a hybrid logical clock
  - notes: both versions are kept
- **Deleting:** deletions are tombstones until every paired device has
  confirmed them.
- **Switching off** offers *hou* (keep) or *vee uit* (delete), shows exactly
  where the data is, and reports afterwards what was deleted where.

## 11. Content rules

These are the plan's principles, written as rules for whoever prepares a text.

1. **The source comes first.** Every text records its author, date, edition
   and source. Notes are kept apart from the text.
2. **Translations are faithful to the meaning:**
   - sentence for sentence, in natural Afrikaans, not word for word
   - nothing added, nothing left out
   - explanations go in a note, never in the translation
3. **English sources are public-domain editions** (for example Beveridge's
   1845 *Institutes*). Modern translations are never used, not even as a help.
4. **No modern Bible text.** Modern Bible translations are under copyright, so the app gives Scripture
   references, not their text. The exception is history: where a historical source quotes Scripture (a speech, a
   letter, a sermon, Burgon's own quotations), the text is shown as that source has it, in an out-of-copyright
   version of its own time, for example the Statenvertaling (1637) or the rhymed psalms of 1773.
   - Where such a source quotes a translation that is still under copyright, the quotation is kept short (a verse
     or two), stays within the person's own words and names its translation, as section 12(3) of the Copyright
     Act 98 of 1978 allows; anything longer is given as a reference.
   - The study works (the Catechism, the confessions, the Canons of Dordt, Calvin and the rest) always give
     references only, never the text, so that the reader opens a Bible to study the passage.
5. **History comes from primary sources,** and every person is described by
   their own church and convictions. Commentary and later opinion are not
   sources. Wikipedia and Britannica are never a source for history or
   science: they may only lead to sources (and to period portraits).
6. **Copyright is checked before a text goes in a pack.** The pack records
   the licence or permission.
   - Engelbrecht (1953) is under copyright until the end of 2027. It is used
     only in our own words, with credit.
   - The Afrikaans confession texts need written permission. A fallback
     translation of our own is prepared alongside.
7. **Words that are offensive today are replaced** with acceptable terms,
   without softening the content:
   - the K-word becomes "swart mense", or the people's own name
   - "Hottentot" becomes "Khoikhoi"
8. **A shared word list** keeps key terms (justification, sanctification,
   election and others) translated the same way everywhere.
9. **Corrections come in through the Report button** and are released as a
   new pack version, with the change recorded in the pack's notes.
10. **Person profiles** (the *Persone* gallery) are factual and serious:
    - life dates, places, church, office, and the works and events that
      matter, each with its source
    - links to that person's works in the library and their entries on the
      timeline and maps
    - no likes, follows, comments, ratings or anything that keeps score
    - a portrait only if it is a period likeness in the public domain (a
      painting, engraving or old photograph), with its source and licence
      recorded; otherwise a plain frame with the name, never an invented face
    - portraits live in `Assets/People/Portraits`, cropped to head and
      shoulders and toned sepia so they read as one set of old prints; the
      credit (what, who, when, where it is kept, licence) is in
      `persone.json` and shown on the profile; Wikimedia Commons is used only
      to find pictures (project rule), mostly the Rijksmuseum's CC0 prints
11. **"Op hierdie dag" entries** (`Assets/Feed/feed.json`, `days`) are only about
    the faith and church life of the Christian Afrikaner: worship, baptism,
    schooling in the faith, ministers, burial and comfort, vows, letters of
    faith. Each one states plainly what the source says and no more (for
    example, Louis Tregardt's diary records no services, so no card claims
    one). Quotations are a few words from a public-domain original, in its own
    spelling. Each entry has its source with page numbers.
12. **Faith first.** The app exists to strengthen faith in Christ through the
    works themselves, for readers whose faith may be weak as well as strong.
    History goes in where it shows that faith being lived. Politics and
    present-day debates stay out, even where a case could be made. The app
    carries no verdict of its own, and nobody's personal opinion.
13. **The order of sources** (25 Dec 2026):
    - first, documents from the time itself (journals, letters, minutes,
      church acts, the original prints)
    - then older works close to the events, preferably those that print the
      documents
    - later works (for example reference sets such as *Kennis*, 1987) only as a
      cross-check. Where a later work adds to, softens or changes what the older
      sources say, the older sources are followed, and the difference is put
      to Jan before anything goes in.
    - where sources disagree (for example on a number), the app gives the
      figure with its source, or leaves it out.
14. **A text that exists in more than one version names each version's
    source.** No wording is shown as the only original when it was written
    down later (for example the Gelofte, recorded in different versions).
15. **History is told as the sources tell it,** with what is to the people's
    credit and what is hard, in their own words. Nothing is hidden and
    nothing is added.
16. **Politics only where faith shapes it.** A political or military event
    belongs in the app only where the sources show faith at work in it: a
    decision taken with an appeal to Scripture, to prayer or to conscience
    before God, in the person's own words. Such a card says what happened,
    gives the reason as the person gave it, and cites the page. Politics
    for its own sake stays out.
17. **A person's own account is marked as theirs.** Memoirs, speeches and
    letters are cited as what the person says ("Kruger vertel…"), not as
    settled fact.

## 12. Testing

- **`Berea.Core.Tests` (xUnit)** covers:
  - opening a pack and refusing a newer one
  - checking signatures and checksums
  - search, against a small test pack: diacritics, ’n, prefixes, both
    languages
  - every database migration
  - from 1.1, the sync merge rules, including conflicts and tombstones
- **`Berea.App.Tests` (Avalonia.Headless)** covers:
  - view models
  - bindings resolving
  - navigation
  - the `reduced-motion` class removing transitions
  - the feed carrying on past today's cards without repeats
  - the layout at one width per window size class
- **Manual tests on every alpha and beta:**
  - both test phones
  - TalkBack on Android, Orca on Linux, NVDA on Windows
  - 200% font size
  - dark theme
- **No release with a failing test.**

## 13. Version control, versions and the changelog

- **Repository:** on Jan's personal GitHub, **JannieLombardSA**.
- **Commits:**
  - each commit is made as Jan
  - the message says what changed and why
  - no tool-generated signatures or markers anywhere (code, comments,
    commits, co-author lines, package names)
- **Branches:** `main` is always releasable. Work happens on short-lived
  branches that pass CI before merging.
- **App versions** follow Semantic Versioning: 0.x before 1.0, then
  MAJOR.MINOR.PATCH.
  - The Android `versionCode` is `(major × 10000 + minor × 100 + patch) × 1000 + build`, where *build* is
    the build server's run number (0 on a laptop). It is set once, in `Directory.Build.props`, and rises with
    every trial build, so each one installs as an update. 0.1.0 build 12 is `100012`, shown as
    `0.1.0-proef.12`.
- **Content packs have their own versions.** A corrected Heidelberg pack is
  1.0.1 without a new app release.
- **Changelogs:**
  - `CHANGELOG.md` follows "Keep a Changelog", with an *Unreleased* section
    at the top, in English for contributors.
  - Release notes for users are written in Afrikaans.

## 14. Builds, signing and keys

**GitHub Actions** (`.github/workflows/ci.yml`):

- **On every push:** format check, build and tests on Linux, and a trial APK kept for two weeks.
- **On every push to `main`:** the trial APK and its `version.json` replace those on the `trial`
  pre-release. The downloads are named `waterpoort_p<version>_<proef>` (Jan, 23 Dec 2026: "p" for proef), e.g.
  `waterpoort_p0.4.2_31.apk`; the earlier builds' downloads are taken down, and `version.json` and
  `version-linux.json` keep their names, because every installed copy looks for exactly those. Berea reads that
  `version.json` every time it opens (and on *Instellings > Kyk vir opdaterings*). When a newer version is out, it
  says which, how large the download is, and that Google Play's rules no longer let it update itself, with a
  button that downloads the new version in the browser (the download page if that fails). The person installs it.
  Berea downloads and installs nothing itself (from 0.4.0; until then it did, and 0.4.0 was the last version
  delivered that way). Android itself refuses an update signed with a different key.
- **Google Play, on every push:** an Android App Bundle built with `-p:BereaStore=Play` (no update check: Play
  keeps that copy up to date) and a check that every native library suits 16 KB memory pages
  (`packaging/android/check-page-size.py`). The bundle is kept as an artifact only; nothing goes to Play.
- **Linux, on the same pushes:** `waterpoort_p<version>_<proef>_linux-x64.tar.gz` (made by `packaging/linux/make-archive.sh`) and
  its `version-linux.json` go on the same pre-release. The archive holds `waterpoort/install.sh`, which copies Waterpoort
  into `~/.local/share/Berea/program` and adds the menu entry, with no password. Berea checks
  `version-linux.json` the same way as on the phone and opens the download page; running the new download's
  `install.sh` puts the new version in place. Settings, bookmarks and packs in `~/.local/share/Berea` are never
  touched.
- **On a version tag:**
  - signed Android APKs (one for arm64, plus a universal one)
  - a Linux self-contained `.tar.gz`
  - a Windows zip
  - `SHA256SUMS`
- **The Flathub manifest and the Windows installer** are added during the
  alpha.

**Keys:**

| Key | What it signs | Kept |
|---|---|---|
| Android upload keystore | Every APK. Losing it means users can never update. | Two offline copies, never in the repository. Password in a password manager. On CI as an encrypted secret. |
| Pack-signing key (Ed25519) | `catalogue.json` | Offline only. Packs are signed on Jan's laptop, not on CI. |
| Windows code signing (SignPath Foundation, or Certum €49) | The Windows installer | With the signing service |
| Trial keystore (alias `berea-trial`) | Every trial APK, so each trial installs over the last. Never used for a release, so trial and release builds cannot replace each other. | In the repository encrypted (`signing/berea-trial.keystore.enc`); its password as the CI secret `TRIAL_KEYSTORE_PASS`, with Jan's copy offline |

The fingerprints of the Android certificate and the pack key are published on
the download page.

## 15. Platform watch list

Check these at every release, and in a yearly review every July. Google
Play's targetSdk floor rises each August.

| Item | Status, 20 Dec 2026 | Watch for |
|---|---|---|
| Avalonia #22749: kinetic scroll stutters on Android | Open | Fix; until then, paged feed only |
| Avalonia #22616: TalkBack reads button text twice | Open | Fix; until then, name every composite button |
| Heading levels not passed to TalkBack | Open (Avalonia 12.2.1) | Fix |
| Avalonia #19405: system reduced-motion setting | Open | Avalonia support, so our own detection can go |
| Android 17 (API 37): local network permission | Applies only when targeting API 37 | Needed for Wi-Fi sync (1.2); stay on targetSdk 36 until then |
| Google Android developer verification | Worldwide on certified phones in 2027 (month not announced) | Jan registered and paid on 21 Dec 2026; verification in progress (`docs/STATUS.md`) |
| .NET 11 CoreCLR on Android | Default from .NET 11 | Measure start-up before moving off .NET 10 |
| F-Droid and .NET | No .NET app on F-Droid | A from-source .NET build on F-Droid |
