// tools/editors/cap-lib.mjs: the Editor cap, the memory pressure levels and what the sentinel closes.
import assert from 'node:assert/strict';
import { listAll, memFromMeminfo, slot, pressure, plan, staleShm, CAP } from '../../tools/editors/cap-lib.mjs';
let n = 0; const ok = (c, m) => { assert.ok(c, m); n++; };

const ps = ` 11 4196 6000 /home/kr0/Unity/Hub/Editor/6000.6.5f1/Editor/Unity -projectpath /a/unity -useHub
 12 1 5900 /home/kr0/Unity/Hub/Editor/6000.6.5f1/Editor/Unity -batchmode -projectPath /run-2/unity -runTests -testPlatform EditMode
 13 9 30 /bin/bash -c pgrep -af "Editor/Unity " -projectpath /x
 14 12 50 Unity -adb2 -batchMode -noUpm -name AssetImportWorkerHW0 -projectPath /run-2/unity
 15 77 600 /home/kr0/Unity/Hub/Editor/6000.6.5f1/Editor/Unity -batchmode -quit -projectPath /web/unity -executeMethod X`;
const eds = listAll(ps);
ok(eds.length === 3 && eds.map(e => e.pid).join() === '11,12,15', 'Editors only: no shells, no import workers');
ok(!eds[0].batch && eds[1].batch && eds[1].tests && !eds[2].tests && eds[1].ppid === 1 && eds[1].ageSec === 5900, 'batch, test run, parent and age read');

const mi = 'MemTotal:       131072000 kB\nMemAvailable:    10485760 kB\nSwapTotal:       8388608 kB\nSwapFree:         838861 kB\n';
const m = memFromMeminfo(mi); ok(Math.abs(m.availGB - 10) < 1e-9 && Math.abs(m.swapUsedShare - 0.9) < 1e-6, 'MemAvailable in GB and swap share in use');

const E = k => Array.from({ length: k }, (_, i) => ({ pid: i + 1, project: `/p${i}`, batch: false, tests: false, ageSec: 60 }));
ok(CAP === 6, 'the cap is 6 Editors (kr0-linux, 2026-11-23)');
ok(slot(E(5), 40).ok && !slot(E(6), 40).ok, 'five open: one more may start; six: wait');
{ const k = (p) => p === '/k'; const mine = { pid: 9, project: '/k', batch: false }, crew = (n) => E(n).map((e) => ({ ...e, project: '/c' + e.pid, batch: true }));
  ok(slot([mine, ...crew(4)], 40, { isKr0: k }).ok && !slot([mine, ...crew(5)], 40, { isKr0: k }).ok, "kr0's Editor holds its own seat: the crew starts up to 5 beside it");
  ok(!slot(crew(5), 40, { isKr0: k }).ok, 'without kr0 open the crew still stops at 5'); }
ok(!slot(E(2), 8).ok && /needs 12/.test(slot(E(2), 8).reason), 'too little free memory: wait');
ok(slot(E(2), NaN).ok, 'unknown memory does not block');
const runners = [...E(2), ...[1, 2, 3].map(i => ({ pid: 100 + i, project: `/run-${i}`, batch: true, tests: true, ageSec: 60 }))];
ok(!slot(runners, 60, { utest: true }).ok && slot(runners, 60).ok, 'three test runs: a fourth utest shard waits, an interactive Editor may still start');

const calm = { availGB: 60, swapUsedShare: 0.2, shmShare: 0.1, load1: 8, cores: 16 };
ok(pressure(calm, 4).level === 0, 'calm machine: no pressure');
ok(pressure({ ...calm, availGB: 14 }).level === 1 && pressure({ ...calm, availGB: 14, swapUsedShare: 1 }).level === 2, 'under 16 GB: level 1, with swap full: level 2');
ok(pressure({ ...calm, availGB: 6 }).level === 2, 'under 8 GB: level 2');
ok(pressure(calm, 9).level === 1 && pressure({ ...calm, shmShare: 0.8 }).level === 1 && pressure({ ...calm, load1: 60 }).level === 1, 'over the cap, /dev/shm over half, or load over 3 per core: level 1');

const ed = (pid, o) => ({ pid, project: `/p${pid}`, batch: true, ageSec: 600, orphan: false, keep: false, idle: false, ...o });
ok(plan([ed(1, { orphan: true }), ed(2, { orphan: true, ageSec: 60 })], 0).map(c => c.pid).join() === '1', 'orphaned batch run past 5 min closes with no pressure; a fresh one is left');
ok(plan([ed(1, { ageSec: 160 * 60 })], 0).length === 1 && plan([ed(1, { ageSec: 100 * 60 })], 0).length === 0, 'a batch run over 150 min is hung; a 100 min full-pass shard is not');
const mix = [ed(1, { batch: false, ageSec: 9000, idle: false }), ed(2, { batch: false, ageSec: 8000, idle: true }), ed(3, { ageSec: 300 }), ed(4, { ageSec: 900 })];
ok(plan(mix, 1).map(c => c.pid).join() === '3', 'level 1: the newest batch run first (it loses the least work)');
ok(plan(mix, 2).map(c => c.pid).join() === '3,4', 'level 2: two, batch runs before interactive');
ok(plan(mix.filter(e => !e.batch), 2).map(c => c.pid).join() === '2', 'then idle interactive Editors; a busy one is never closed');
ok(plan([ed(1, { orphan: true, keep: true, ageSec: 9e3 }), ed(2, { batch: false, idle: true, keep: true })], 2).length === 0, 'kept Editors (kr0 checkout, hl-keep-open) are never closed');
const many = Array.from({ length: 8 }, (_, i) => ed(i + 1, { ageSec: 100 + i }));
ok(plan(many, 0).length === 2, 'eight open with a cap of six and no memory pressure: close two');

const files = [{ name: 'udsMemabc123', ageMin: 30 }, { name: 'sem.udsMemabc123', ageMin: 30 }, { name: 'udsMemdef456', ageMin: 30 },
  { name: 'udsMem999', ageMin: 1 }, { name: 'mono.42', ageMin: 30 }, { name: 'mono.43', ageMin: 30 }, { name: 'snap.discord', ageMin: 99 }, { name: 'u1000-Shm_x', ageMin: 99 }];
const st = staleShm(files, new Set(['udsMemdef456']), pid => pid === 43);
ok(st.join() === 'udsMemabc123,sem.udsMemabc123,mono.42', 'stale: unheld Unity segments past 5 min and mono files of dead pids; never other apps or held ones');
console.log(`editors-cap-check: ${n} checks pass`);

// Unattended Editors: modal dialogs
import('../../tools/editors/cap-lib.mjs').then(({ isBlockingDialog, windows, stuckOnDialog }) => {
  let k = 0; const ok2 = (c, m) => { assert.ok(c, m); k++; };
  ok2(['Scene Backup Detected', 'Enter Safe Mode?', 'Unity Bug Reporter', 'Script Updating Consent'].every(isBlockingDialog), 'known blocking dialogs');
  ok2(!['Unity', 'Unity - unity - CrashSite - Windows, Mac, Linux - Unity 6.6', 'Hold on...', 'Claude'].some(isBlockingDialog), 'main windows, progress bars and other apps are not');
  const w = windows('0x09a00142  0 3306282 kr0-linux Scene Backup Detected\n0x02a003ed -1 2988553 kr0-linux Unity - unity - Untitled\n0x0bc00007  0 2976187 kr0-linux ');
  ok2(w.length === 3 && w[0].pid === 3306282 && w[0].title === 'Scene Backup Detected' && w[2].title === '', 'wmctrl -lp parsed');
  const eds = [{ pid: 3306282, project: '/a/unity' }, { pid: 2988553, project: '/b/unity' }];
  const r1 = stuckOnDialog(eds, w, {}); ok2(!r1.stuck.length && r1.seen['0x09a00142'] === 3306282, 'first sighting: remember, do not close');
  const r2 = stuckOnDialog(eds, w, r1.seen); ok2(r2.stuck.length === 1 && r2.stuck[0].project === '/a/unity', 'same dialog a run later: stuck');
  ok2(!stuckOnDialog(eds, [w[1]], r1.seen).stuck.length, 'dialog answered: not stuck');
  console.log(`editors-dialog-check: ${k} checks pass`);
});

// Hung batch runs: a log that stopped growing
import('../../tools/editors/cap-lib.mjs').then(({ plan, listAll }) => {
  let k = 0; const ok3 = (c, m) => { assert.ok(c, m); k++; };
  const r = listAll(' 7 1 60 /x/Editor/Unity -batchmode -projectPath /p/unity -runTests -logFile /c/shard1.log');
  ok3(r[0].logFile === '/c/shard1.log', 'the -logFile path is read');
  const b = (pid, o) => ({ pid, project: '/p' + pid, batch: true, ageSec: 3600, orphan: false, keep: false, idle: false, ...o });
  ok3(plan([b(1, { logIdleSec: 25 * 60 })], 0).length === 1, 'log silent 25 min: hung, closed with no pressure');
  ok3(plan([b(1, { logIdleSec: 5 * 60 })], 0).length === 0 && plan([b(1, { logIdleSec: NaN })], 0).length === 0, 'log written 5 min ago, or no log: left running');
  ok3(plan([b(1, { logIdleSec: 25 * 60 })], 0, { silentMin: 30 }).length === 0, 'the silence limit can be raised');
  console.log(`editors-silent-check: ${k} checks pass`);
});

// Slot reservations: which still count
import('../../tools/editors/reserve.mjs').then(({ pending }) => {
  let k = 0; const ok4 = (c, m) => { assert.ok(c, m); k++; };
  const now = 1e9; const rs = [{ project: '/a', holder: 0, at: now - 60000 }, { project: '/b', holder: 0, at: now - 5 * 60000 }, { project: '/c', holder: 42, at: now }, { project: '/d', holder: 43, at: now }];
  const live = pending(rs, new Set(['/a']), now, (pid) => pid === 43).map((r) => r.project);
  ok4(live.join() === '/d', 'a reservation ends when its Editor runs, after 3 min, or when its holder exits');
  console.log(`editors-reserve-check: ${k} checks pass`);
});

// Disk: no new Editor under the floor; prune idle Libraries oldest first
import('../../tools/editors/cap-lib.mjs').then(({ slot, pruneLibraries }) => {
  let k = 0; const ok5 = (c, m) => { assert.ok(c, m); k++; };
  ok5(!slot([], 60, { diskGB: 20 }).ok && /on disk/.test(slot([], 60, { diskGB: 20 }).reason) && slot([], 60, { diskGB: 80 }).ok, 'under 30 GB free disk: no new Editor');
  const libs = [{ project: '/old', idleH: 400 }, { project: '/older', idleH: 900 }, { project: '/fresh', idleH: 5 }, { project: '/open', idleH: 999, open: true }, { project: '/pool', idleH: 999, protected: true }, { project: '/mid', idleH: 100 }];
  const pr = pruneLibraries(libs, 60, () => 40);
  ok5(pr.map(p => p.project).join() === '/older,/old,/mid', 'oldest idle first until 150 GB free; never open, protected or recent');
  ok5(pruneLibraries(libs, 60, () => 50).length === 2, 'stops once the target is reached');
  ok5(pruneLibraries(libs, 120, () => 40).length === 0, 'enough disk: nothing removed');
  console.log(`editors-disk-check: ${k} checks pass`);
});
