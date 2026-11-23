// Pure parts of the idle Editor closer (tools/editors/idle-close.mjs, README.md): which Unity Editors count, how idle each one is,
// which to close. No processes, no Unity in here: testable.
import path from 'node:path';

export const IDLE_MINUTES = 30;   // an Editor that has used under IDLE_CPU of one core for this long is idle
export const IDLE_CPU = 0.02;     // 2% of one core averaged over the window (an idle Editor measured 0.0% on kr0-linux, 2026-11-22)
export const KEEP_FILE = 'Temp/hl-keep-open';   // <project>/Temp/hl-keep-open: never close this Editor (Temp is wiped when it closes)

// Interactive Editors from `ps -eo pid,args` text: program .../Editor/Unity with -projectPath, and no -batchmode (batch runs quit on their own).
export function listEditors(psText) {
  const out = [];
  for (const line of String(psText).split('\n')) {
    const m = line.trim().match(/^(\d+)\s+(\S*\/Editor\/Unity)(\s.*)?$/); if (!m) continue;
    const args = m[3] || ''; if (/\s-batchmode(\s|$)/i.test(args)) continue;
    const pp = args.match(/-projectpath\s+(\S+)/i); if (!pp) continue;
    out.push({ pid: Number(m[1]), project: path.resolve(pp[1]) });
  }
  return out;
}

// CPU seconds used so far from /proc/<pid>/stat text (utime + stime), and the process start tick (to tell a reused pid apart).
export function cpuFromStat(statText, hz = 100) {
  const rest = String(statText).slice(String(statText).lastIndexOf(')') + 2).split(' ');   // fields after "(comm)", starting at field 3
  return { cpu: (Number(rest[11]) + Number(rest[12])) / hz, start: rest[19] };
}

// One run. state: { [pid]: { start, project, samples: [[tSec, cpuSec], ...] } }. editors: [{ pid, project, cpu, start, keep }].
// keepProjects: paths never closed (kr0's own checkout). Returns { state, close: [{ pid, project, minutes, load }] }.
export function step(state, editors, now, { keepProjects = [], minutes = IDLE_MINUTES, maxLoad = IDLE_CPU } = {}) {
  const next = {}; const close = []; const keep = new Set(keepProjects.map(p => path.resolve(p))); const win = minutes * 60;
  for (const e of editors) {
    const old = state && state[e.pid];
    const samples = old && old.start === e.start ? old.samples.slice() : [];
    samples.push([now, e.cpu]);
    while (samples.length > 2 && now - samples[1][0] >= win) samples.shift();   // keep the newest sample at least `win` old
    next[e.pid] = { start: e.start, project: e.project, samples };
    const [t0, c0] = samples[0]; const span = now - t0;
    if (span < win || e.keep || keep.has(path.resolve(e.project))) continue;
    const load = (e.cpu - c0) / span;
    if (load < maxLoad) close.push({ pid: e.pid, project: e.project, minutes: Math.round(span / 60), load });
  }
  return { state: next, close };
}
