/**
 * Feedback relay for Leadwood and Berea (Google Apps Script web app).
 *
 * Lets people send a problem report or a feature suggestion from either
 * app without a GitHub account. One script and one address serve both:
 * the message says which app sent it, and goes to that app's repository.
 * Leadwood sends no app name, so it keeps working exactly as before. The app posts the text here; this
 * script creates the GitHub issue with the project owner's own key.
 * The key lives only in this script's Script Properties, never in the
 * app, so nobody can copy it out of the public source code.
 *
 * Script Properties (Project Settings -> Script properties):
 *   GITHUB_TOKEN       fine-grained token: the leadwood and berea
 *                      repositories only, permission "Issues: Read and
 *                      write", nothing else
 *   GITHUB_REPO        "JannieLombardSA/leadwood" (Leadwood's issues)
 *   GITHUB_REPO_BEREA  "JannieLombardSA/berea" (Berea's issues)
 *
 * Deploy -> New deployment -> Web app, Execute as: Me,
 * Who has access: Anyone. The app needs the URL ending in /exec.
 *
 * What the app posts (JSON):
 *   { "app": "berea" (Berea only), "kind": "problem" | "suggestion",
 *     "title": "...", "body": "...", "version": "0.3.7" }
 * What it gets back (JSON):
 *   { "ok": true, "url": "<issue address>" } or
 *   { "ok": false, "error": "<reason code>" }
 */

/** Longest title GitHub shows comfortably, in characters. */
var MAX_TITLE = 120;
/** GitHub's limit on an issue's text is 65,536 characters. */
var MAX_BODY = 60000;
/** Most issues accepted per hour, to stop a flood of junk. */
var MAX_PER_HOUR = 30;
/** Each kind of feedback gets GitHub's usual label for it. */
var LABELS = { problem: 'bug', suggestion: 'enhancement' };
/**
 * Version numbers like "0.3.7", or a trial build such as
 * "0.1.0-proef.11".
 */
var VERSION_PATTERN = /^\d+(\.\d+){1,3}(-[a-z]+\.\d+)?$/;

/**
 * The apps this relay serves: which Script property names the app's
 * repository, and the line added under each issue. A message with no
 * app name is Leadwood's.
 */
var APPS = {
  leadwood: { repoProperty: 'GITHUB_REPO',
              footer: 'Sent from Leadwood {v} without a GitHub account.' },
  berea: { repoProperty: 'GITHUB_REPO_BEREA',
           footer: 'Gestuur uit Berea {v}.' }
};

/**
 * Answer a browser visit, so the address can be checked by hand.
 *
 * @return {TextOutput} a short "it works" reply as JSON
 */
function doGet() {
  return reply_({ ok: true, service: 'leadwood-feedback', apps: Object.keys(APPS) });
}

/**
 * Receive one report or suggestion and file it as a GitHub issue.
 *
 * @param {Object} e the request Apps Script hands over; e.postData
 *     holds the JSON the app sent
 * @return {TextOutput} { ok, url } or { ok: false, error }
 */
function doPost(e) {
  var message;
  try {
    message = JSON.parse(e.postData.contents);
  } catch (error) {
    return reply_({ ok: false, error: 'not_json' });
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
    // Logged for the owner (Executions page); the app only learns
    // that it failed, never the details of the key or the API.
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
  if (!message || !APPS.hasOwnProperty(appOf_(message))) {
    return 'app';
  }
  if (!LABELS.hasOwnProperty(message.kind)) {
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
 * The count is kept in the script cache for an hour; the lock stops
 * two messages arriving together from both reading the same count.
 *
 * @return {boolean} true if there was room, false if the limit is hit
 */
function takeHourlySlot_() {
  var lock = LockService.getScriptLock();
  lock.waitLock(10000);
  try {
    var cache = CacheService.getScriptCache();
    var used = Number(cache.get('sent') || 0);
    if (used >= MAX_PER_HOUR) {
      return false;
    }
    // 3,600 seconds: the count starts again an hour after the first.
    cache.put('sent', String(used + 1), 3600);
    return true;
  } finally {
    lock.releaseLock();
  }
}

/**
 * Create the GitHub issue.
 *
 * @param {Object} message the checked message
 * @return {string} the new issue's web address
 */
function createIssue_(message) {
  var settings = PropertiesService.getScriptProperties();
  var app = APPS[appOf_(message)];
  var repo = settings.getProperty(app.repoProperty);
  var footer = '\n\n---\n_' + app.footer.replace('{v}', message.version) + '_\n';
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
    throw new Error('GitHub answered ' + response.getResponseCode() +
        ': ' + response.getContentText());
  }
  return JSON.parse(response.getContentText()).html_url;
}

/**
 * Which app sent a message.
 *
 * @param {Object} message the parsed JSON
 * @return {string} "berea", or "leadwood" when no app is named
 */
function appOf_(message) {
  return String(message.app || 'leadwood');
}

/**
 * Turn an answer into the JSON reply the app reads.
 *
 * @param {Object} answer the answer
 * @return {TextOutput} the reply
 */
function reply_(answer) {
  return ContentService.createTextOutput(JSON.stringify(answer))
      .setMimeType(ContentService.MimeType.JSON);
}
