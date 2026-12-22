# Contributing to Berea

Thank you for helping. Berea is a volunteer project: nobody is paid, and nothing is sold. Every contributor is
credited in the app unless they ask to stay anonymous.

## Before you start

Read [`docs/STANDARD.md`](docs/STANDARD.md). Two rules matter more than the rest:

1. **The app gives sources, it does not preach.** Texts are translated faithfully; explanations are notes, kept
   apart from the text.
2. **Nothing private leaves the user's device.** No library may be added that sends data anywhere.

## Ways to help

| Role | What it involves |
|---|---|
| Translator | Older public-domain English texts into natural, faithful Afrikaans |
| Language editor | Spelling, anglicisms and flow of the translations |
| Reader with theological knowledge | Report where a key term is not rendered faithfully |
| Historian | Primary sources for the history sections, especially the Reformation in South Africa |
| Designer | Cards, animations, icons, the overall look |
| Developer | The app itself (C#, Avalonia) |
| Tester | Use the app on different phones and computers and report what goes wrong |

Work is split into small pieces (one chapter, ten cards), so a little time still helps.

## Setting up (developers)

On Kubuntu or another Linux:

1. Install the .NET 10 SDK with Microsoft's `dotnet-install.sh` (not Ubuntu's `dotnet-sdk-10.0` package, which cannot
   install the Android workload), then `dotnet workload install android`.
2. Install Microsoft OpenJDK 21.
3. In `src/Berea.Android`: `dotnet build -t:InstallAndroidDependencies` to fetch the Android SDK.
4. Add `export AVALONIA_TELEMETRY_OPTOUT=1` to your `~/.bashrc` (Avalonia's build tools otherwise send anonymous
   statistics about your machine while building; the app itself never sends anything).
5. `dotnet build` and `dotnet test` in the repository root. Both must pass with no warnings.
6. `dotnet run --project src/Berea.Desktop` runs the desktop app; with a phone on USB debugging,
   `dotnet run --project src/Berea.Android` runs it on the phone.

## Sending a change

1. Read [`HANDBOOK.md`](HANDBOOK.md): where things are, the recipes for the common jobs, and the traps.
2. Make a branch from `main`.
3. Keep the change small and about one thing.
4. Comment the code as `docs/STANDARD.md` section 6 requires; the build refuses undocumented public members.
5. Run `dotnet format`, `dotnet build` and `dotnet test`.
6. Add a line under *Unreleased* in `CHANGELOG.md`.
7. Open a pull request saying what changed and why.

## Reporting a problem in a text

Use the **Meld aan** button in the app, at the passage concerned. It sends only what you write.
