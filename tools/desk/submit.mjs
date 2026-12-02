// Submit on the Project Desk: turns a submission (the marks kr0 sent, in the desk's store) into git, on kr0's PC.
//
//   1. reset the desk's own clone to origin/main (it never holds local edits; a pull loop keeps it current)
//   2. transcribe the marks word for word: review/marks.json and feedback/human/<date>-review-desk-marks.md
//      (tools/review/marks-lib.mjs, the same code as `npm run review:apply`)
//   3. write review/submissions/<id>.json: each item with the thread that owns it and what the crew does next
//   4. commit and push to main; a rejected push re-fetches, resets and re-applies (apply is idempotent), up to 5 times
//   5. only then mark the submission `transcribed` in the store (the page shows "saved to the repo, commit abc")
//   6. optionally fire a routine over HTTP (DESK_FIRE_URL and DESK_FIRE_TOKEN in secrets.env). A cloud routine cannot message
//      project threads (verified 2026-12-01): it notifies kr0 and leaves status new. The owner thread or the coordinator
//      routes: `npm run review:list` prints unrouted submissions.
// A Claude thread that has routed a submission sets "status": "received" in review/submissions/<id>.json and pushes;
// the next pull copies that status back to the store (syncSubmissionFiles), so the page shows it.
import fs from 'node:fs';
import path from 'node:path';
import { execFile } from 'node:child_process';
import { applyMarks } from '../review/marks-lib.mjs';
import { collect } from '../review/build.mjs';

const clip = (s, n = 300) => String(s || '').slice(0, n);

export function gitIn(root, env = {}) {
  const base = Object.fromEntries(Object.entries(process.env).filter(([k]) => !['GIT_DIR', 'GIT_WORK_TREE', 'GIT_INDEX_FILE', 'GIT_PREFIX', 'GIT_COMMON_DIR'].includes(k)));   // run from a hook, these would aim at the wrong repo
  const e = { ...base, GIT_TERMINAL_PROMPT: '0', GIT_ASKPASS: 'echo', SSH_ASKPASS: 'echo', GIT_SSH_COMMAND: process.env.GIT_SSH_COMMAND || 'ssh -o BatchMode=yes',
    GIT_AUTHOR_NAME: 'Metr0niks Desk', GIT_AUTHOR_EMAIL: 'desk@kr0-linux', GIT_COMMITTER_NAME: 'Metr0niks Desk', GIT_COMMITTER_EMAIL: 'desk@kr0-linux', ...env };
  return args => new Promise((resolve, reject) => execFile('git', ['-C', root, '-c', 'core.hooksPath=/dev/null', ...args], { timeout: 120e3, env: e, maxBuffer: 8e6 },
    (err, out, errOut) => err ? reject(Object.assign(new Error(clip(String(errOut || err.message).trim().split('\n').slice(-3).join(' | '))), { stderr: String(errOut || '') })) : resolve(String(out || '').trim())));
}

// The optional HTTP fire of a routine (plan section 4). Never retried after a timeout: the fire may have landed.
export function fireFromEnv(env, fetchImpl = globalThis.fetch) {
  if (!env.DESK_FIRE_URL || !env.DESK_FIRE_TOKEN) return null;
  return async ({ text }) => {
    try {
      const r = await fetchImpl(env.DESK_FIRE_URL, { method: 'POST', signal: AbortSignal.timeout(15e3),
        headers: { Authorization: 'Bearer ' + env.DESK_FIRE_TOKEN, 'anthropic-version': '2023-06-01', 'anthropic-beta': env.DESK_FIRE_BETA || 'experimental-cc-routine-2026-04-01', 'Content-Type': 'application/json' },
        body: JSON.stringify({ text }) });
      return r.ok ? 'sent' : 'HTTP ' + r.status;
    } catch (e) { return e?.name === 'TimeoutError' ? 'timed out (it may still have been sent)' : clip(e?.message, 80); }
  };
}

// Copies review/marks.json into the store: new marks are added, and for a mark already there (same text and time) the crew's `done` and
// `done_note` follow the file, so a thread that acts on a mark and records it in git shows on the desk (the store alone never learns it).
export function seedMarks(root, store) {
  const f = path.join(root, 'review/marks.json');
  if (!fs.existsSync(f)) return 0;
  const file = JSON.parse(fs.readFileSync(f, 'utf8')).marks || {};
  let n = store.seed('marks', file);
  const have = store.list('marks').docs;
  for (const [id, m] of Object.entries(file)) {
    const cur = have[id];
    if (cur && cur.at === m.at && cur.mark === m.mark && cur.note === m.note && (!!cur.done !== !!m.done || (cur.done_note || '') !== (m.done_note || ''))) { store.update('marks', id, { done: !!m.done, done_note: m.done_note || '' }); n++; }
  }
  return n;
}

// A routed submission (status received in its file on main) updates the store, so the page shows it.
export function syncSubmissionFiles(root, store) {
  const dir = path.join(root, 'review/submissions');
  if (!fs.existsSync(dir)) return 0;
  let n = 0;
  for (const f of fs.readdirSync(dir).filter(f => f.endsWith('.json'))) {
    let j; try { j = JSON.parse(fs.readFileSync(path.join(dir, f), 'utf8')); } catch (e) { continue; }
    const sid = path.basename(f, '.json'), cur = store.get('submissions', sid);
    if (cur && j.status === 'received' && cur.status !== 'received') { store.update('submissions', sid, { status: 'received', received_at: j.received_at || null, routed: j.routed ?? null }); n++; }
  }
  return n;
}

export function createSubmitter({ root, store, git = gitIn(root), fire = null, collectItems = () => new Map(collect().map(i => [i.id, i])), log = () => {}, onDone = () => {}, now = () => new Date() }) {
  let tail = Promise.resolve(), busy = 0;
  const run = fn => { const p = tail.then(fn, fn); tail = p.catch(() => {}); return p; };
  async function transcribe(sid, sub, marks) {
    for (let attempt = 1; ; attempt++) {
      const branch = await git(['rev-parse', '--abbrev-ref', 'HEAD']);
      if (branch !== 'main') throw new Error(`the desk clone is on ${branch}, not main`);
      await git(['fetch', '-q', 'origin', 'main']);
      await git(['reset', '-q', '--hard', 'origin/main']);
      const day = now().toISOString().slice(0, 10);
      const r = applyMarks({ root, incoming: marks, items: collectItems(), day });
      const rel = `review/submissions/${sid}.json`;
      fs.mkdirSync(path.join(root, 'review/submissions'), { recursive: true });
      fs.writeFileSync(path.join(root, rel), JSON.stringify({
        id: sid, at: sub.at, status: 'new', via: 'desk', count: (sub.ids || Object.keys(marks)).length,
        note: 'Written by the Project Desk. A thread that has passed each item to its owner thread sets "status": "received" (and received_at, routed) here and pushes.',
        items: (sub.items || []).map(x => ({ id: x.id, title: x.title, mark: x.mark, note: x.note, tags: x.tags, thread: x.thread, owner: x.owner, next: r.next[x.id] || null })),
      }, null, 2) + '\n');
      await git(['add', '--', ...r.files, rel]);
      await git(['commit', '-q', '-m', `Review Desk: transcribe submission ${sid}`]);
      try { await git(['push', '-q', 'origin', 'HEAD:main']); return { commit: await git(['rev-parse', '--short', 'HEAD']), lines: r.lines, next: r.next }; }
      catch (e) { log(`desk: push of ${sid} failed (try ${attempt}): ${e.message}`); if (attempt >= 5) throw e; }
    }
  }
  // fireOnly: re-ping Claude for a submission that is already in git.
  async function process(sid, { fireOnly = false } = {}) {
    const sub = store.get('submissions', sid);
    if (!sub) throw Object.assign(new Error('unknown submission'), { status: 404 });
    let commit = sub.commit || null;
    if (sub.status !== 'transcribed' && sub.status !== 'received') {
      const marks = Object.fromEntries(Object.entries(store.list('marks').docs).filter(([, m]) => m && m.submission === sid));
      if (!Object.keys(marks).length) throw Object.assign(new Error('this submission has no marks yet; try again in a moment'), { status: 409 });
      busy++;
      try {
        const r = await transcribe(sid, sub, marks);
        commit = r.commit;
        store.update('submissions', sid, { status: 'transcribed', transcribed_at: now().toISOString(), commit, via: 'desk', error: null, next: Object.entries(r.next).map(([id, next]) => ({ id, next })) });
        log(`desk: submission ${sid} transcribed, commit ${commit}`);
      } catch (e) {
        store.update('submissions', sid, { error: clip(e.message) });
        log(`desk: submission ${sid} failed: ${e.message}`);
        throw Object.assign(new Error('could not save to the repo: ' + clip(e.message, 160)), { status: 502 });
      } finally { busy--; onDone(); }
    }
    let notified = store.get('submissions', sid)?.notified || 'off';
    if (fire && notified !== 'sent') {
      const cur = store.get('submissions', sid);
      notified = await fire({ text: `Review Desk submission ${sid}, commit ${commit}, ${cur.count || (cur.ids || []).length} marks. Read review/submissions/${sid}.json on main.` });
      store.update('submissions', sid, { notified });
    } else if (!fire && !store.get('submissions', sid)?.notified) store.update('submissions', sid, { notified: 'off' });
    return { ok: true, status: store.get('submissions', sid).status, commit, notified };
  }
  return { submit: (sid, o) => run(() => process(sid, o)), busy: () => busy > 0 };
}
