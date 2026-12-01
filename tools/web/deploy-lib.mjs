// Pure parts of the web auto deploy (tools/web/autodeploy.sh, see tools/web/README.md "Auto deploy"): what to do about a commit,
// who counts as an open Unity Editor, which releases to keep, how the `current` link moves. No git, no Unity in here: testable.
import fs from 'node:fs'; import path from 'node:path';
// Same number as CAP in tools/editors/cap-lib.mjs (tests/web/deploy-check.mjs checks it). Not imported: autodeploy runs a copy of this
// file from deploy/bin, where ../editors does not exist.
export const EDITOR_CAP = 6;

export const WATCHED = ['unity/Assets', 'unity/Packages', 'unity/ProjectSettings'];  // a push that touches none of these never rebuilds
// The build is one more Unity Editor, so it waits while the machine-wide Editor cap is full (tools/editors/README.md, 2026-11-23:
// 6 Editors, HL_EDITOR_CAP) and on free memory: a WebGL build tree peaks near 8 GB (measured 2026-11-22, Unity + il2cpp + wasm-opt) and swap on kr0-linux is small, so it starts
// only with 16 GB available (MemAvailable). Override with HL_DEPLOY_MIN_FREE_GB.
export const MIN_FREE_GB = 16;
export const MAX_ATTEMPTS = 3;     // one commit is tried 3 times, then left alone until a newer commit arrives
export const KEEP = 3;             // releases kept on disk
// Cooldown (2026-11-23, Unity speed thread): a WebGL build costs 22 to 33 CPU-minutes over about 13 minutes, and busy evenings pushed
// one every 10 to 20 minutes, so the deploy held about 2 of the 16 cores away from agents' Unity tests all day. A new build now
// starts only once COOLDOWN_MIN minutes have passed since the last finished one (HL_DEPLOY_COOLDOWN_MIN; 0 turns it off).
export const COOLDOWN_MIN = 45;

// state: the parsed state.json (or {}). changed: did WATCHED change between state.commit and head. editors: open Editors now (NaN: unknown).
// editorCap: skip while editors >= editorCap (the build would be one over).
// freeGB: MemAvailable in GB (undefined or NaN: unknown, do not block). minFree: the floor. Returns { action: 'build' | 'skip', reason }.
// now (ms) and cooldownMin: a build is held while the last finished one (state.finishedAt) is younger than cooldownMin minutes.
export function decide(state, head, changed, editors, freeGB, minFree = MIN_FREE_GB, now = Date.now(), cooldownMin = COOLDOWN_MIN, editorCap = EDITOR_CAP) {
  state = state || {};
  if (state.failed && state.failed.commit === head && state.failed.attempts >= MAX_ATTEMPTS)
    return { action: 'skip', reason: `commit ${head.slice(0, 8)} failed ${state.failed.attempts} times; waiting for a newer commit` };
  if (state.commit === head && state.buildId) return { action: 'skip', reason: 'up to date' };
  if (state.commit && !changed) return { action: 'skip', reason: `no change under ${WATCHED.join(' ')} since ${state.commit.slice(0, 8)}`, advance: true };
  const since = state.finishedAt ? (now - Date.parse(state.finishedAt)) / 60000 : Infinity;
  if (cooldownMin > 0 && state.buildId && since < cooldownMin)
    return { action: 'skip', reason: `cooldown: last build finished ${Math.floor(since)} min ago (waits ${cooldownMin}); will retry` };
  if (Number.isFinite(editors) && editors >= editorCap)
    return { action: 'skip', reason: `${editors} Unity Editors open (cap ${editorCap}); will retry` };
  if (Number.isFinite(freeGB) && freeGB < minFree)
    return { action: 'skip', reason: `${freeGB.toFixed(1)} GB free (needs ${minFree}) with ${editors} Unity Editors open; will retry` };
  return { action: 'build', reason: state.commit ? 'Unity inputs changed' : 'first build' };
}

// What itch already has (kr0 2026-12-01: "it shouldn't deploy the same thing twice"). statusText is `butler status USER/GAME` output;
// each channel row's VERSION column is build.sh's --userversion, yyyymmdd-hhmm-<sha>. Returns { channel: sha } for the channels that
// show a version (a row still processing has none).
export const ITCH_CHANNELS = ['windows-hardlight', 'linux-hardlight'];
export function itchVersions(statusText) {
  const out = {};
  for (const line of String(statusText).split('\n')) {
    const cells = line.split('|').map(c => c.trim()); if (cells.length < 6) continue;
    const m = cells[cells.length - 2].match(/^\d{8}-\d{4}-([0-9a-f]{7,40})$/);
    if (cells[1] && m) out[cells[1]] = m[1];
  }
  return out;
}
// The one commit every shipped channel carries, or '' when they differ, one is missing, or the status is unreadable.
export function itchCommit(statusText, channels = ITCH_CHANNELS) {
  const v = itchVersions(statusText), shas = channels.map(c => v[c]);
  return shas.every(x => x && x === shas[0]) ? shas[0] : '';
}

// Count Unity Editors in `ps -eo pid,args` text. Only lines whose program is .../Editor/Unity count (so a shell that merely mentions it does not);
// a run whose -projectPath is `exclude` (the deploy clone's own batch build) is left out.
export function countEditors(psText, exclude = '') {
  let n = 0;
  for (const line of String(psText).split('\n')) {
    const m = line.trim().match(/^\d+\s+(\S*\/Editor\/Unity)(\s.*)?$/); if (!m) continue;
    const pp = (m[2] || '').match(/-projectpath\s+(\S+)/i);
    if (exclude && pp && path.resolve(pp[1]) === path.resolve(exclude)) continue;
    n++;
  }
  return n;
}

// MemAvailable from /proc/meminfo text, in GB (NaN if missing).
export function freeGBFromMeminfo(text) {
  const m = String(text).match(/^MemAvailable:\s+(\d+)\s*kB/m);
  return m ? Number(m[1]) / 1048576 : NaN;
}

// Failure bookkeeping: same commit again adds one attempt; a new commit starts at 1.
export function recordFailure(state, head, now) {
  const f = state.failed && state.failed.commit === head ? state.failed.attempts + 1 : 1;
  return { ...state, failed: { commit: head, attempts: f, at: now } };
}

// Release folders are named <yyyymmddThhmmss>-<buildId>, so name order is time order. Returns the ones to delete (never `current`).
export function pruneList(names, keep = KEEP, current = '') {
  const sorted = [...names].sort();
  return sorted.slice(0, Math.max(0, sorted.length - keep)).filter(n => n !== current);
}
export const releaseName = (when, buildId) => when.toISOString().replace(/[-:]/g, '').slice(0, 15) + '-' + String(buildId).replace(/[^A-Za-z0-9.-]/g, '_');

// A release lists the Build/ files its own build produced in `.own` (JSON array). Only those are linked forward, so a release holds
// its own files plus the previous release's own: enough for a player who loaded the old page, and nothing older piles up.
export const OWN = '.own';
export const ownFiles = dir => { try { return JSON.parse(fs.readFileSync(path.join(dir, OWN), 'utf8')); } catch { return []; } };
export function writeOwn(dir) {
  const b = path.join(dir, 'Build'); const own = fs.existsSync(b) ? fs.readdirSync(b, { withFileTypes: true }).filter(f => f.isFile()).map(f => f.name).sort() : [];
  fs.writeFileSync(path.join(dir, OWN), JSON.stringify(own)); return own;
}

// Hard-link the previous release's OWN Build/ files that the new one lacks. Returns how many.
export function linkOldBuild(prevDir, newDir) {
  const from = path.join(prevDir, 'Build'), to = path.join(newDir, 'Build'); let n = 0;
  if (!fs.existsSync(from)) return 0; fs.mkdirSync(to, { recursive: true });
  for (const name of ownFiles(prevDir)) {
    if (fs.existsSync(path.join(to, name)) || !fs.existsSync(path.join(from, name))) continue;
    fs.linkSync(path.join(from, name), path.join(to, name)); n++;
  }
  return n;
}

// Atomic: temp symlink beside the link, then rename over it (rename(2) replaces the old link in one step).
export function swapSymlink(link, target) {
  const tmp = link + '.tmp-' + process.pid;
  try { fs.unlinkSync(tmp); } catch { /* none */ }
  fs.symlinkSync(target, tmp); fs.renameSync(tmp, link);
}

export function dirSize(dir) {
  let n = 0;
  for (const e of fs.existsSync(dir) ? fs.readdirSync(dir, { withFileTypes: true }) : []) {
    const p = path.join(dir, e.name); if (e.isDirectory()) n += dirSize(p); else if (e.isFile()) n += fs.statSync(p).size;
  }
  return n;
}

// Move the finished build into releases/, link the old files, repoint `current`, prune. Returns the release folder name.
export function publish(deployDir, buildOut, buildId, when = new Date()) {
  const rel = path.join(deployDir, 'releases'); fs.mkdirSync(rel, { recursive: true });
  const link = path.join(deployDir, 'current'); let prev = '';
  try { prev = fs.realpathSync(link); } catch { /* first release */ }
  const name = releaseName(when, buildId), dest = path.join(rel, name);
  fs.renameSync(buildOut, dest); writeOwn(dest);   // before linking: only what this build made is its own
  const linked = prev && prev !== dest ? linkOldBuild(prev, dest) : 0;
  swapSymlink(link, dest);
  for (const old of pruneList(fs.readdirSync(rel), KEEP, name)) fs.rmSync(path.join(rel, old), { recursive: true, force: true });
  return { name, dest, linked, size: dirSize(dest) };
}

export function readState(file) { try { return JSON.parse(fs.readFileSync(file, 'utf8')); } catch { return {}; } }
export function writeState(file, s) { const t = file + '.tmp'; fs.writeFileSync(t, JSON.stringify(s, null, 2) + '\n'); fs.renameSync(t, file); }
