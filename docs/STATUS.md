# Berea: where things stand

**The one page that says what is true now.** Every line was checked against its source on the date given, and the
last column says where to check it again. When something changes, this page changes in the same commit. If this
page and memory disagree, this page wins; if this page and the source disagree, the source wins and this page is
corrected.

Last checked: **26 December 2026 (SAST)**, after CI run 54 (commit `9445716`) had built and published 0.4.22-proef.54.

## 1. The build people have

| What | Now | Checked against |
|---|---|---|
| Version | **0.4.22** (Waterpoort); trial build `0.4.22-proef.54` (versionCode 422054): the Vlugskrif cards printed like 1600s pamphlets (printed border with fleurons, thick and thin rule, imprint-style source); the day's cards dealt in a shuffled order (the Sondag and history day stay the day's); the four main pages built once so the menu switches at once; eight more Kruger cards and five Engelbrecht cards (43 facts); the reader's section commands guard themselves. Before it: `0.4.21-proef.53`: books show one passage per page (scroll within it, arrows turn passages, exact page numbers) and ask on opening whether to continue where the reader stopped; the feed renamed Vlugskrif (Pamphlet); the cards dealt afresh when the app is opened again after its screen was closed (Android kept the app in memory, so the same cards came back); five more Kruger cards. Before it: `0.4.20-proef.52`: nine Weet jy? cards from Kruger's Gedenkschriften (1902) with two new scenes (huisgodsdiens, ballingskap), books that scroll smoothly by hand (page turns by the arrows still whole lines). Open question: Jan saw no "what changed" pop-up after updating to 0.4.19; the tests show it appearing, cause not yet found. Before it: `0.4.19-proef.51`: the feed shuffled each opening without repeats (CardDeck), seasons of the church year in Feed/seasons.json, the Weet jy? cards rewritten in the reading size (16 cards, 8 dropped), smaller round and icon buttons inside full-size touch targets. Before it: `0.4.18-proef.50`: names under the menu and card icons, the open tab marked with a gold bar, darker gold headings in the light theme, the ox-wagon scene corrected, and a page turn always starts on a whole line. Before it: `0.4.17-proef.49`: small moving cartoon scenes on six fact cards (printing press, synod, ox-wagon, ships; a congregation scene is ready but not yet on a card), still under Animasies af, and a guide step about them. Before it: `0.4.16-proef.48`: long press chooses sentences to copy or share with their source, the book menu as a printer's leaf top right, the guide brought up to date with new steps offered after an update. Before it: `0.4.15-proef.47` (ownership and copyright on Erkennings), `0.4.14-proef.46`, `0.4.13-proef.44`, `0.4.12-proef.43`, `0.4.11-proef.42`, `0.4.10-proef.41`, `0.4.9-proef.40`, `0.4.8-proef.39`, `0.4.7-proef.38`, `0.4.6-proef.37`, `0.4.5-proef.36`, `0.4.4-proef.35`, `0.4.3-proef.34`, `0.4.2-proef.32` (the scroll letter, PR #10), `0.4.2-proef.30` | `Directory.Build.props`; trial `version.json` |
| Android | `berea_p<version>_<proef>.apk` `waterpoort_p<version>_<proef>.apk` from proef 36 (e.g. `waterpoort_p0.4.7_38.apk`; `berea_p…` for proef 34–35, `Berea-trial.apk` before), 29.6 MB, on the `trial` pre-release, signed with the trial key. Since 0.4.7 the app asks Android to install the update it downloaded (REQUEST_INSTALL_PACKAGES, GitHub build only). From 0.4.4, Laai af hands the APK to Android's DownloadManager (notification bar; tapping it opens the installer); in 0.4.3 and earlier it opened the browser, whose in-app tab never finished the download, so phones on 0.4.3 or older still need the APK fetched by hand once | GitHub release `trial` |
| Linux | `berea_p<version>_<proef>_linux-x64.tar.gz`, 49.2 MB, installed with `install.sh` into `~/.local/share/Berea`; a newer download's `install.sh` updates it | GitHub release `trial`; `version-linux.json` |
| Windows | Built only on version tags; not released (planned for 1.1) | `.github/workflows/ci.yml` |
| Google Play bundle | `berea_p<version>_<proef>.aab`, built by CI on every push as an artifact only (`-p:BereaStore=Play`); nothing sent to Play | GitHub Actions artifacts |
| Last CI runs | Run 28 (0.4.1) passed; the published Linux build was checked to hold the theses pack, the scroll pictures and both fixes. Run 26 (0.4.0) passed, including the Play bundle and the 16 KB check (98 libraries in the APK, 196 in the bundle, none misaligned). Pushes that change only Markdown, `docs/` or `relay/` no longer build | GitHub Actions |
| Download link for testers | https://github.com/JannieLombardSA/berea/releases/tag/trial | — |

## 2. What works

| Part | State | Checked against |
|---|---|---|
| Updates | **Since 0.4.0 Berea installs nothing itself** (0.4.0 was the last version delivered by the old in-app updater). The GitHub copy checks every time it opens and, when a newer version is out, shows its version and download size with a **Laai af** button that downloads the APK (Android) or archive (Linux) in the browser, or opens the download page if that fails; the person installs it. *0.4.1:* in 0.4.0 that button did nothing on Android (the launcher could not find the phone's view), so testers on proef.26 and proef.27 must get 0.4.1 by hand once. The Google Play copy checks nothing | `SettingsViewModel.cs`, `ShellViewModel.StartAsync`, `UpdateSource.cs`; `Services/MainViewTracker.cs`; tests `NewVersionPopUpLeadsToTheDownloadPageAsync`, `TheDownloadPageOpensWhenTheFileCannotAsync`, `ThePlayCopyDoesNotCheckAsync` |
| Privacy policy | Afrikaans and English, in the app (Instellings, Erkennings) and `PRIVACY.md`; a test keeps the two the same | `Assets/Legal/privacy.json`, `PRIVACY.md`; `PrivacyTests` |
| Report a problem / Suggest | **Working.** Berea's own relay (Google Apps Script "Berea terugvoer"), no GitHub account. Issues #3 and #4 arrived through it on 21 Dec from proef.17 | GitHub issues #3, #4 (footer "sonder ’n GitHub-rekening") |
| Feed | Today's cards, then a "go deeper" card, then it keeps going; every fact, person, timeline and history day shown once before any repeats | `FeedViewModel.cs`; test `FeedKeepsGoingWithoutRepeats` |
| Layout | Follows the window width (600 rail, 840 two panes, 1200 open book and EN/AF side by side, 1600 larger type), phone and desktop alike | `Styles/Berea.axaml`; test `LayoutFollowsTheWindowWidth` |
| Themes | Light (parchment) and dark (leather by candlelight), or follow the device | `Styles/Berea.axaml` |
| Biblioteek | A bookshelf: one book per work (Grok pictures, titles in perspective), bookmarks, Persone and Erkennings on the shelf below; a tapped book opens (lift, cover, title page) into its reader and closes back onto the shelf | `LibraryView.axaml`, `Views/BookOpening.cs`, `Library/CoverGeometry.cs`; tests in `LibraryTests`, `CoverGeometryTests`, screenshots in `ScreenTests` |
| Other screens | Readers for each work, Soek with 11 common questions, Instellings, stap-vir-stap gids (11 steps; after an update "Wys my hoe" offers only the new ones), "what changed" pop-up, chosen sentences (long press, quill underline and pointing hand; Kopieer, Deel teks, Deel kaart) | `Views/`, `Assets/` |
| Start screen (Android) | Ratel Taai Software logo on white | `src/Berea.Android/Resources` |
| Tests | 155 pass (Core 57, App 98); `dotnet format` clean; every project builds without warnings | last local run before the 0.4.22 commit |

## 3. Content in the app

| Content | Amount | Source |
|---|---|---|
| Zwingli, 67 Artikels (1523) | Preface, 67 articles under Zwingli's own headings, closing, pack `zwingli-artikels-1.0.0`; a scroll (*0.4.4*) | Berea's own Afrikaans and English from Schaff's German (1877, with Zwingli's Swiss readings) and the Latin of 1523, checked against Jackson's English (1901); no earlier Afrikaans translation found; **not yet reviewed by an Afrikaans reader** |
| Die Gelofte (1838) | Background, Afrikaans wording, Dutch wording (memorial plaque), pack `gelofte-1.0.1`; a scroll (*0.4.3*) | Wordings from boereafrikana.com and the plaque; English and background are Berea's own; the page does not name the source of the Afrikaans wording |
| Luther, 95 Stellings | Heading and all 95 theses, pack `luther-stellings-1.1.0`; a scroll on the shelf (*0.4.1*), read on the open scroll itself (*0.4.2*, `Views/ScrollReaderView`) | Berea's own Afrikaans from the Latin of the Nuremberg print (1517), checked against the English (1915) and the traditional German; **not yet reviewed by an Afrikaans reader** |
| Canons of Dort | All five heads, 59 articles and 34 rejections, pack `dordt-1.0.0` | Berea's own Afrikaans from the Latin of 1619; English public domain |
| Calvin, *Institusie* | Book 1: Argument and chapters 1–3, pack `calvyn-institusie-1.0.0` | Johann Snyman's Afrikaans (with permission); Beveridge's English (1845) |
| Heidelberg Catechism | **All 129 questions, Sondag 1–52**, pack `heidelberg-1.1.0`; 14 editorial notes | English: public domain (dailycc transcription). Afrikaans: **Berea's own translation**, checked against the German of 1563, **not yet reviewed by an Afrikaans reader** |
| Op hierdie dag | 37 days | Engelbrecht (1953), Preller (1938), De Jongh (1987) and others, with page numbers |
| Facts | 28 | Primary documents and Engelbrecht, with page numbers |
| Timelines | 4: Sleuteljare van die Hervorming; Die Hervorming in Suid-Afrika; Die Hervormde Kerk in Transvaal; Opbou ná 1880 | as above |
| Persone | 11 (Luther, Calvyn, Zwingli, Knox, Ursinus, Olevianus, Frederik III, De Brès, Van Riebeeck, Van der Hoff, Kruger); 10 with period portraits, De Brès keeps his initial | `persone.json`; portrait credits on each profile |
| Map card | Luther on the way to Worms (1521) | `feed.json` |

Books and scrolls (Jan, 22 Dec): long bound works with chapters are books on the shelf; short single documents
(theses, articles, letters, declarations, notes) are scrolls, read on the open scroll. A scroll needs only
`"colour": "scroll"` in `shelf.json`, and `"letter"` with its place and date for the letters shared from it.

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
| #5 | — | Search should go back to the common questions | **Done in 0.4.3** (Terug na die vrae). Still open; can be closed |
| #6 | — | Justified text | **Open** |
| #7 | — | Left- or right-handed layout | **Open** |
| #8 | — | English and Afrikaans heights | **Fixed in 0.3.0** (LanguagesPanel). Still open; can be closed |

Nothing is closed or commented on GitHub without Jan's say-so.

Name (Jan, 23 Dec): the app is **Waterpoort** (from 0.4.5); the publisher is **Rateltaai Software** (as registered
with Google). Checked on Google Play, the App Store and the web; the CIPC trade mark register was not searched (it
needs registration). Internal names (code, app ID, data folders, repository) stay `berea`.

## 5. Not done yet (Alpha, from the release plan)

1. Belgic Confession pack (waiting on decision 2 below); the Conclusion of the Canons of Dort.
2. Personal notes (bookmarks exist, notes do not).
3. Jan's own thank-you on the Erkennings page (`credits.json`, `thanksAf`/`thanksEn`).
4. A source on every Persone fact.
5. The course pack brought up to date for 0.3.0 and 0.4.0 (packs schema 3, the shelf, the update change).
6. The spike measurements (APK size, cold start on a cheap phone, smoothness) written down.
7. TalkBack walk-through.
8. One navigation service (the last gap against the two architecture guides).
9. Smaller Linux download (about 16 MB instead of 47.8 MB is possible; only if Jan asks).

## 6. Not seen with my own eyes

These are built and tested in code, but nobody has yet confirmed them on a real device. Do not report them as
working until someone has.

- The Ratel Taai start screen on a phone.
- The bookshelf and the book opening on a real phone (seen on a real Linux desktop, under a virtual screen, 22 Dec).
- *0.4.1:* the Laai af button on a phone, the grain drawn tile by tile on a phone, and the scroll unrolling.
- *0.4.2:* reading on the open scroll on a phone (scrolling between the rolls, the buttons on the paper).
- Sharing a passage of a scroll as a letter from a phone (WhatsApp and others).
- The 0.4.0 update arriving through the old updater on a phone, and the new-version pop-up after it.
- The two-cards-side-by-side feed on a real tablet.

## 7. Jan's side

| Item | State as last known | How to check |
|---|---|---|
| Relay token (`GITHUB_TOKEN` in Berea terugvoer) | **Done**; reports arrive | Issues #3, #4 |
| Google Play developer account | Created and paid (21 Dec). On 22 Dec the "Create app" form was filled in (Berea, `io.github.jannielombardsa.berea`, Afrikaans, app, free; package name available) but **not submitted**: the declarations are Jan's to accept | Play Console |
| Google Play readiness | The app side is done in 0.4.0 (App Bundle, no self-updating, no install permission in the Play build (the GitHub build has it since 0.4.7 to open the installer), privacy policy, public-issue notice). Still to do in Play Console: privacy policy URL (https://github.com/JannieLombardSA/berea/blob/main/PRIVACY.md), Data safety, content rating, target audience, upload the existing signing key, a closed test with at least 12 testers for 14 days | Play Console |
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

## Burgon, The Revision Revised (1883) (Jan, 23 Dec)

- **On the shelf from 0.4.7**, a green book (pack `burgon-hersiening` 1.0.0, order 3, between Calvin and the 95
  Theses): **part 1** in Waterpoort's own Afrikaans: Scrivener's verdict, the Dedication, the Preface and Article I
  pp. 1-20 (about 15,000 words, 68 passages, footnotes per passage, labels "Bladsy <1883 page>"). Jan asked for about
  15,000 words at a time. **Next part starts at Article I, p. 21** ("But, (we shall perhaps be asked,) has any critical
  Editor..."). Burgon's quotations of Scripture are translated as part of his argument (Jan's decision).
- **English PDF**: `books/burgon-revision-revised-1883.pdf` (461 pages, made with `tools/books/revision-revised/`),
  offered under the title in the reader via `pdf` in `shelf.json` (raw.githubusercontent address).
- **Daily cards**: from 0.4.7 a daily "Uit die Biblioteek" card takes one passage from the works other than the
  Catechism, a work a day in turn. Search covers every pack; three common questions point into Burgon.
- **Updater (GitHub copy)**: from 0.4.7 the app hands the finished APK to Android's PackageInstaller and holds
  REQUEST_INSTALL_PACKAGES; verified in the published APK's manifest. Phones on 0.4.6 or older still update the old
  way once (Files app). Not yet tested on a phone.
