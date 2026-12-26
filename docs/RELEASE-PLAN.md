# Berea: release plan

**How Berea gets from nothing to a 1.0 that people can rely on, and what
comes after.**

- **Each phase has a goal and exit criteria.** A phase is finished when its
  criteria are met, not when a date passes.
- **The numbers are app versions** (Semantic Versioning, `docs/STANDARD.md`
  section 13).
- **The project plan's "Weergawe 1–4"** map onto them as the table at the end
  shows.

Written 20 Dec 2026.

## Overview

| Phase | Version | Rough size | Who uses it |
|---|---|---|---|
| Technical spike | 0.1 | 2–4 weeks | Jan only |
| Alpha | 0.2–0.5 | 2–4 months | 5–15 testers Jan knows |
| Beta | 0.8–0.9 | 1–2 months | Anyone who downloads the beta |
| Release | 1.0 | | Everyone |
| After 1.0 | 1.1, 1.2, … | Every 1–3 months | Everyone |

**Release small and often:** in alpha and beta, a new build every 4–8 weeks.
A slipped feature waits for the next build. It never holds the current one
back.

## 0.1: Technical spike

**Update, 20 Dec 2026 (evening):** the first APK built on GitHub and installed. Added since: the
*Instellings* screen (language, *Animasies*, updates), Afrikaans whatever the phone's language, and updating
from inside the app through the trial channel (`docs/STANDARD.md`, section 14).

**Status, 20 Dec 2026:** built and tested on Linux. Everything below exists; the
phone tests (points 2, 3 and the measurements) wait for the first APK. 33 tests
pass, the code-style check is clean, and the desktop app builds with no warnings.

**Goal:** prove that Avalonia on Android is good enough for Berea before
anything else is built on it. **This is the go/no-go point for Avalonia.**

Build only what answers that question:

1. **A fresh solution** from the `avalonia.xplat` template, on Avalonia 12.2
   and .NET 10, keeping only the Desktop and Android heads. The starter files
   from this folder go in, and the solution builds with no warnings.
2. **A signed APK** that installs on both test phones (one cheap, one recent).
3. **A paged card feed** with three cards, including **the Luther map card,
   drawn in code** with its route animating.
4. **Search** over the Heidelberg Catechism in a test pack, passing the tests
   for diacritics and ’n.
5. **Animations off** works from the system setting on Android and on KDE.
6. **CI** produces the Android, Linux and Windows builds.

**Measure and write down:** APK size, cold start on each phone, and the
smoothness of swiping and of the map animation.

**Exit criteria (go):**

- swiping and animation feel smooth on the cheap phone
- cold start is under about 3 seconds on the cheap phone
- the APK is a size Jan accepts

**If no-go:** write down exactly what failed and look again at the
alternatives (another framework, or native Android for the phone). The
content packs and `Berea.Core` carry over either way.

## 0.2–0.5: Alpha

**Status, 21 Dec 2026: Alpha 1 (0.2.0) out to the first testers** through the trial channel (APK and Linux
download). In it: the whole Heidelberg Catechism, a feed that keeps going, the Persone gallery with portraits,
search with common questions, light and dark themes, text size, layouts for every width, Report and Suggest
through Berea's own relay (working: testers' reports arrive as issues), in-app updates on Android and Linux.
What is true at any moment is in `docs/STATUS.md`.
Still to come in the alpha: the Belgic and Dort packs (waiting on the permission decision), notes, the library
by author and confession, sources on every Persone fact, the first *Institutes* chapters, the TalkBack
walk-through, the spike measurements, and a single navigation service.


**Goal:** all 1.0 features exist and work, with real texts, in the hands of a
few testers.

- **Content packs:**
  - the format is fixed (schema 1)
  - the builder in `tools/Berea.PackBuilder`
  - signing and checking
  - the Heidelberg, Belgic and Dort packs (test texts are acceptable until
    permission arrives)
- **Library:**
  - works by author and by confession
  - Afrikaans and English side by side, or toggled on a phone
  - bookmarks and notes, kept on the device only
- **Search:** screen and results across all installed packs.
- **Persone gallery:** a grid of portraits and names; each opens a profile
  (who they were, their church and office, their works and the events that
  matter, all sourced, linked to the library and timeline). In 1.0: the
  Reformers and the authors of the three confessions.
- **History:**
  - the first section and the timeline
  - a few South African key years (1652, 1654, 1838) as a first taste of that
    section
- **Feed:**
  - 10–20 cards a day
  - card types: catechism question, quotation, map, timeline, portrait
  - an end card
- **Settings:**
  - theme (light/dark)
  - reading size
  - *Animasies*
  - language of the interface
- **Report and Suggest,** to Berea's own endpoint.
- **Delivery:** to testers by direct APK and a Linux bundle or zip.
- **The first selected *Institutes* chapters** translated and checked
  against Beveridge.

**Exit criteria:**

- every 1.0 feature works on both phones and on Kubuntu
- TalkBack walk-through done, with problems listed
- testers' reports sorted into "before 1.0" and "later"

## Pipeline: the first version after Waterpoort is public on Google Play

Agreed by Jan on 25 December 2026. Built and released only once the app is publicly available on Google Play,
not before.

**Afrikaans and English throughout, kept that way by a test.** The aim is that the app can later be offered
in English as fully as in Afrikaans.

- Every new feed card, day, timeline entry, map card and Persone profile is written in both languages from
  then on.
- The existing feed (28 facts, 37 days, 4 timelines, the map card) and the 11 Persone profiles get their
  English, sourced as the Afrikaans is.
- A test fails the build when:
  - `Strings.resx` and `Strings.en.resx` do not have the same entries
  - any entry in `feed.json` or `persone.json` lacks its English.

**State on 25 December 2026:**

- the two words files match (194 entries each), but nothing checks it
- the texts in the packs, the privacy policy, the Erkennings page and the update notes are already in both
  languages
- the feed and Persone are Afrikaans only.

**Proposed next, waiting for Jan's go:** these would make the app unique in both languages.

1. The original beside the translation: the 1563 German, 1619 Latin and 1523 texts next to the Afrikaans and
   English, a tapped word showing the original word, and a link to a scan of the old print.
2. The South African Reformation story (Weergawe 4) brought forward, told from the sources.
3. **Paul Kruger's *Gedenkschriften* (1902) on the shelf,** in the original Dutch with the printed book's page
   numbers, in a section of its own for sources and histories (with Engelbrecht and Gerdener later), labelled as
   Kruger's own account, dictated to H.C. Bredell and P. Grobler and edited by F. Rompel. Public domain (Kruger
   d. 1904, Rompel d. 1940). The text comes from the scan's OCR, checked page by page against the scans. Only the
   passages the cards use are translated into Afrikaans. The Kruger cards in the feed come first.
4. **Five more Kruger cards for the next release** (approved for the release after 0.4.20), all from the
   *Gedenkschriften* (1902): Christ, not the state, as Head of the Church (1898 swearing-in, bl. 240); the gospel
   of Abel's lamb pointing to Christ in the same speech (bl. 239); the telegram of 20 June 1900, "is it not still the
   same God?" (bl. 266–267); Sunday kept during the civil war of 1861–64 (bl. 55); the State Girls' School opened
   with prayer in 1894 (bl. 136).
5. **A card's source opens the source:** tapping the source line on a card shows the page it comes from (the scan
   or the original text), so a reader can check the card for themselves.

## 0.8–0.9: Beta

**Goal:** nothing new. Finish, polish and check.

- **Feature freeze:** only fixes from here on.
- **All 1.0 texts in final form,** with:
  - **written permission for the Afrikaans confession texts,** or our own
    translation ready in their place
  - every pack's attribution and licence recorded
- **Accessibility and contrast audit;** 200% font size checked.
- **Migration tests** from 0.8 onwards.
- **A public beta** on GitHub Releases and Obtainium.
- **Privacy statement** written (in Afrikaans and English).
- **Packaging:** the Flathub manifest and the Windows installer built.

**Exit criteria:**

- no known bug that can lose a user's notes or bookmarks
- every text cleared for copyright

## 1.0: Release

- **Download page** with:
  - signed APKs (arm64 and universal)
  - `SHA256SUMS`
  - the certificate fingerprint
  - clear install steps
- **Flathub listing** live.
- **Windows:** built on every release from the start, so nothing breaks
  unnoticed, but released publicly only in 1.1 (below).
- **IzzyOnDroid application** submitted.
- **Android keystore and pack key** each backed up twice, offline.
- **Release notes** in Afrikaans.

**1.0 scope.** The project plan's Weergawe 1:

- Heidelberg Catechism, Belgic Confession and Canons of Dort
- selected chapters of Calvin's *Institutes*
- library, search, history and timeline, feed
- the Persone gallery with the first profiles
- Report and Suggest

**Not in 1.0:** sync, usage counts, accounts of any kind, Lottie, and
anything "daily" that keeps score.

## After 1.0

| Version | App features | Content (as packs) |
|---|---|---|
| 1.1 | **Windows public release** (installer, signed with SignPath or Certum, or unsigned with instructions; tested with NVDA). Sync by encrypted file in a chosen folder. Usage counts (opt-in). | Corrections from reports |
| 1.2 | Sync by direct Wi-Fi pairing. Animated maps and timelines throughout the feed. | Project plan Weergawe 2: more Calvin, first Luther works |
| 1.3 | Sync through the Berea server | Weergawe 3: Zwingli and Knox; more primary sources for history |
| 1.4 | "Mall" navigation once there are enough shops | Weergawe 4: **Die Hervorming in Suid-Afrika**, led by the Ds, with its people added to the Persone gallery |
| Later | Afrikaans voice for cards, only if it sounds natural | Sermons and devotions with permission |

Content packs do not wait for app releases: a finished pack can be published
whenever it is ready, as long as the app already understands its schema.

**Order of the sync methods.** The folder method comes first: it is the
simplest and needs no server. The Wi-Fi method needs Android 17's
local-network permission and targetSdk 37. The server comes last, because it
is the only method that needs hosting.

## Decisions made

- **Licence:** the code is open source under the GNU GPL version 3 (decided 20 December 2026). This keeps IzzyOnDroid and SignPath's free signing open to Berea.
- **Description:** Berea is a *Bybelstudiegids* (Bible study guide), not a "study library of the Reformation" (decided 20 December 2026).
- **Feedback endpoint:** Berea's own Google Apps Script relay ("Berea terugvoer"), which files reports as GitHub issues without the user needing an account. Jan accepted Google for this one purpose (21 December 2026); no other user data goes through Google.
- **The feed has no end** (21 December 2026): ten cards were finished too quickly.
- **What is true now** is kept in `docs/STATUS.md`, checked against the sources and updated with every change.

## Decisions Jan needs to make

| Decision | Needed by | Notes |
|---|---|---|
| **Hosting** for later counts and sync | Before 1.1 | The feedback endpoint is decided (above). Packs and `catalogue.json` can live on GitHub Releases. |
| **Google developer verification** | In progress | Account created and paid on 21 Dec 2026; identity and other checks pending in the Play Console. Then Berea's package and key are registered. |
| **Permission** for the Afrikaans confession texts | Beta exit | Ask the Geloofsbond. Prepare our own translation as a fallback. |
| **Windows signing** | 1.0 | SignPath (free, certificate in SignPath's name) or Certum (€49, in Jan's name) or unsigned |
| **Test phones** | Spike | One cheap, one recent |

## Pitfalls to avoid

1. **Losing the Android signing key:** users can never update again.
2. **Upgrading Avalonia or .NET in the middle of a phase.**
3. **Leaving copyright to the end.**
4. **Building sync before there are users.**
5. **A free-scrolling feed on Android** (Avalonia #22749).
6. **Letting the scope grow inside a phase.** New ideas go in the "later"
   list, not into the current build.
7. **Burnout.** Small releases, a clear "later" list, and no deadline that
   isn't real.
