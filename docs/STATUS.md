# Berea: where things stand

**The one page that says what is true now.** Every line was checked against its source on the date given, and the
last column says where to check it again. When something changes, this page changes in the same commit. If this
page and memory disagree, this page wins; if this page and the source disagree, the source wins and this page is
corrected.

Last checked: **21 December 2026, 20:15 (SAST)**, at commit `4b61f9c`.

## 1. The build people have

| What | Now | Checked against |
|---|---|---|
| Version | **0.2.0, Alpha 1**; trial build `0.2.0-proef.22` (versionCode 200022) | `Directory.Build.props`; trial `version.json` |
| Android | `Berea-trial.apk`, 28.1 MB, on the `trial` pre-release; signed with the trial key | GitHub release `trial` |
| Linux | `Berea-trial-linux-x64.tar.gz`, 47.8 MB, installed with `install.sh` into `~/.local/share/Berea` | GitHub release `trial`; `version-linux.json` |
| Windows | Built only on version tags; not released (planned for 1.1) | `.github/workflows/ci.yml` |
| Last CI runs | All three of today's latest pushes passed (14:41, 15:45, 17:03 UTC) | GitHub Actions |
| Download link for testers | https://github.com/JannieLombardSA/berea/releases/tag/trial | — |

## 2. What works

| Part | State | Checked against |
|---|---|---|
| Updates from inside the app | Android: download, checksum, phone's installer. Linux: download, checksum, swap the program folder, restart | `AndroidUpdateInstaller.cs`, `LinuxUpdateInstaller.cs`, `ProgramFolderUpdate.cs` and their tests |
| Report a problem / Suggest | **Working.** Berea's own relay (Google Apps Script "Berea terugvoer"), no GitHub account. Issues #3 and #4 arrived through it on 21 Dec from proef.17 | GitHub issues #3, #4 (footer "sonder ’n GitHub-rekening") |
| Feed | Today's cards, then a "go deeper" card, then it keeps going; every fact, person, timeline and history day shown once before any repeats | `FeedViewModel.cs`; test `FeedKeepsGoingWithoutRepeats` |
| Layout | Follows the window width (600 rail, 840 two panes, 1200 open book and EN/AF side by side, 1600 larger type), phone and desktop alike | `Styles/Berea.axaml`; test `LayoutFollowsTheWindowWidth` |
| Themes | Light (parchment) and dark (leather by candlelight), or follow the device | `Styles/Berea.axaml` |
| Other screens | Biblioteek (Kategismus reader with Sondag list, bookmarks, Persone), Soek with 11 common questions, Instellings, stap-vir-stap gids (8 steps), "what changed" pop-up | `Views/`, `Assets/` |
| Start screen (Android) | Ratel Taai Software logo on white | `src/Berea.Android/Resources` |
| Tests | 90 pass (Core 52, App 38); `dotnet format` clean | last local run before commit `4b61f9c` |

## 3. Content in the app

| Content | Amount | Source |
|---|---|---|
| Heidelberg Catechism | **All 129 questions, Sondag 1–52**, pack `heidelberg-1.0.0`; 14 editorial notes | English: public domain (dailycc transcription). Afrikaans: **Berea's own translation**, checked against the German of 1563, **not yet reviewed by an Afrikaans reader** |
| Op hierdie dag | 37 days | Engelbrecht (1953), Preller (1938), De Jongh (1987) and others, with page numbers |
| Facts | 28 | Primary documents and Engelbrecht, with page numbers |
| Timelines | 4: Sleuteljare van die Hervorming; Die Hervorming in Suid-Afrika; Die Hervormde Kerk in Transvaal; Opbou ná 1880 | as above |
| Persone | 11 (Luther, Calvyn, Zwingli, Knox, Ursinus, Olevianus, Frederik III, De Brès, Van Riebeeck, Van der Hoff, Kruger); 10 with period portraits, De Brès keeps his initial | `persone.json`; portrait credits on each profile |
| Map card | Luther on the way to Worms (1521) | `feed.json` |

Rules that apply to all of it: Scripture references only, never Bible text (where the Catechism quotes Scripture at
length, Q77, 92 and 119, the Afrikaans gives the content and the reference); one church, no preaching; every fact
sourced; Engelbrecht only in Berea's own words (his book is protected until the end of 2027); no Wikipedia or
Britannica as a source.

## 4. Open reports from testers

| Issue | From | Says | State |
|---|---|---|---|
| #1 | proef.10 | Persone needs portraits | **Done in proef.15** (portraits added). Still open on GitHub; can be closed |
| #2 | proef.10 | Reports must not go through GitHub | **Done in proef.16–17** (own relay; #3 and #4 prove it). Still open; can be closed |
| #3 | proef.17 | "Die taal en sinskonstruksie is nie lekker nie" | **Open.** Needs an Afrikaans read-through of the app's words and the translation |
| #4 | proef.17 | Check that Luther's name is spelt correctly | **Open.** Not yet looked at |

Nothing is closed or commented on GitHub without Jan's say-so.

## 5. Not done yet (Alpha, from the release plan)

1. Belgic Confession and Canons of Dort packs (waiting on decision 2 below).
2. Personal notes (bookmarks exist, notes do not).
3. The library by author and by confession (needs more than one work first).
4. A source on every Persone fact.
5. The first chapters of Calvin's *Institusie*.
6. The spike measurements (APK size, cold start on a cheap phone, smoothness) written down.
7. TalkBack walk-through.
8. One navigation service (the last gap against the two architecture guides).
9. Smaller Linux download (about 16 MB instead of 47.8 MB is possible; only if Jan asks).

## 6. Not seen with my own eyes

These are built and tested in code, but nobody has yet confirmed them on a real device. Do not report them as
working until someone has.

- The Ratel Taai start screen on a phone.
- The Linux update button pressed on a real screen (the first real test is the update after the one installed).
- The two-cards-side-by-side feed on a real tablet.

## 7. Jan's side

| Item | State as last known | How to check |
|---|---|---|
| Relay token (`GITHUB_TOKEN` in Berea terugvoer) | **Done**; reports arrive | Issues #3, #4 |
| Google Play developer account | Created and paid (21 Dec). Identity, trader status, device and phone verification were "action required" at 16:00 on 21 Dec; **not checked since** | Play Console home page |
| Register Berea's package with Google | Waits for the verification above. Package `io.github.jannielombardsa.berea`, trial key SHA-256 `8D:B2:8E:69:D3:BC:6B:E4:3B:6F:FC:70:6A:18:A1:D9:4F:B0:E9:A0:D8:82:82:8D:A9:12:CD:4F:EA:AD:D7:C4` | Play Console |
| Permission for the Afrikaans confession texts | Not asked yet | — |
| Test phones (one cheap, one recent) | Not chosen | — |
| Release signing key for version tags | Not checked (CI secrets cannot be read from here) | GitHub repo settings, Secrets |

## 8. Where everything lives

| What | Where |
|---|---|
| Code | https://github.com/JannieLombardSA/berea (GPL 3), branch `main` |
| Rules for the code | `docs/STANDARD.md` |
| Phases and decisions | `docs/RELEASE-PLAN.md` |
| What changed per build | `CHANGELOG.md`; the in-app notes in `src/Berea.App/Assets/Notes/notes.json` |
| Catechism source text | `content/heidelberg/heidelberg.json` (pack rebuilt with `dotnet run --project tools/Berea.PackBuilder`) |
| Feedback relay | `relay/berea-relay.gs`; deployed as Apps Script "Berea terugvoer" |
| Linux packaging | `packaging/linux/` |
| Copies for the Claude project | `claude/berea-STATUS.md`, `claude/berea-RELEASE-PLAN.md`, `claude/berea-STANDARD.md` |
