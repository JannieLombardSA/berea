/**
 * Berea se terugvoer-aflos (feedback relay): a Google Apps Script web app
 * that belongs to Berea alone.
 *
 * Berea's "Meld 'n probleem aan" and "Stel iets voor" post their text here;
 * this script files it as an issue on Berea's GitHub repository with
 * Berea's own key. People need no GitHub account and never see another
 * site. The key lives only in this script's settings, never in the app, so
 * it cannot be copied out of Berea's public source code.
 *
 * Script properties (Project Settings -> Script properties):
 *   GITHUB_TOKEN  a fine-grained token that reaches the "berea" repository
 *                 only, with the single permission "Issues: Read and write"
 *   GITHUB_REPO   "JannieLombardSA/berea"
 *
 * Deploy -> New deployment -> Web app, Execute as: Me, Who has access:
 * Anyone. Berea needs the address ending in /exec (in the app's
 * Assets/Feedback/feedback.json, "relayUrl").
 *
 * What Berea posts (JSON):
 *   { "kind": "problem" | "suggestion", "title": "...", "body": "...",
 *     "version": "0.1.0-proef.16" }
 * What this answers (JSON):
 *   { "ok": true, "url": "<issue address>" }
 *   { "ok": false, "error": "<reason code>" }
 * The reason codes Berea knows: "busy" (the hourly limit is reached); any
 * other code is shown to the person as a general failure.
 */

/** The longest title GitHub is given, in characters. */
var MAX_TITLE = 120;

/** The longest text accepted, in characters: far more than a report needs. */
var MAX_BODY = 60000;

/** The most issues filed in one hour, so a flood of junk cannot bury real reports. */
var MAX_PER_HOUR = 30;

/** The GitHub label for each kind of message. */
var LABELS = { problem: 'bug', suggestion: 'enhancement' };

/**
 * Berea's version numbers: "0.1.0" for a release, "0.1.0-proef.16" for a
 * trial build. Anything else did not come from Berea.
 */
var VERSION_PATTERN = /^\d+\.\d+\.\d+(-proef\.\d+)?$/;

/**
 * A plain visit to the address: shows that the relay is running.
 *
 * @return {TextOutput} a short JSON status
 */
function doGet() {
  return reply_({ ok: true, service: 'berea-terugvoer' });
}

/**
 * A message from Berea: check it, count it, and file it as an issue.
 *
 * @param {Object} e the request; e.postData.contents holds Berea's JSON
 * @return {TextOutput} the JSON answer Berea reads
 */
function doPost(e) {
  var message;
  try {
    message = JSON.parse(e.postData.contents);
  } catch (error) {
    return reply_({ ok: false, error: 'json' });
  }

  var problem = checkMessage_(message);
  if (problem) {
    return reply_({ ok: false, error: problem });
  }
  if (!takeHourlySlot_()) {
    return reply_({ ok: false, error: 'busy' });
  }

  try {
    return reply_({ ok: true, url: createIssue_(message) });
  } catch (error) {
    // Logged for the owner (Executions, in the left menu); Berea only
    // learns that it failed, never details of the key or of GitHub.
    console.error(error);
    return reply_({ ok: false, error: 'github' });
  }
}

/**
 * Check a message before anything is sent to GitHub.
 *
 * @param {Object} message the parsed JSON
 * @return {string} a reason code if it is refused, '' if it is fine
 */
function checkMessage_(message) {
  if (!message || !LABELS.hasOwnProperty(message.kind)) {
    return 'kind';
  }
  var title = String(message.title || '').trim();
  var body = String(message.body || '').trim();
  if (!title || title.length > MAX_TITLE) {
    return 'title';
  }
  if (!body || body.length > MAX_BODY) {
    return 'body';
  }
  if (!VERSION_PATTERN.test(String(message.version || ''))) {
    return 'version';
  }
  return '';
}

/**
 * Count this message against the hourly limit.
 *
 * The count is kept in the script cache for an hour; the lock stops two
 * messages that arrive together from both reading the same count.
 *
 * @return {boolean} true if there was room, false if the limit is reached
 */
function takeHourlySlot_() {
  var lock = LockService.getScriptLock();
  lock.waitLock(10000);
  try {
    var cache = CacheService.getScriptCache();
    var used = Number(cache.get('gestuur') || 0);
    if (used >= MAX_PER_HOUR) {
      return false;
    }
    // 3,600 seconds: the count starts again an hour after the first.
    cache.put('gestuur', String(used + 1), 3600);
    return true;
  } finally {
    lock.releaseLock();
  }
}

/**
 * File the issue on Berea's repository.
 *
 * @param {Object} message the checked message
 * @return {string} the new issue's web address
 */
function createIssue_(message) {
  var settings = PropertiesService.getScriptProperties();
  var repo = settings.getProperty('GITHUB_REPO');
  var footer = '\n\n---\n_Gestuur uit Waterpoort ' + message.version +
      ', sonder ’n GitHub-rekening._\n';
  var response = UrlFetchApp.fetch(
      'https://api.github.com/repos/' + repo + '/issues', {
        method: 'post',
        contentType: 'application/json',
        headers: {
          Authorization: 'Bearer ' + settings.getProperty('GITHUB_TOKEN'),
          Accept: 'application/vnd.github+json',
          'X-GitHub-Api-Version': '2022-11-28'
        },
        payload: JSON.stringify({
          title: String(message.title).trim(),
          body: String(message.body).trim() + footer,
          labels: [LABELS[message.kind]]
        }),
        // Read GitHub's refusal ourselves instead of it being thrown.
        muteHttpExceptions: true
      });

  if (response.getResponseCode() !== 201) {
    throw new Error('GitHub ' + response.getResponseCode() + ': ' +
        response.getContentText());
  }
  return JSON.parse(response.getContentText()).html_url;
}

/**
 * Wrap an answer as JSON.
 *
 * @param {Object} answer what to send back
 * @return {TextOutput} the JSON text output
 */
function reply_(answer) {
  return ContentService.createTextOutput(JSON.stringify(answer))
      .setMimeType(ContentService.MimeType.JSON);
}
