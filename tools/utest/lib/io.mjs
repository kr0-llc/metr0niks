// Disk, git and process side of utest. Everything here touches the machine; core.mjs does not.
import { ENTRIES as PACK_ENTRIES } from '../../packs/lib.mjs';
import { execFileSync, spawn } from 'node:child_process';
import { readFileSync, writeFileSync, mkdirSync, existsSync, readdirSync, statSync, openSync, closeSync, unlinkSync, readlinkSync, appendFileSync, realpathSync, rmSync, renameSync, lstatSync } from 'node:fs';
import { join, resolve, dirname } from 'node:path';
import { homedir, hostname, tmpdir } from 'node:os';
import { sha, median, cacheKey, parseResults, discover } from './core.mjs';

export const HOME = homedir();
export const cacheRoot = () => process.env.UTEST_CACHE || join(HOME, '.cache', 'metr0niks-utest');
export const poolPattern = () => process.env.UTEST_POOL || join(HOME, 'Developer', 'Metr0niks-run-<n>');
const git = (root, args, opts = {}) => execFileSync('git', args, { cwd: root, encoding: 'utf8', maxBuffer: 1 << 28, ...opts });

// The Unity CLI (`unity test`) picks the Editor from the project's ProjectVersion.txt; UNITY_CLI overrides the command.
export function unityBin() { return process.env.UNITY_CLI || 'unity'; }

function walk(dir, out) {
  for (const e of readdirSync(dir, { withFileTypes: true })) {
    const p = join(dir, e.name);
    if (e.isDirectory()) { if (e.name !== 'Legacy' || !dir.endsWith('Assets')) walk(p, out); } else if (e.name.endsWith('.cs')) out.push(p);
  }
}

export function discoverAll(root) {
  const abs = []; walk(join(root, 'unity/Assets'), abs);
  const files = abs.map((p) => ({ path: p.slice(root.length + 1), text: readFileSync(p, 'utf8') }));
  const cache = new Map();
  const asmdefAt = (dir) => {
    if (cache.has(dir)) return cache.get(dir);
    let r = null;
    try { const f = readdirSync(join(root, dir)).find((n) => n.endsWith('.asmdef')); if (f) r = JSON.parse(readFileSync(join(root, dir, f), 'utf8')); } catch { /* none */ }
    cache.set(dir, r); return r;
  };
  return discover(files, asmdefAt);
}

export function changedFiles(root, since) {
  let base = since;
  if (!base) { try { base = git(root, ['merge-base', 'HEAD', 'origin/main']).trim(); } catch { base = 'HEAD'; } }
  const names = new Set(git(root, ['diff', '--name-only', base, '--', 'unity']).split('\n').filter(Boolean));
  for (const n of git(root, ['ls-files', '-o', '--exclude-standard', '--', 'unity']).split('\n').filter(Boolean)) names.add(n);
  const cs = []; const other = [];
  for (const n of names) {
    if (n.endsWith('.meta')) continue;
    if (n.endsWith('.cs') && n.startsWith('unity/Assets/') && !n.startsWith('unity/Assets/Legacy/')) {
      const p = join(root, n);
      let diff = null;   // -U0 hunks against base; null for an untracked file (every line is new)
      try { diff = git(root, ['diff', '-U0', base, '--', n]); } catch {}
      cs.push({ path: n, text: existsSync(p) ? readFileSync(p, 'utf8') : null, diff });
    } else if (!n.startsWith('unity/Assets/Legacy/')) other.push(n);
  }
  return { base, cs, other };
}

export function liveCacheKey(root) {
  // The key is the content of unity/{Assets,Packages,ProjectSettings} as git would commit it right now: a temporary index
  // (HEAD plus every tracked change and untracked, not ignored, file there) written as a tree. So an uncommitted run and the
  // same change committed later share a key, and a docs-only commit keeps it.
  const dirs = ['unity/Assets', 'unity/Packages', 'unity/ProjectSettings'];
  const idx = join(tmpdir(), `utest-index-${process.pid}-${Date.now()}`);
  const env = { ...process.env, GIT_INDEX_FILE: idx };
  try {
    execFileSync('git', ['-C', root, 'read-tree', 'HEAD'], { env, stdio: 'pipe' });
    execFileSync('git', ['-C', root, 'add', '-A', '--', ...dirs], { env, stdio: 'pipe' });
    const tree = execFileSync('git', ['-C', root, 'write-tree'], { env, encoding: 'utf8' }).trim();
    const trees = dirs.map((d) => { try { return git(root, ['rev-parse', `${tree}:${d}`]).trim(); } catch { return 'none'; } });
    return cacheKey({ trees, diffSha: '', untracked: [] });
  } finally { try { rmSync(idx, { force: true }); } catch {} }
}

// ---- durations
const readJson = (p, d) => { try { return JSON.parse(readFileSync(p, 'utf8')); } catch { return d; } };
export function loadDurations(toolDir) {
  const base = readJson(join(toolDir, 'durations.json'), {});
  const overlay = readJson(join(cacheRoot(), 'durations-overlay.json'), {});
  const out = { ...base };
  for (const [k, v] of Object.entries(overlay)) { const m = median(v); if (m != null) out[k] = m; }
  return out;
}
export function updateOverlay(classes) {
  mkdirSync(cacheRoot(), { recursive: true });
  const p = join(cacheRoot(), 'durations-overlay.json');
  const o = readJson(p, {});
  for (const [k, c] of Object.entries(classes)) if (c.total > 0 && c.duration > 0) o[k] = [...(o[k] || []), +c.duration.toFixed(2)].slice(-7);
  writeFileSync(p, JSON.stringify(o));
}

export function importDurations(dirs, toolDir) {
  const samples = {}; let files = 0;
  const go = (d, depth) => {
    if (depth > 7) return;
    let es; try { es = readdirSync(d, { withFileTypes: true }); } catch { return; }
    for (const e of es) {
      if (e.isSymbolicLink()) continue;
      const p = join(d, e.name);
      if (e.isDirectory()) { if (!['Library', 'node_modules', 'ProjectSettings', 'Packages', '.git'].includes(e.name)) go(p, depth + 1); }
      else if (e.name.endsWith('.xml')) {
        try {
          if (statSync(p).size > 64e6) continue;
          const t = readFileSync(p, 'utf8'); if (!t.includes('<test-run')) continue;
          files++;
          for (const [k, c] of Object.entries(parseResults(t).classes)) if (c.total > 0 && c.duration > 0) (samples[k] ||= []).push(c.duration);
        } catch { /* skip */ }
      }
    }
  };
  for (const d of dirs) go(resolve(d), 0);
  const out = {};
  for (const k of Object.keys(samples).sort()) out[k] = +median(samples[k]).toFixed(1);
  writeFileSync(join(toolDir, 'durations.json'), JSON.stringify(out, null, 1) + '\n');
  return { files, classes: Object.keys(out).length };
}

// ---- pass cache
const passPath = (key, full) => join(cacheRoot(), 'pass', key, `${full}.json`);
export const cachedPass = (key, full) => readJson(passPath(key, full), null);
export function storePass(key, full, c, root) {
  mkdirSync(join(cacheRoot(), 'pass', key), { recursive: true });
  writeFileSync(passPath(key, full), JSON.stringify({ time: new Date().toISOString(), total: c.total, passed: c.passed, failed: 0, duration: c.duration, host: root }));
}

// ---- runner folders
export function busyProjects() {
  const busy = new Set();
  for (const pid of readdirSync('/proc').filter((n) => /^\d+$/.test(n))) {
    let args; try { args = readFileSync(`/proc/${pid}/cmdline`, 'utf8').split('\0'); } catch { continue; }
    const i = args.findIndex((a) => a.toLowerCase() === '-projectpath');
    if (i < 0 || !args[i + 1]) continue;
    let p = args[i + 1];
    if (!p.startsWith('/')) { try { p = resolve(readlinkSync(`/proc/${pid}/cwd`), p); } catch { continue; } }
    try { p = realpathSync(p); } catch { p = resolve(p); }
    busy.add(p);
  }
  return busy;
}
const pidAlive = (pid) => { try { process.kill(pid, 0); return true; } catch (e) { return e.code === 'EPERM'; } };
// The folder lock is `<pool>/.utest.lock` holding the run's pid (same format as older utest copies, so old and new runs respect each other).
// 2026-12-01 fix: a lock file is created empty and then gets its pid, and a reader in between saw pid 0, called it stale and unlinked a
// live lock, so two runs synced into one folder (a FeedbackModal without FeedbackLogs compile failure in run-4). Now an empty or
// unreadable lock younger than LOCK_GRACE_MS counts as held, and a stale lock is taken by rename, which only one taker can win.
const LOCK_GRACE_MS = 15000;
const lockPid = (lock) => { try { return +readFileSync(lock, 'utf8') || 0; } catch { return -1; } };
const young = (lock) => { try { return Date.now() - statSync(lock).mtimeMs < LOCK_GRACE_MS; } catch { return false; } };
export function lockHeld(lock) {
  if (!existsSync(lock)) return false;
  const pid = lockPid(lock);
  if (pid > 0) return pidAlive(pid);
  return young(lock);   // empty (being written) or unreadable: held while young
}
export function tryLock(unityDir) {
  const lock = join(dirname(unityDir), '.utest.lock');
  for (let i = 0; i < 2; i++) {
    try { const fd = openSync(lock, 'wx'); writeFileSync(fd, String(process.pid)); closeSync(fd); return lock; }
    catch (e) {
      if (e.code !== 'EEXIST') return null;
      if (lockHeld(lock)) return null;
      const tomb = `${lock}.stale-${process.pid}-${Date.now()}`;
      try { renameSync(lock, tomb); } catch { return null; }      // another taker won the rename
      // What we moved must still be the stale lock; if a live run re-created it in between, put it back and back off.
      const moved = lockPid(tomb);
      if (moved > 0 && pidAlive(moved)) { try { if (!existsSync(lock)) renameSync(tomb, lock); else unlinkSync(tomb); } catch {} return null; }
      try { unlinkSync(tomb); } catch { /* gone */ }
    }
  }
  return null;
}
// Unlock only our own lock: a lock another run took over after ours went stale is theirs.
export const unlock = (lock) => { try { if (lockPid(lock) === process.pid) unlinkSync(lock); } catch { /* gone */ } };
export const isLocked = (unityDir) => lockHeld(join(dirname(unityDir), '.utest.lock'));

// Folder affinity (2026-12-01): a pool folder remembers the checkout that last ran in it (`.utest.owner`). A run prefers its own
// folders, then folders nobody owns or whose owner checkout is gone, then the rest, so a thread keeps one warm folder that already
// holds its tree (little to sync, little to recompile) instead of swapping trees with other threads shard by shard.
const ownerFile = (unityDir) => join(dirname(unityDir), '.utest.owner');
export const folderOwner = (unityDir) => { try { return readFileSync(ownerFile(unityDir), 'utf8').trim(); } catch { return ''; } };
export const setOwner = (unityDir, root) => { try { writeFileSync(ownerFile(unityDir), resolve(root) + '\n'); } catch { /* best effort */ } };
export function byAffinity(folders, root, owner = folderOwner, exists = existsSync) {
  const me = resolve(root);
  const rank = (p) => { const o = owner(p); return o === me ? 0 : (!o || !exists(o)) ? 1 : 2; };
  return [...folders].map((p, i) => ({ p, i, r: rank(p) })).sort((a, b) => a.r - b.r || a.i - b.i).map((x) => x.p);
}

// Source drift: after a shard, a dry-run rsync from the checkout to the runner folder lists any .cs/.asmdef/.asmref the folder no
// longer matches (changed or missing there). Non-empty means something rewrote the folder during the run, so its results are void.
// Files only the runner has (Unity's own outputs) do not count.
export function sourceDrift(from, to) {
  const out = [];
  for (const d of ['Assets', 'Packages']) {
    let txt = '';
    try { txt = execFileSync('rsync', ['-a', '-n', '-i', '--checksum', '--include=*/', '--include=*.cs', '--include=*.asmdef', '--include=*.asmref', '--exclude=*', `${join(from, d)}/`, `${join(to, d)}/`], { encoding: 'utf8', maxBuffer: 1 << 26 }); }
    catch (e) { out.push(`${d}: rsync failed (${e.message.split('\n')[0]})`); continue; }
    for (const l of txt.split('\n')) if (/^[<>c]f/.test(l) && /\.(cs|asmdef|asmref)$/.test(l)) out.push(`${d}/${l.slice(12)}`);
  }
  return out;
}

export function poolFolders() {
  const pat = poolPattern(); const i = pat.indexOf('<n>');
  const dir = dirname(pat); const prefix = pat.slice(dirname(pat).length + 1, pat.indexOf('<n>'));
  const suffix = pat.slice(i + 3);
  let es = []; try { es = readdirSync(dir); } catch { /* none */ }
  return es.map((n) => ({ n, m: n.startsWith(prefix) && n.endsWith(suffix) ? n.slice(prefix.length, n.length - suffix.length) : null }))
    .filter((x) => x.m && /^\d+$/.test(x.m)).sort((a, b) => a.m - b.m)
    .map((x) => join(dir, x.n, 'unity')).filter((u) => existsSync(u));
}

export function rsyncSources(from, to) {
  if (resolve(dirname(to)) === resolve(dirname(from))) throw new Error(`refusing to sync a checkout onto itself: ${to}`);
  const t0 = Date.now();
  // The shared pack folders (tools/packs) stay out: the tests need no pack art, and every runner folder would import gigabytes of it.
  const packs = d => d === 'Assets' ? PACK_ENTRIES.flatMap(e => [`--exclude=/${e}`, `--exclude=/${e}.meta`]) : [];
  for (const d of ['Assets', 'Packages', 'ProjectSettings']) {
    mkdirSync(join(to, d), { recursive: true });
    execFileSync('rsync', ['-a', '--delete', ...packs(d), `${join(from, d)}/`, `${join(to, d)}/`], { stdio: 'pipe' });
  }
  // rsync never deletes excluded names, so a pack link someone made in a runner (packs:link --project) stayed and that runner imported the
  // packs on every run (2026-12-07 audit: runs 1, 5, 6 at 16-17 GB Library and 120-195 imports a run vs 5 GB and 3-5). Links only, never a
  // real copy; UTEST_KEEP_PACKS=1 keeps them for a run that wants pack art.
  if (process.env.UTEST_KEEP_PACKS !== '1') for (const e of PACK_ENTRIES) for (const rel of [e, `${e}.meta`]) {
    const p = join(to, 'Assets', rel);
    try { if (lstatSync(p).isSymbolicLink()) unlinkSync(p); } catch { /* absent */ }
  }
  // The repo around unity/ too (art/, tools/, tuning-runs/, feedback/...): some tests read ../../<repo path> from Application.dataPath.
  // Git-ignored files, .git, node_modules and our lock stay out; incremental after the first copy (about 490 MB).
  execFileSync('rsync', ['-a', '--delete', '--exclude=/unity/', '--exclude=/.git', '--exclude=/.utest.lock*', '--exclude=/.utest.owner', '--exclude=node_modules/',
    '--filter=:- .gitignore', `${dirname(from)}/`, `${dirname(to)}/`], { stdio: 'pipe' });
  return (Date.now() - t0) / 1000;
}

export function runShard({ bin, project, platform, filter, xml, log }) {
  mkdirSync(dirname(xml), { recursive: true });
  const env = { ...process.env }; delete env.METR0NIKS_AUDIO;
  // `unity test` runs the batch Editor and writes the NUnit XML; the log goes to --log via the Editor's own -logFile.
  const args = ['test', project, '--mode', platform, '--filter', filter, '--output', xml, '--non-interactive', '--no-banner', '--quiet', '--', '-logFile', log];
  const t0 = Date.now();
  return new Promise((res) => {
    const p = spawn(bin, args, { env, stdio: 'ignore' });
    p.on('error', (e) => res({ code: -1, wall: 0, error: String(e) }));
    p.on('exit', (code) => res({ code, wall: (Date.now() - t0) / 1000 }));
  });
}

export const readResults = (xml) => existsSync(xml) ? parseResults(readFileSync(xml, 'utf8')) : null;
export function tailLog(log, n = 30) { try { return readFileSync(log, 'utf8').split('\n').slice(-n).join('\n'); } catch { return '(no log)'; } }
export function appendRun(rec) { mkdirSync(cacheRoot(), { recursive: true }); appendFileSync(join(cacheRoot(), 'runs.jsonl'), JSON.stringify(rec) + '\n'); }
export const readRuns = () => { try { return readFileSync(join(cacheRoot(), 'runs.jsonl'), 'utf8').split('\n').filter(Boolean).map((l) => JSON.parse(l)); } catch { return []; } };
export { hostname };
