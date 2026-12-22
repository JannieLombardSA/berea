# Berea handbook

The one page to read before changing anything. It says where things are, how the common jobs are done, and the
traps that have already caught someone. The full rules are in [`docs/STANDARD.md`](docs/STANDARD.md); what is
done and what is not is in [`docs/STATUS.md`](docs/STATUS.md).

## What Berea is, in code

An Afrikaans Bible study guide for Android and Linux (Windows later), written in C# with Avalonia 12 and .NET 10.
One shared app, two thin "heads" that start it on each platform. The texts are content packs (small SQLite files)
built from JSON in `content/`. No accounts, no analytics; the only network use is the update check and feedback.

## Where things are

| Folder | What it holds |
|---|---|
| `src/Berea.Core` | Plain C#, no Avalonia: packs, search, settings, feedback sending, the update check. Unit-tested. |
| `src/Berea.App` | The shared app: views (`Views/`), view models (`ViewModels/`), the one style file (`Styles/Berea.axaml`), the words files (`Resources/Strings*.resx`), data files and pictures (`Assets/`), platform-free services (`Services/`). |
| `src/Berea.Desktop` | Starts the app on Linux and Windows; the Linux update channel. |
| `src/Berea.Android` | Starts the app on Android; Android's own services (share sheet, animation setting, screen cut-out). |
| `tests/Berea.Core.Tests`, `tests/Berea.App.Tests` | Unit tests, and headless screen tests that draw every screen. |
| `tools/Berea.PackBuilder` | Builds the `.berea` packs from `content/`. |
| `content/<work>/<work>.json` | The source text of each work: Afrikaans, English source, references, labels. |
| `relay/` | The feedback relay (Google Apps Script), deployed by hand as "Berea terugvoer". |
| `packaging/` | The Linux installer and archive script; the Android 16 KB page check. |
| `docs/` | The standard, the release plan and the status page. |

## Commands

From the repository root. `AVALONIA_TELEMETRY_OPTOUT=1` keeps Avalonia's build tools from sending statistics.

```bash
dotnet format --verify-no-changes            # style; must be clean (per project if the Android workload is missing)
dotnet build -c Release                      # every project; warnings are errors
dotnet test                                  # all tests
BEREA_SCREENSHOTS=/tmp/shots dotnet test tests/Berea.App.Tests --filter "FullyQualifiedName~ScreenTests"
                                             # draws every screen to /tmp/shots, to look at by eye
dotnet run --project tools/Berea.PackBuilder # rebuild the packs after changing content/
dotnet run --project src/Berea.Desktop       # run the app on the desktop
dotnet publish src/Berea.Android -c Release -f net10.0-android -p:BereaStore=Play
                                             # the Google Play bundle (.aab); without BereaStore, the GitHub APK
```

## How the code is layered

```
View (XAML, compiled bindings)  ──DataContext──►  ViewModel (CommunityToolkit.Mvvm, no Avalonia calls)
                                                       │ gets services through the constructor (DI)
                                                       ▼
                                   Services in Berea.App (asset loading, links, update source)
                                                       │
                                                       ▼
                                   Berea.Core (packs, search, settings, feedback, update check)
```

- Views are paired with view models by hand in `App.axaml` (`DataTemplates`), never found by name.
- All services are registered once, in `Services/AppServices.cs`. A head registers its own platform services
  first (`App.PlatformServices`); `TryAdd` keeps them.
- Code-behind only for what XAML cannot express, with a comment saying why (for example the book opening, which
  starts from where the book stands on the laid-out shelf).
- Every colour, font, size and spacing is in `Styles/Berea.axaml`. Every word on screen is in both words files.

## Recipes

### Adding a screen

1. The view model in `src/Berea.App/ViewModels/`, with `[ObservableProperty]` and `[RelayCommand]`.
2. The view in `src/Berea.App/Views/` (`.axaml` with `x:DataType`, and a code-behind that only loads it).
3. Pair them in `App.axaml` under `Application.DataTemplates`.
4. Register the view model in `AppServices.cs`, or create it in the view model that opens it.
5. Every word in `Resources/Strings.resx` (Afrikaans) and `Resources/Strings.en.resx` (English).
6. Any new style in `Styles/Berea.axaml`, by class; nothing set inline.
7. A test, and a picture of the screen in `ScreenTests` at phone size and at the wide sizes.

### Adding a work (a confession, a book)

1. `content/<id>/<id>.json` with `id`, `version`, `titleAf`, `descriptionAf`, `order`, `englishSource`,
   `licence` and the passages (see `content/dordt/dordt.json`).
2. `dotnet run --project tools/Berea.PackBuilder`; commit the new pack in `src/Berea.App/Assets/Packs/`.
3. Its book on the shelf: an entry in `Assets/Library/shelf.json` (leather colour, frame, cover title, year,
   title page). A work without an entry still gets a plain book.
4. Its sources and translators in `Assets/Library/credits.json`.
5. The in-app notes (`Assets/Notes/notes.json`), `CHANGELOG.md` and `docs/STATUS.md`.

## Data on people's devices must keep working

People already have Berea, with their settings, bookmarks and reading places. A new version must open what an
older one saved.

- **Settings** (`Berea.Core/Settings/AppSettings.cs`, saved as JSON): a new setting gets a default that matches
  how Berea behaved before it existed. A stored name never changes, even when the code's name does (the guide is
  still stored as `tutorialSeen`). Nothing is removed while an older version could still write it.
- **Packs:** a newer pack schema may add, never change the meaning of what is there. Older packs must still open
  (the test `OlderSchemaPackStillOpens`). A pack newer than the app understands is refused with a message.
- **Bookmarks** are keyed `packId|SourceRef`; a pack's ids and source references never change once published.

## Rules worth repeating

- **Validate once, at the source.** Input is checked where it enters: the view model that reads what the person
  typed, or the loader that reads a file. Code that receives already-checked values trusts them.
- **Errors are results, not exceptions,** where something can be expected to fail (no network, a refused report):
  the update check and feedback sending return what happened, and the screen says it in plain words.
- **Do only what was asked.** A gap noticed on the way (an unused command, a missing test) is reported, not fixed
  unasked.
- **Ask before deviating.** If a request cannot be met with the existing controls, styles or patterns, ask how to
  handle it instead of inventing a workaround or changing a shared control.
- **Texts:** Scripture references only, never Bible text; every fact sourced; no Wikipedia or Britannica as a
  source; Engelbrecht only in Berea's own words until the end of 2027.

## Traps that have caught someone

- **Every push to `main` publishes a trial build,** and every tester's Berea then announces a new version. A push
  that changes only Markdown, `docs/` or `relay/` does not build (CI's `paths-ignore`); anything else does. Put
  related changes in one commit.
- **The Android project only builds where the Android workload is installed.** Locally, build and format the other
  projects one by one; CI builds Android.
- **`dotnet publish -r linux-x64` rewrites the lock files** (`packages.lock.json`). Do not commit those changes;
  `git checkout` them.
- **The PackBuilder rebuilds every pack,** including the Catechism's, whose file must stay exactly as published.
  After a run, restore it with `git checkout src/Berea.App/Assets/Packs/heidelberg-1.0.0.berea` unless its text
  changed.
- **The tests share one settings file.** A test must never depend on another having run first: open the section
  it needs and undo what it marks.
- **Style selectors and data templates:** a selector like `UniformGrid.tiles Button.tile` did not reach buttons
  made by a `DataTemplate`. Style the element by its own class (`Button.tile`) instead.
- **Avalonia draws both faces of a 3D turn.** The book's cover swaps its outside for its inside past 90 degrees in
  code (`Views/BookOpening.cs`).
- **The screen tests run on real time,** so an animation in a test is drawn at fixed moments instead
  (`BookOpening.Hold` and `ShowAt`), never caught by waiting.

## Before sending a change

`dotnet format`, `dotnet build -c Release` and `dotnet test` all clean; screens looked at where the change shows;
`CHANGELOG.md`, the in-app notes and `docs/STATUS.md` brought up to date in the same commit.
