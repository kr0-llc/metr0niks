// Pure parts of the Editor cap and the memory sentinel (tools/editors/README.md, "Cap and sentinel"). No processes, no Unity: testable.
// Why (2026-11-23): kr0-linux (125 GB RAM, 8 GB swap, 16 cores) ran 12 Unity Editors (5 agent Editors, 6 utest runners, a hazards run)
// with 44 GB of shared memory, 39 GB of it leaked by killed Editors. The kernel ran out of memory twice and killed the Claude app.
// One Editor tree costs about 7 to 9 GB (Editor 3 to 5, Burst server 1, import workers 0.8 each, DataStore 0.3, its /dev/shm segment
// about 1.5), more in Play Mode. Six of them is about 50 GB, which leaves room for a WebGL build (8 GB peak), the desktop apps and margin.
import path from 'node:path';

export const CAP = 6;               // Unity Editors at once, interactive and batch together (HL_EDITOR_CAP)
export const UTEST_MAX = 3;         // of which utest runners at most (UTEST_MAX_RUNNERS)
export const START_FREE_GB = 12;    // a new Editor starts only with this much MemAvailable (HL_EDITOR_START_FREE_GB)
// Sentinel thresholds (HL_SENTINEL_* in the service's Environment=).
export const WARN_FREE_GB = 16;     // under this MemAvailable: close one Editor per run
export const CRIT_FREE_GB = 8;      // under this, or swap nearly full while under WARN: close two per run
export const SWAP_FULL = 0.9;       // share of swap in use that counts as full
export const SHM_WARN = 0.5;        // /dev/shm use as a share of its size
export const LOAD_PER_CORE = 3;     // 1-minute load above cores x this counts as pressure
export const SILENT_MIN = 20;       // a batch run whose -logFile has not grown for this long is hung (2026-11-23: three utest shards spun
                                    // at full CPU with silent logs for over an hour; a test class writes to the log every few seconds)
export const HUNG_MIN = 150;        // a batch run older than this is hung (a --final utest shard at 2 jobs runs about 75 min, more under load)
export const ORPHAN_MIN = 5;        // a batch run whose driver died (parent is init or systemd --user) is closed after this
export const IDLE_CPU = 0.02;       // interactive Editor under 2% of a core since the last run counts as idle
export const SHM_STALE_MIN = 5;     // a /dev/shm file nobody holds is removed once it is this old
export const KEEP_FILE = 'Temp/hl-keep-open';
// Disk (2026-11-24: the drive reached 97%, 60 GB free; each project's Unity Library is 5 to 9 GB and dozens of old worktrees keep theirs).
export const DISK_MIN_GB = 30;      // no new Editor under this much free disk (HL_EDITOR_DISK_MIN_GB)
export const PRUNE_BELOW_GB = 100;  // the sentinel prunes idle Libraries when free disk drops under this (HL_SENTINEL_PRUNE_BELOW_GB)
export const PRUNE_TO_GB = 150;     // and stops once this much is free
export const WT_PRUNE_BELOW_GB = 60;  // under this, after Libraries, remove whole worktrees that are merged, clean and idle (kr0 2026-11-24)
export const WT_IDLE_DAYS = 3;
export const PRUNE_IDLE_H = 48;     // a Library is idle when its project had no Editor and no Library or Logs change for this long

// Every Unity Editor (not import workers, not shells) from `ps -eo pid,ppid,etimes,args` text.
// Returns [{ pid, ppid, ageSec, project, batch, tests (a -runTests run) }].
export function listAll(psText) {
  const out = [];
  for (const line of String(psText).split('\n')) {
    const m = line.trim().match(/^(\d+)\s+(\d+)\s+(\d+)\s+(\S*\/Editor\/Unity)(\s.*)?$/); if (!m) continue;
    const args = m[5] || ''; const pp = args.match(/-projectpath\s+(\S+)/i);
    out.push({ pid: +m[1], ppid: +m[2], ageSec: +m[3], project: pp ? path.resolve(pp[1]) : '', batch: /\s-batchmode(\s|$)/i.test(args), tests: /\s-runTests(\s|$)/i.test(args), logFile: (args.match(/-logFile\s+(\S+)/i) || [])[1] || '' });
  }
  return out;
}

// /proc/meminfo text -> { availGB, totalGB, swapUsedShare }.
export function memFromMeminfo(text) {
  const kb = k => { const m = String(text).match(new RegExp(`^${k}:\\s+(\\d+)\\s*kB`, 'm')); return m ? +m[1] : NaN; };
  const st = kb('SwapTotal'), sf = kb('SwapFree');
  return { availGB: kb('MemAvailable') / 1048576, totalGB: kb('MemTotal') / 1048576, swapUsedShare: st > 0 ? (st - sf) / st : 0 };
}

// May one more Editor start? editors: listAll(). opts: { cap, startFreeGB, utest (this start is a utest runner), utestMax, isPool(project) }.
// kr0 2026-12-07 ("yes go with recommendations"): kr0's own interactive Editor (isKr0) keeps one of the cap's seats, so the crew
// starts at most cap - 1 Editors and kr0's Editor never blocks a runner; the total stays at or under the cap.
export function slot(editors, freeGB, { cap = CAP, startFreeGB = START_FREE_GB, utest = false, utestMax = UTEST_MAX, isPool = () => false, isKr0 = null, diskGB = NaN, diskMinGB = DISK_MIN_GB } = {}) {
  if (Number.isFinite(diskGB) && diskGB < diskMinGB) return { ok: false, reason: `${diskGB.toFixed(0)} GB free on disk (a new Editor needs ${diskMinGB})` };
  if (isKr0) { const crew = editors.filter(e => !(isKr0(e.project) && !e.batch)).length; if (crew >= cap - 1) return { ok: false, reason: `${crew} crew Editors open (crew cap ${cap - 1}; one seat is kr0's)` }; }
  else if (editors.length >= cap) return { ok: false, reason: `${editors.length} Unity Editors open (cap ${cap})` };
  if (utest) { const r = editors.filter(e => e.batch && (e.tests || isPool(e.project))).length; if (r >= utestMax) return { ok: false, reason: `${r} utest runners busy (max ${utestMax})` }; }
  if (Number.isFinite(freeGB) && freeGB < startFreeGB) return { ok: false, reason: `${freeGB.toFixed(1)} GB free (a new Editor needs ${startFreeGB})` };
  return { ok: true, reason: `${editors.length}/${cap} Editors, ${Number.isFinite(freeGB) ? freeGB.toFixed(1) + ' GB free' : 'memory unknown'}` };
}

// How hard the machine is pressed. sys: { availGB, swapUsedShare, shmShare, load1, cores }, count: Editors open. Returns { level 0|1|2, why[] }.
export function pressure(sys, count, t = {}) {
  const warn = t.warnFreeGB ?? WARN_FREE_GB, crit = t.critFreeGB ?? CRIT_FREE_GB, cap = t.cap ?? CAP;
  const why = []; let level = 0;
  const up = (l, w) => { level = Math.max(level, l); why.push(w); };
  if (sys.availGB < crit) up(2, `${sys.availGB.toFixed(1)} GB free < ${crit}`);
  else if (sys.availGB < warn) up(sys.swapUsedShare >= (t.swapFull ?? SWAP_FULL) ? 2 : 1, `${sys.availGB.toFixed(1)} GB free < ${warn}${sys.swapUsedShare >= (t.swapFull ?? SWAP_FULL) ? ', swap full' : ''}`);
  if (count > cap) up(1, `${count} Editors > cap ${cap}`);
  if (sys.shmShare >= (t.shmWarn ?? SHM_WARN)) up(1, `/dev/shm ${Math.round(sys.shmShare * 100)}% used`);
  if (sys.cores && sys.load1 > sys.cores * (t.loadPerCore ?? LOAD_PER_CORE)) up(1, `load ${sys.load1.toFixed(0)} > ${sys.cores * (t.loadPerCore ?? LOAD_PER_CORE)}`);
  return { level, why };
}

// Which Editors to close this run. eds: listAll() rows plus { orphan (driver died), keep (kr0's checkout or Temp/hl-keep-open),
// idle (interactive, under IDLE_CPU since the last run) }. Always: orphaned batch runs past ORPHAN_MIN, hung ones past HUNG_MIN, and ones whose log (logIdleSec) went quiet for SILENT_MIN.
// Under pressure, also one (level 1) or two (level 2) more: the NEWEST batch runs first (the run that tipped the machine over loses the
// least work; closing the oldest kept killing long full-pass shards 30 to 60 min in, 2026-11-23), then idle interactive Editors, oldest first;
// never a busy interactive Editor and never a kept one. Returns [{ pid, project, batch, why }].
export function plan(eds, level, t = {}) {
  const hung = (t.hungMin ?? HUNG_MIN) * 60, orph = (t.orphanMin ?? ORPHAN_MIN) * 60;
  const close = []; const seen = new Set();
  const take = (e, why) => { if (seen.has(e.pid) || e.keep) return false; seen.add(e.pid); close.push({ pid: e.pid, project: e.project, batch: e.batch, why }); return true; };
  for (const e of eds) if (e.batch && e.orphan && e.ageSec >= orph) take(e, `orphaned batch run (driver gone), ${Math.round(e.ageSec / 60)} min old`);
  const silent = (t.silentMin ?? SILENT_MIN) * 60;
  for (const e of eds) if (e.batch && Number.isFinite(e.logIdleSec) && e.logIdleSec >= silent && e.ageSec >= silent) take(e, `batch run's log silent for ${Math.round(e.logIdleSec / 60)} min (hung)`);
  for (const e of eds) if (e.batch && e.ageSec >= hung) take(e, `batch run ${Math.round(e.ageSec / 60)} min old (hung)`);
  const over = Math.max(0, eds.length - close.length - (t.cap ?? CAP));
  let more = Math.max(level === 2 ? 2 : level === 1 ? 1 : 0, over);
  const byAge = (a, b) => b.ageSec - a.ageSec;
  const byYouth = (a, b) => a.ageSec - b.ageSec;
  for (const e of [...eds.filter(e => e.batch).sort(byYouth), ...eds.filter(e => !e.batch && e.idle).sort(byAge)]) {
    if (more <= 0) break; if (take(e, level && more > over ? 'memory pressure' : 'over the Editor cap')) more--;
  }
  return close;
}

// /dev/shm files left by dead Unity processes. files: [{ name, ageMin }], held: Set of names some process has open or mapped,
// alive(pid): is that pid running. Unity DataStore segments (udsMem*, sem.udsMem*) and mono.<pid> files only.
export function staleShm(files, held, alive, staleMin = SHM_STALE_MIN) {
  return files.filter(f => {
    if (held.has(f.name) || f.ageMin < staleMin) return false;
    if (/^(sem\.)?udsMem[0-9a-f]+$/.test(f.name)) return true;
    const m = f.name.match(/^mono\.(\d+)$/); return !!m && !alive(+m[1]);
  }).map(f => f.name);
}

// Unattended Editors (kr0, 2026-11-23: an Editor sat on "Scene Backup Detected" while kr0 was away). Window titles of modal dialogs
// that block an interactive Editor at start or after a crash; nobody is there to click them.
export const BLOCKING_DIALOGS = [
  /^Scene Backup Detected$/i,        // Temp/__Backupscenes left by a crash or a kill
  /safe mode/i,                      // "Enter Safe Mode?" on compile errors at start
  /^(Unity )?(Bug Reporter|Crash)/i, // Unity Bug Reporter, crash handler windows
  /^Opening Project in Non-Matching Editor/i,
  /^Script Updating Consent$/i,
  /^(Unity )?Package Manager Error/i,
  /^(Failed to|Error|Fatal Error)/i,
];
export const isBlockingDialog = title => BLOCKING_DIALOGS.some(r => r.test(String(title).trim()));

// `wmctrl -lp` text -> [{ id, pid, title }].
export function windows(text) {
  const out = [];
  for (const line of String(text).split('\n')) {
    const m = line.match(/^(0x[0-9a-f]+)\s+-?\d+\s+(\d+)\s+\S+\s?(.*)$/i); if (m) out.push({ id: m[1], pid: +m[2], title: m[3] });
  }
  return out;
}

// Editors stuck on a blocking dialog: the same dialog window seen on this run and the last one (state.dialogs: { [windowId]: pid }).
// eds: listAll() rows. Returns { stuck: [{ pid, project, title }], seen: { [windowId]: pid } } for the next run.
export function stuckOnDialog(eds, wins, lastSeen = {}) {
  const byPid = new Map(eds.map(e => [e.pid, e])); const seen = {}; const stuck = [];
  for (const w of wins) {
    const e = byPid.get(w.pid); if (!e || !isBlockingDialog(w.title)) continue;
    seen[w.id] = w.pid;
    if (lastSeen[w.id] === w.pid && !stuck.some(s => s.pid === e.pid)) stuck.push({ pid: e.pid, project: e.project, title: w.title });
  }
  return { stuck, seen };
}

// Which Unity Libraries the sentinel deletes when disk is low (a Library is a cache: Unity rebuilds it on the next open, slowly).
// libs: [{ project, idleH, open (an Editor has it), protected (kr0's checkout, a utest pool folder, the deploy clone, hl-keep-open) }],
// sizeGB(project) -> GB (measured only for candidates). Oldest first until freeGB reaches toGB. Returns [{ project, gb, idleH }].
export function pruneLibraries(libs, freeGB, sizeGB, { belowGB = PRUNE_BELOW_GB, toGB = PRUNE_TO_GB, idleH = PRUNE_IDLE_H } = {}) {
  if (!(freeGB < belowGB)) return [];
  const out = []; let free = freeGB;
  for (const l of libs.filter(l => !l.open && !l.protected && l.idleH >= idleH).sort((a, b) => b.idleH - a.idleH)) {
    if (free >= toGB) break; const gb = sizeGB(l.project); out.push({ project: l.project, gb, idleH: l.idleH }); free += gb;
  }
  return out;
}
