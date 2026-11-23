// tools/editors/idle-lib.mjs: which Editors count and when one is idle long enough to close.
import assert from 'node:assert/strict';
import { listEditors, cpuFromStat, step, IDLE_MINUTES } from '../../tools/editors/idle-lib.mjs';
let n = 0; const ok = (c, m) => { assert.ok(c, m); n++; };

const ps = ` 11 /home/kr0/Unity/Hub/Editor/6000.6.5f1/Editor/Unity -projectpath /a/unity -useHub
 12 /home/kr0/Unity/Hub/Editor/6000.6.5f1/Editor/Unity -batchmode -nographics -projectPath /b/unity -runTests
 13 /bin/bash -c pgrep -af "Editor/Unity " -projectpath /x
 14 /home/kr0/Unity/Hub/Editor/6000.6.5f1/Editor/Unity -projectPath /c/unity
 15 /home/kr0/Unity/Hub/Editor/6000.6.5f1/Editor/Unity -batchmode -quit -projectPath /web/unity`;
const eds = listEditors(ps);
ok(eds.length === 2 && eds[0].pid === 11 && eds[0].project === '/a/unity' && eds[1].project === '/c/unity', 'only interactive Editors with a project; batch runs and shells left out');

const stat = '497750 (Unity Main (x)) S 1 2 3 4 5 6 7 8 9 10 1200 300 0 0 20 0 50 0 777 1 2';
const s = cpuFromStat(stat, 100); ok(s.cpu === 15 && s.start === '777', 'utime + stime in seconds and the start tick, comm with spaces and parens');

const W = IDLE_MINUTES * 60; const ed = (cpu, extra = {}) => [{ pid: 11, project: '/a/unity', cpu, start: '777', ...extra }];
let st = {}, r;
r = step(st, ed(100), 0); ok(!r.close.length, 'first sample: never close');
r = step(r.state, ed(101), W - 60); ok(!r.close.length, 'idle but not for the whole window yet');
r = step(r.state, ed(102), W); ok(r.close.length === 1 && r.close[0].minutes === IDLE_MINUTES, 'idle for the window: close');
// busy Editor
st = step({}, ed(0), 0).state; r = step(st, ed(0.05 * W), W); ok(!r.close.length, '5% of a core over the window: keep');
// a burst of work restarts the clock only for the window it falls in
st = {}; for (let t = 0; t <= W; t += 300) st = step(st, ed(t === W ? 120 : 0), t).state;
ok(!step(st, ed(120), W).close.length, 'two minutes of work in the window: keep');
let s2 = st; for (let t = W + 300; t <= 2 * W + 300; t += 300) { r = step(s2, ed(120), t); s2 = r.state; }
ok(r.close.length === 1, 'quiet for a whole window after the burst: close');
// guards
st = step({}, ed(0), 0).state;
ok(!step(st, ed(0, { keep: true }), W).close.length, 'Temp/hl-keep-open: keep');
ok(!step(st, ed(0), W, { keepProjects: ['/a/unity/'] }).close.length, "kr0's checkout: keep");
ok(!step(st, ed(0, { start: '999' }), W).close.length, 'a reused pid starts over');
ok(Object.keys(step(st, [], W).state).length === 0, 'closed Editors drop out of the state');
console.log(`idle-editors-check: ${n} checks pass`);
