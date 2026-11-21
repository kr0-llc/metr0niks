#!/usr/bin/env node
// Project status data: writes the Project status dashboard's files to .cache/status/.
// Usage: node tools/status/build.mjs [--ref origin/main]
// Reads tools/status/threads.json (a snapshot of the project's threads), the Review Desk
// questions, the decision logs and git (main, the parked branches). See README.md.
import { execFileSync } from 'node:child_process';
import { readFileSync, writeFileSync, mkdirSync } from 'node:fs';
import { join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = join(dirname(fileURLToPath(import.meta.url)), '..', '..');
const ref = process.argv.includes('--ref') ? process.argv[process.argv.indexOf('--ref') + 1] : 'HEAD';
const git = (...a) => { try { return execFileSync('git', ['-C', root, ...a], { encoding: 'utf8', stdio: ['ignore', 'pipe', 'ignore'] }).trim(); } catch { return ''; } };
const show = (path) => git('show', `${ref}:${path}`) || readFileSync(join(root, path), 'utf8');
const out = join(root, '.cache', 'status');
mkdirSync(out, { recursive: true });
const now = new Date().toISOString();
const write = (name, rows, meta) => writeFileSync(join(out, `${name}.json`), JSON.stringify({ rows, meta: [{ label: 'Built', value: now }, ...meta] }, null, 1) + '\n');

const snap = JSON.parse(show('tools/status/threads.json'));
const threadUrl = (id) => `${snap.project}?thread=${id}`;
const stateName = { working: 'Working', needs_you: 'Needs you', review_ready: 'Review ready', done: 'Done' };

// Threads
write('threads', snap.threads.map((t) => ({
  title: t.title, state: stateName[t.state] || t.state, waits_on: t.waits_on, last: t.last, link: threadUrl(t.id),
})), [{ label: 'Thread snapshot taken', value: snap.taken }, { label: 'Snapshot file', value: 'tools/status/threads.json' }]);

// Waiting on kr0: thread asks, desk questions, board items
const questions = JSON.parse(show('review/questions.json')).items.filter((q) => q.status === 'open');
const asks = [
  ...snap.threads.flatMap((t) => (t.asks || []).map((a) => ({ ask: a, kind: 'Thread', where: t.title, since: t.last, link: threadUrl(t.id) }))),
  ...questions.map((q) => ({ ask: q.title, kind: 'Desk question', where: q.id, since: q.added, link: 'https://claude.ai/artifact/6S6MyiRjLNSRHEcPCYNx9i' })),
  ...(snap.extra_asks || []).map((a) => ({ ask: a.ask, kind: 'Board', where: a.where, since: snap.taken.slice(0, 10), link: 'https://github.com/kr0-llc/metr0niks/blob/main/BOARD.md' })),
];
write('asks', asks, [{ label: 'Desk questions', value: 'review/questions.json, status open' }]);

// Parked branches with their distance from main
git('fetch', '-q', 'origin', 'main', ...snap.parked.map((p) => `+refs/heads/${p.branch}:refs/remotes/origin/${p.branch}`));
write('branches', snap.parked.map((p) => {
  const r = `origin/${p.branch}`;
  const ahead = git('rev-list', '--count', `origin/main..${r}`);
  return {
    branch: p.branch, what: p.what, waits_on: p.waits_on,
    ahead: ahead === '' ? null : Number(ahead),
    behind: ahead === '' ? null : Number(git('rev-list', '--count', `${r}..origin/main`)),
    last: git('log', '-1', '--format=%cI', r) || null,
    link: `https://github.com/kr0-llc/metr0niks/tree/${p.branch}`,
  };
}), [{ label: 'Compared with', value: 'origin/main' }]);

// Builds and main
const head = git('log', '-1', '--format=%h%x09%cI%x09%s', 'origin/main').split('\t');
write('builds', [
  { name: 'main', build: head[0] || '', note: (head[2] || '').slice(0, 120), when: head[1] || '', link: head[0] ? `https://github.com/kr0-llc/metr0niks/commit/${head[0]}` : '' },
  ...snap.builds.map((b) => ({ name: b.name, build: b.build, note: b.note, when: '', link: b.path ? `https://github.com/kr0-llc/metr0niks/blob/main/${b.path}` : '' })),
], [{ label: 'main', value: 'git log -1 origin/main' }]);

// Review Desk counts
const proposed = ['gdd', 'tdd', 'lore'].flatMap((k) => show(`decisions/${k}-decisions.md`).split('\n')
  .filter((l) => /^\| (GDD|TDD|LORE)-D\d+/.test(l) && /\|\s*\**Proposed/.test(l))
  .map((l) => l.match(/(GDD|TDD|LORE)-D\d+/)[0]));
write('desk', [{ open_questions: questions.length, proposed_decisions: proposed.length, proposed_ids: proposed.join(', '), link: 'https://claude.ai/artifact/6S6MyiRjLNSRHEcPCYNx9i' }],
  [{ label: 'Open questions', value: 'review/questions.json items with status open' }, { label: 'Proposed decisions', value: 'decision rows whose Status starts with Proposed' }]);

console.log(`status: ${snap.threads.length} threads, ${asks.length} asks, ${snap.parked.length} branches -> .cache/status/`);
