#!/usr/bin/env node
// Memory sentinel (README.md, "Cap and sentinel"). Run by metr0niks-sentinel.timer every minute, or by hand:
//   node tools/editors/sentinel.mjs [--dry-run]
// Each run: removes /dev/shm files left by dead Unity processes; closes orphaned (driver gone) and hung batch runs; and when free
// memory, swap, /dev/shm or load cross the thresholds in cap-lib.mjs, or more Editors than the cap are open, closes one or two more:
// oldest batch runs first, then idle interactive Editors. Never kr0's checkout (HL_IDLE_KEEP) or a project with Temp/hl-keep-open.
// Log: ~/.local/share/metr0niks-editors/sentinel.log (HL_IDLE_DIR); a line only when it acts or the machine is under pressure.
import fs from 'node:fs'; import os from 'node:os'; import path from 'node:path'; import { execFileSync } from 'node:child_process';
import { pruneLibraries, WT_PRUNE_BELOW_GB, WT_IDLE_DAYS, PRUNE_BELOW_GB, PRUNE_TO_GB, PRUNE_IDLE_H, plan, pressure, staleShm, windows, stuckOnDialog, IDLE_CPU, KEEP_FILE, HUNG_MIN, SILENT_MIN, ORPHAN_MIN, WARN_FREE_GB, CRIT_FREE_GB } from './cap-lib.mjs';
import { editors, mem, shm, load1, cores, limits, sleep, mainCheckout, disk } from './probe.mjs';

const dry = process.argv.includes('--dry-run');
const env = (k, d) => (process.env[k] !== undefined && process.env[k] !== '' ? Number(process.env[k]) : d);
const dir = process.env.HL_IDLE_DIR || path.join(os.homedir(), '.local/share/metr0niks-editors'); fs.mkdirSync(dir, { recursive: true });
const log = s => { fs.appendFileSync(path.join(dir, 'sentinel.log'), `${new Date().toISOString()} ${s}\n`); console.log(s); };
const keep = new Set((process.env.HL_IDLE_KEEP || mainCheckout()).split(':').filter(Boolean).map(p => path.resolve(p)));
const hz = Number(execFileSync('getconf', ['CLK_TCK'], { encoding: 'utf8' })) || 100;
const read = f => { try { return fs.readFileSync(f, 'utf8'); } catch { return ''; } };
const alive = pid => { const st = read(`/proc/${pid}/stat`); return !!st && st.slice(st.lastIndexOf(')') + 2, st.lastIndexOf(')') + 3) !== 'Z'; };   // a zombie is dead
const cpuSec = pid => { const t = read(`/proc/${pid}/stat`); const r = t.slice(t.lastIndexOf(')') + 2).split(' '); return (Number(r[11]) + Number(r[12])) / hz; };
const pids = () => fs.readdirSync('/proc').filter(n => /^\d+$/.test(n));

// 1. Stale /dev/shm files.
const SHM = '/dev/shm'; const now = Date.now(); const acts = [];
const files = []; for (const name of fs.readdirSync(SHM)) { try { files.push({ name, ageMin: (now - fs.statSync(path.join(SHM, name)).mtimeMs) / 60000 }); } catch {} }
if (files.some(f => /udsMem|^mono\./.test(f.name))) {
  const held = new Set();
  for (const p of pids()) {
    try { for (const fd of fs.readdirSync(`/proc/${p}/fd`)) { try { const l = fs.readlinkSync(`/proc/${p}/fd/${fd}`); if (l.startsWith(SHM + '/')) held.add(path.basename(l.replace(/ \(deleted\)$/, ''))); } catch {} } } catch {}
    for (const m of read(`/proc/${p}/maps`).matchAll(/\/dev\/shm\/(\S+)/g)) held.add(m[1]);
  }
  let freed = 0; const gone = [];
  for (const name of staleShm(files, held, alive, env('HL_SENTINEL_SHM_STALE_MIN', undefined))) {
    const f = path.join(SHM, name); let kb = 0; try { kb = fs.statSync(f).blocks / 2; } catch {}
    if (!dry) { try { fs.unlinkSync(f); } catch { continue; } }
    freed += kb; gone.push(name);
  }
  if (gone.length) acts.push(`${dry ? 'would remove' : 'removed'} ${gone.length} stale /dev/shm files from dead Unity processes, ${(freed / 1048576).toFixed(1)} GB`);
}

// 2. Editors, their parents and how busy each was since the last run.
const stateFile = path.join(dir, 'sentinel-state.json'); let state = {}; try { state = JSON.parse(read(stateFile)); } catch {}
const next = {}; const t = now / 1000;
const eds = editors().map(e => {
  const pcomm = read(`/proc/${e.ppid}/comm`).trim();
  const cpu = cpuSec(e.pid); const old = state[e.pid];
  const idle = !e.batch && old && t - old.t >= 30 ? (cpu - old.cpu) / (t - old.t) < env('HL_SENTINEL_IDLE_CPU', IDLE_CPU) : false;
  next[e.pid] = { t, cpu };
  let logIdleSec = NaN;
  if (e.batch && e.logFile && e.logFile !== '-') { try { logIdleSec = t - fs.statSync(path.isAbsolute(e.logFile) ? e.logFile : path.join(path.dirname(e.project), e.logFile)).mtimeMs / 1000; } catch {} }
  return { ...e, logIdleSec, orphan: e.ppid === 1 || pcomm === 'systemd', keep: keep.has(e.project) || (e.project && fs.existsSync(path.join(e.project, KEEP_FILE))), idle };
});
// Editors stuck on a modal dialog (scene backup, safe mode, crash reporter) for two runs in a row: nobody is there to click it.
let wins = []; try { wins = windows(execFileSync('wmctrl', ['-lp'], { encoding: 'utf8', timeout: 10000, env: { ...process.env, DISPLAY: process.env.DISPLAY || ':1' } })); } catch {}
const dlg = stuckOnDialog(eds, wins, state._dialogs || {}); next._dialogs = dlg.seen;
next._overRuns = eds.length > limits().cap ? (state._overRuns || 0) + 1 : 0;   // runs in a row over the cap
fs.writeFileSync(stateFile, JSON.stringify(next));

const L = limits(); const m = mem(); const s = shm();
const sys = { availGB: m.availGB, swapUsedShare: m.swapUsedShare, shmShare: s.share, load1: load1(), cores: cores() };
const th = { cap: L.cap, warnFreeGB: env('HL_SENTINEL_WARN_GB', WARN_FREE_GB), critFreeGB: env('HL_SENTINEL_CRIT_GB', CRIT_FREE_GB), hungMin: env('HL_SENTINEL_HUNG_MIN', HUNG_MIN), silentMin: env('HL_SENTINEL_SILENT_MIN', SILENT_MIN), orphanMin: env('HL_SENTINEL_ORPHAN_MIN', ORPHAN_MIN) };
// Over the cap with plenty of memory is not an emergency (2026-11-23: the sentinel killed many test shards that a race had let in).
// Starts now reserve slots (reserve.mjs), so overshoot is brief; extras are closed only after OVER_GRACE runs in a row, or at once
// when memory, swap, /dev/shm or load are also under pressure.
const OVER_GRACE = env('HL_SENTINEL_OVER_GRACE_RUNS', 3);
const memP = pressure(sys, 0, th); const overWait = !memP.level && next._overRuns > 0 && next._overRuns < OVER_GRACE;
const p = overWait ? { level: 0, why: [`${eds.length} Editors > cap ${L.cap}, run ${next._overRuns} of ${OVER_GRACE} before closing extras`] } : pressure(sys, eds.length, th);
const close = plan(eds, p.level, overWait ? { ...th, cap: Infinity } : th);
for (const d of dlg.stuck) {
  const e = eds.find(x => x.pid === d.pid);
  // Only kr0's checkout is spared: Temp/hl-keep-open guards against idle and pressure closes, but an Editor on a modal does no work,
  // and a crash leaves that file behind in Temp (a clean close wipes it).
  if (keep.has(e.project)) { acts.push(`kr0's Editor ${d.project} (pid ${d.pid}) is stuck on "${d.title}"; left alone`); continue; }
  if (!close.some(c => c.pid === d.pid)) close.push({ pid: d.pid, project: d.project, batch: false, modal: true, why: `stuck on dialog "${d.title}"` });
}
const head = `${eds.length}/${L.cap} Editors, ${m.availGB.toFixed(1)} GB free, swap ${Math.round(m.swapUsedShare * 100)}%, /dev/shm ${s.usedGB.toFixed(1)} GB, load ${sys.load1.toFixed(1)}`;
if (p.level || p.why.length || close.length || acts.length) log(`${dry ? '[dry] ' : ''}${head}${p.why.length ? ' | pressure ' + p.level + ': ' + p.why.join('; ') : ''}`);
for (const a of acts) log(`  ${a}`);

// 3. Close. Batch runs: TERM the run and its children, KILL what is left after 20 s. Interactive: `unity close --force` (does not save).
const kids = pid => pids().filter(c => read(`/proc/${c}/stat`).replace(/^.*\) /, '').split(' ')[1] === String(pid)).map(Number);
const signal = (pid, sig) => { try { process.kill(pid, sig); } catch {} };
const term = [];
for (const c of close) {
  const what = `${c.batch ? 'batch' : 'interactive'} ${c.project} (pid ${c.pid}): ${c.why}`;
  if (dry) { log(`  would close ${what}`); continue; }
  if (c.batch || c.modal) { const all = [c.pid, ...kids(c.pid)]; all.forEach(x => signal(x, 'SIGTERM')); term.push(...all); log(`  closed ${what}`); continue; }
  try { execFileSync('unity', ['close', c.project, '--timeout', '60', '--force', '--no-banner', '--non-interactive'], { stdio: 'pipe', timeout: 90000 }); log(`  closed ${what}`); }
  catch (err) { signal(c.pid, 'SIGTERM'); term.push(c.pid); log(`  unity close failed (${String(err.stderr || err.message).trim().split('\n').pop()}); sent TERM to ${what}`); }
}
if (term.length) { await sleep(20000); const left = term.filter(alive); left.forEach(x => signal(x, 'SIGKILL')); if (left.length) log(`  killed ${left.length} process(es) that ignored TERM`); }

// Scene backups (Temp/__Backupscenes) left by a crash or a kill make the next interactive start ask "Scene Backup Detected" and wait.
// For every project no Editor has open, move them to scene-backups/ (kept, never deleted). kr0's checkout is left alone.
function projectDirs() {   // every <checkout>/unity under ~/Developer and the Metr0niks worktrees
  const dev = path.join(os.homedir(), 'Developer'); const out = [];
  const add = d => { const u = path.join(d, 'unity'); if (fs.existsSync(path.join(u, 'Assets'))) out.push(u); };
  try { for (const n of fs.readdirSync(dev)) add(path.join(dev, n)); } catch {}
  try { const wt = path.join(dev, 'Metr0niks/.claude/worktrees'); for (const n of fs.readdirSync(wt)) add(path.join(wt, n)); } catch {}
  return out;
}
const open = new Set(editors().map(e => e.project));
const roots = projectDirs().filter(u => fs.existsSync(path.join(u, 'Temp/__Backupscenes')));
for (const u of roots) {
  if (open.has(u) || keep.has(u)) continue;
  const to = path.join(dir, 'scene-backups', `${u.replace(/^\/+/, '').replace(/[^A-Za-z0-9._-]+/g, '_')}-${new Date().toISOString().replace(/[:.]/g, '-')}`);
  if (dry) { log(`  would move scene backups of ${u} to ${to}`); continue; }
  try { fs.mkdirSync(path.dirname(to), { recursive: true }); fs.renameSync(path.join(u, 'Temp/__Backupscenes'), to); log(`  moved scene backups of ${u} to ${to} (so its next start does not stop on "Scene Backup Detected")`); }
  catch (err) { log(`  could not move scene backups of ${u}: ${err.message}`); }
}

// Low disk: delete the Unity Library (a cache Unity rebuilds on the next open) of projects nobody has used for 2 days, oldest first.
// Never kr0's checkout, a utest pool folder (Metr0niks-run-<n>), the deploy clone (Metr0niks-web), an open project or hl-keep-open.
const diskGB = disk();
if (diskGB < env('HL_SENTINEL_PRUNE_BELOW_GB', PRUNE_BELOW_GB)) {
  const openNow = new Set(editors().map(e => e.project)); const h = Date.now() / 3.6e6; const libs = [];
  const mt = f => { try { return fs.statSync(f).mtimeMs / 3.6e6; } catch { return 0; } };
  for (const u of projectDirs()) {
    if (!fs.existsSync(path.join(u, 'Library'))) continue;
    const last = Math.max(...['Library', 'Library/ArtifactDB', 'Library/SourceAssetDB', 'Logs', 'Temp'].map(f => mt(path.join(u, f))));
    const prot = keep.has(u) || /\/Metr0niks-(run-\d+|web)\/unity$/.test(u) || fs.existsSync(path.join(u, KEEP_FILE));
    libs.push({ project: u, idleH: h - last, open: openNow.has(u), protected: prot });
  }
  const sizeGB = u => { try { return Number(execFileSync('du', ['-sk', path.join(u, 'Library')], { encoding: 'utf8', timeout: 120000 }).split('\t')[0]) / 1048576; } catch { return 0; } };
  const pr = pruneLibraries(libs, diskGB, sizeGB, { belowGB: env('HL_SENTINEL_PRUNE_BELOW_GB', PRUNE_BELOW_GB), toGB: env('HL_SENTINEL_PRUNE_TO_GB', PRUNE_TO_GB), idleH: env('HL_SENTINEL_PRUNE_IDLE_H', PRUNE_IDLE_H) });
  if (pr.length) log(`${dry ? '[dry] ' : ''}disk ${diskGB.toFixed(0)} GB free (prunes under ${env('HL_SENTINEL_PRUNE_BELOW_GB', PRUNE_BELOW_GB)}): ${pr.length} idle Unity Libraries to remove`);
  for (const l of pr) {
    const what = `${l.project}/Library (${l.gb.toFixed(1)} GB, idle ${Math.round(l.idleH)} h)`;
    if (dry) { log(`  would remove ${what}`); continue; }
    if (editors().some(e => e.project === l.project)) { log(`  skipped ${what}: an Editor opened it`); continue; }
    try { fs.rmSync(path.join(l.project, 'Library'), { recursive: true, force: true }); log(`  removed ${what}`); } catch (err) { log(`  could not remove ${what}: ${err.message}`); }
  }
}

// Still low after Libraries: remove whole git worktrees of the Metr0niks repo (about 5 GB each, mostly art/) whose HEAD is merged
// into origin/main, with no uncommitted tracked change, untouched for WT_IDLE_DAYS, and no process or Editor in them. Oldest first,
// until PRUNE_TO_GB is free. Branches stay; untracked files in them are lost. Log: worktree-prune.log (kr0 2026-11-24).
if (disk() < env('HL_SENTINEL_WT_PRUNE_BELOW_GB', WT_PRUNE_BELOW_GB)) {
  const repo = path.join(os.homedir(), 'Developer/Metr0niks'); const git = (...a) => execFileSync('git', ['-C', repo, ...a], { encoding: 'utf8', timeout: 120000 });
  const wlog = s => fs.appendFileSync(path.join(dir, 'worktree-prune.log'), `${new Date().toISOString()} ${s}\n`);
  try {
    git('fetch', '-q', 'origin', 'main');
    const busy = new Set(); for (const p of pids()) { try { busy.add(fs.readlinkSync(`/proc/${p}/cwd`)); } catch {} }
    const used = w => [...busy].some(c => c === w || c.startsWith(w + '/')) || editors().some(e => e.project.startsWith(w + '/'));
    const wts = git('worktree', 'list', '--porcelain').split('\n').filter(l => l.startsWith('worktree ')).map(l => l.slice(9)).filter(w => w !== repo && !/\/Metr0niks-(run-\d+|web|feedback|tip)$/.test(w));
    const cands = [];
    for (const w of wts) {
      try {
        const ageD = (Date.now() - fs.statSync(w).mtimeMs) / 864e5; if (ageD < env('HL_SENTINEL_WT_IDLE_DAYS', WT_IDLE_DAYS)) continue;
        const h = execFileSync('git', ['-C', w, 'rev-parse', 'HEAD'], { encoding: 'utf8' }).trim();
        try { git('merge-base', '--is-ancestor', h, 'origin/main'); } catch { continue; }
        if (execFileSync('git', ['-C', w, 'status', '--porcelain', '--untracked-files=no'], { encoding: 'utf8' }).trim()) continue;
        if (!used(w)) cands.push({ w, ageD });
      } catch {}
    }
    cands.sort((a, b) => b.ageD - a.ageD);
    for (const c of cands) {
      if (disk() >= env('HL_SENTINEL_PRUNE_TO_GB', PRUNE_TO_GB)) break;
      if (dry) { log(`  would remove worktree ${c.w} (merged, clean, idle ${Math.round(c.ageD)} d)`); continue; }
      try { git('worktree', 'remove', '--force', c.w); const m = `removed worktree ${c.w} (merged, clean, idle ${Math.round(c.ageD)} d; branch kept)`; log(`  ${m}`); wlog(m); }
      catch (err) { log(`  could not remove worktree ${c.w}: ${String(err.stderr || err.message).trim().split('\n').pop()}`); }
    }
  } catch (err) { log(`  worktree prune skipped: ${err.message}`); }
}
if (!p.level && !close.length && !acts.length) console.log(`ok: ${head}`);
