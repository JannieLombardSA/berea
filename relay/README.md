# Berea se terugvoer-aflos (feedback relay)

Berea's **Meld 'n probleem aan** and **Stel iets voor** send straight from
the app, with no account and without the person ever seeing another site.
The app posts the text to Berea's own small Google Apps Script web app
(`berea-relay.gs`), which files it as an issue on Berea's GitHub repository
with Berea's own key. The key is kept in the script's settings, never in the
app, so it cannot be copied out of the public source code.

This relay belongs to Berea alone: its own script, its own key, its own
address. It shares nothing with any other project.

## Setting it up (about 10 minutes, once)

1. **Make Berea's key.** GitHub → Settings → Developer settings → Personal
   access tokens → Fine-grained tokens → **Generate new token**.
   - Name: `Berea terugvoer`. Expiry: your choice (a year is sensible; a
     reminder to renew it goes in your calendar).
   - Repository access: *Only select repositories* → `berea` only.
   - Permissions → Repository permissions → **Issues: Read and write**.
     Nothing else.
   - Generate, and copy the token. GitHub shows it only once.
2. **Make the script.** <https://script.google.com> → **New project** →
   name it `Berea terugvoer`. In `Code.gs`, delete everything and paste in
   all of `relay/berea-relay.gs`. Save.
3. **Give it the key and the repository.** Project Settings (gear icon) →
   Script properties → Add script property, twice:
   - `GITHUB_TOKEN` = the token from step 1
   - `GITHUB_REPO` = `JannieLombardSA/berea`
4. **Publish it.** Deploy → New deployment → type **Web app**.
   - Execute as: **Me**. Who has access: **Anyone**.
   - Deploy, allow the permissions Google asks for (it needs to reach
     GitHub and keep a small hourly count).
   - Copy the **Web app URL** (it ends in `/exec`).
5. **Check it.** Open that address in a browser: it should show
   `{"ok":true,"service":"berea-terugvoer"}`.
6. **Give the address to the app.** It goes in
   `src/Berea.App/Assets/Feedback/feedback.json` as `relayUrl`; the next
   build carries it. Until then the app says that feedback cannot be sent
   from that version yet.

Changing the script later: paste the new code, then Deploy → Manage
deployments → edit (pencil) → Version: *New version* → Deploy. The address
stays the same, so the app needs no update.

## Limits and safety

- Text only: the title (up to 120 characters), the text (up to 60,000) and
  the app version, which must look like Berea's (`0.1.0` or
  `0.1.0-proef.16`). Anything else is refused.
- At most 30 issues an hour, so a flood of junk cannot bury real reports;
  after that the app says to try again later.
- Problem reports are labelled `bug`, suggestions `enhancement`, and each
  issue ends with "Gestuur uit Waterpoort" and the version (before 24 December 2026: "Gestuur uit Berea").
- The app says above Stuur that the message is posted on Berea's public
  project page, so people leave out anything private. No name, email or
  device identifier is asked for or sent.
- Executions (left menu in Apps Script) shows each request and any error
  GitHub gave, for checking problems.
