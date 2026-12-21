# Changelog

All notable changes to the Berea app are recorded here, newest first. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions follow
[Semantic Versioning](https://semver.org/spec/v2.0.0.html). Content packs keep their own change notes.

## [Unreleased]

- Licensed under the GNU GPL version 3.

### Added
- Boekmerk under every question (feed, reader, search) and a Boekmerke page in the Biblioteek. Bookmarks are
  kept on the device only and survive pack updates.
- Teksgrootte in Instellings: Gewoon, Groot or Groter. It works at once and enlarges the pages, text and
  buttons together.
- The menu bar shows icons in the style of a 16th-century woodcut instead of words: a scroll (Stroom), a book
  on a lectern (Biblioteek), a reading glass (Soek) and a key (Instellings). Screen readers still hear each name.
- Report a problem and Suggest something (Instellings → Terugvoer), the same as Leadwood: fill in, check exactly
  what will be sent, then Stuur sends it straight away with no account, closes the form and says thank you. It
  goes through the feedback relay shared with Leadwood.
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

### Changed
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
