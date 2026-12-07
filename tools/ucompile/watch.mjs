#!/usr/bin/env node
// Compile checks for threads that have no Unity (cloud threads): every few minutes (systemd timer, tools/ucompile/systemd) this
// looks at the tips of origin's claude/* branches, runs ucompile --ref on each tip it has not checked, and with --publish writes the
// result to the branch ci/ucompile as <sha>.txt (and latest/<branch>.txt). A cloud thread pushes its branch, waits a few minutes
// and reads `git fetch origin ci/ucompile && git show FETCH_HEAD:<sha>.txt`. Without --publish it only logs. tools/ucompile/README.md.
import { fileURLToPath } from 'node:url';
import { dirname, join, resolve } from 'node:path';
import { readFileSync, writeFileSync, mkdirSync, existsSync, rmSync, openSync, closeSync, unlinkSync, statSync } from 'node:fs';
import { spawnSync } from 'node:child_process';
import { homedir, tmpdir } from 'node:os';

const ROOT = resolve(dirname(fileURLToPath(import.meta.url)), '../..');
const DATA = process.env.UCOMPILE_DATA || join(homedir(), '.local/share/metr0niks-ucompile');
const RESULTS = 'ci/ucompile';
const PATTERN = process.env.UCOMPILE_BRANCHES || 'refs/heads/claude/*';
const MAX_AGE_H = 48; // only tips committed in the last two days

const git = (args, opts = {}) => { const r = spawnSync('git', args, { cwd: ROOT, encoding: 'utf8', maxBuffer: 1 << 28, ...opts }); if (r.status !== 0) throw new Error(`git ${args.join(' ')}: ${r.stderr}`); return r.stdout.trim(); };
const log = (m) => console.log(`${new Date().toISOString().slice(0, 19)} ${m}`);
// Pure: a branch name as a file name.
export const slug = (b) => b.replace(/^refs\/heads\//, '').replace(/[^A-Za-z0-9._-]+/g, '_');
// Pure: which (branch, sha) pairs still need a check.
export function todo(heads, done) { return heads.filter((h) => !done[h.sha]); }

function publish(files, msg) {
  const idx = join(tmpdir(), `ucompile-index-${process.pid}`);
  const env = { ...process.env, GIT_INDEX_FILE: idx };
  try {
    let parent = null;
    try { git(['fetch', '-q', 'origin', RESULTS]); parent = git(['rev-parse', 'FETCH_HEAD']); } catch {}
    if (parent) git(['read-tree', parent], { env }); else git(['read-tree', '--empty'], { env });
    for (const [path, text] of Object.entries(files)) {
      const oid = spawnSync('git', ['hash-object', '-w', '--stdin'], { cwd: ROOT, input: text, encoding: 'utf8' }).stdout.trim();
      git(['update-index', '--add', '--cacheinfo', `100644,${oid},${path}`], { env });
    }
    const tree = git(['write-tree'], { env });
    const commit = git(['commit-tree', tree, ...(parent ? ['-p', parent] : []), '-m', msg]);
    git(['push', '-q', 'origin', `${commit}:refs/heads/${RESULTS}`]);
    return true;
  } catch (e) { log('publish failed: ' + e.message.split('\n')[0]); return false; } finally { rmSync(idx, { force: true }); }
}

export function main(argv) {
  const pub = argv.includes('--publish'), dry = argv.includes('--dry');
  mkdirSync(DATA, { recursive: true });
  const lockP = join(DATA, 'lock'); let fd;
  try { if (Date.now() - statSync(lockP).mtimeMs > 3600e3) unlinkSync(lockP); } catch {}
  try { fd = openSync(lockP, 'wx'); closeSync(fd); } catch { log('another watch run is going'); return 0; }
  git(['fetch', '-q', 'origin', 'main']);
  try {
    const st = existsSync(join(DATA, 'state.json')) ? JSON.parse(readFileSync(join(DATA, 'state.json'), 'utf8')) : { done: {} };
    const heads = git(['ls-remote', 'origin', PATTERN]).split('\n').filter(Boolean).map((l) => { const [sha, ref] = l.split('\t'); return { sha, ref }; });
    const fresh = [];
    for (const h of todo(heads, st.done)) {
      try { git(['fetch', '-q', 'origin', h.ref]); } catch { continue; }
      const age = (Date.now() / 1000 - +git(['log', '-1', '--format=%ct', h.sha])) / 3600;
      if (age > MAX_AGE_H) { st.done[h.sha] = { skipped: 'old' }; continue; }
      const base = git(['merge-base', 'origin/main', h.sha]);
      if (git(['diff', '--name-only', base, h.sha, '--', 'unity']).length === 0) { st.done[h.sha] = { skipped: 'no unity change' }; continue; }
      fresh.push(h);
    }
    log(`${heads.length} branch tips, ${fresh.length} to check`);
    const files = {};
    for (const h of fresh) {
      if (dry) { log(`would check ${slug(h.ref)} ${h.sha.slice(0, 9)}`); continue; }
      const r = spawnSync('node', [join(ROOT, 'tools/ucompile/ucompile.mjs'), '--ref', h.sha], { cwd: ROOT, encoding: 'utf8', maxBuffer: 1 << 26 });
      const out = `${slug(h.ref)} ${h.sha}\n${r.stdout}${r.stderr}`;
      const verdict = (r.stdout.match(/^ucompile (PASS|FAIL)/m) || [])[1] || `ERROR ${r.status}`;
      log(`${slug(h.ref)} ${h.sha.slice(0, 9)}: ${verdict}`);
      st.done[h.sha] = { branch: slug(h.ref), verdict, at: new Date().toISOString() };
      files[`${h.sha}.txt`] = out; files[`latest/${slug(h.ref)}.txt`] = out;
    }
    if (pub && Object.keys(files).length) publish(files, `ucompile: ${fresh.length} tip(s)`);
    // Keep the state small: the newest 500 shas.
    st.done = Object.fromEntries(Object.entries(st.done).slice(-500));
    if (!dry) writeFileSync(join(DATA, 'state.json'), JSON.stringify(st, null, 1));
    return 0;
  } finally { try { unlinkSync(lockP); } catch {} }
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  try { process.exit(main(process.argv.slice(2))); } catch (e) { console.error(e.message); process.exit(1); }
}
