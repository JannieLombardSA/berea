# Feedback relay

Berea's **Meld 'n probleem aan** and **Stel iets voor** send straight from
the app, with no account and without the person ever seeing another site.
The app posts the text to a small Google Apps Script web app, which files
it as an issue on Berea's GitHub repository with the project owner's key.
The key is kept in the script's settings, never in the app, so it can't be
copied out of the public source code.

Berea uses **the same relay as Leadwood**: one script, one address.
`feedback-relay.gs` here is that shared script. Each message says which
app sent it (`"app": "berea"`); Leadwood sends no app name and keeps
working exactly as before.

## Switching the Leadwood relay on for Berea (about 5 minutes, once)

1. **Let the key reach Berea too.** GitHub → Settings → Developer
   settings → Personal access tokens → Fine-grained tokens → the relay's
   token → Edit.
   - Repository access: *Only select repositories* → add `berea` next to
     `leadwood`.
   - Permissions stay as they are: **Issues: Read and write**, nothing else.
   - Save. The key itself does not change, so nothing needs pasting.
2. **Replace the script's code.** <https://script.google.com> → the
   Leadwood feedback relay project → `Code.gs`: delete everything and
   paste in all of `relay/feedback-relay.gs`. Save.
3. **Tell it where Berea's issues go.** Project Settings (gear icon) →
   Script properties → Add script property:
   - `GITHUB_REPO_BEREA` = `JannieLombardSA/berea`
   (`GITHUB_TOKEN` and `GITHUB_REPO` stay as they are.)
4. **Publish the new code at the same address.** Deploy → Manage
   deployments → edit (pencil) → Version: *New version* → Deploy.
   The address does not change, so neither app needs updating.
5. **Check it.** Open the address in a browser: it should show
   `{"ok":true,"service":"leadwood-feedback","apps":["leadwood","berea"]}`.

The address is in `src/Berea.App/Assets/Feedback/feedback.json`
(`relayUrl`).

## Limits and safety

- Text only: the title (up to 120 characters), the text (up to 60,000),
  the app version and the app's name. Anything else is refused.
- At most 30 issues an hour across both apps, so a flood of junk can't
  bury the issue lists; after that the app says to try again later.
- Problem reports are labelled `bug`, suggestions `enhancement`, and each
  Berea issue ends with "Gestuur uit Berea" and the version.
- The app says above Stuur that the message is posted on Berea's public
  project page, so people leave out anything private. No name, email or
  device identifier is asked for or sent.
- Executions (left menu in Apps Script) shows each request and any error
  GitHub gave, for checking problems.
