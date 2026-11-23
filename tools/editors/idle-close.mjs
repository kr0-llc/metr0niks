// Closes Unity Editors that sat idle (see README.md). Run by metr0niks-idle-editors.timer every 5 minutes, or by hand:
//   node tools/editors/idle-close.mjs [--dry-run]
// Env: HL_IDLE_MINUTES (30), HL_IDLE_CPU (0.02 = 2% of a core), HL_IDLE_KEEP (colon-separated projects never closed;
// default kr0's checkout ~/Developer/Metr0niks/unity), HL_IDLE_DIR (state and log, ~/.local/share/metr0niks-editors).
import fs from 'node:fs'; import os from 'node:os'; import path from 'node:path'; import { execFileSync } from 'node:child_process';
import { listEditors, cpuFromStat, step, IDLE_MINUTES, IDLE_CPU, KEEP_FILE } from './idle-lib.mjs';

const dry = process.argv.includes('--dry-run');
const dir = process.env.HL_IDLE_DIR || path.join(os.homedir(), '.local/share/metr0niks-editors'); fs.mkdirSync(dir, { recursive: true });
const stateFile = path.join(dir, 'state.json'); const log = s => { fs.appendFileSync(path.join(dir, 'idle.log'), `${new Date().toISOString()} ${s}\n`); console.log(s); };
const keepProjects = (process.env.HL_IDLE_KEEP || path.join(os.homedir(), 'Developer/Metr0niks/unity')).split(':').filter(Boolean);
const hz = Number(execFileSync('getconf', ['CLK_TCK'], { encoding: 'utf8' })) || 100;
const editors = [];
for (const e of listEditors(execFileSync('ps', ['-eo', 'pid,args'], { encoding: 'utf8', maxBuffer: 1 << 28 }))) {
  try { editors.push({ ...e, ...cpuFromStat(fs.readFileSync(`/proc/${e.pid}/stat`, 'utf8'), hz), keep: fs.existsSync(path.join(e.project, KEEP_FILE)) }); } catch {}
}
let state = {}; try { state = JSON.parse(fs.readFileSync(stateFile, 'utf8')); } catch {}
const r = step(state, editors, Date.now() / 1000, { keepProjects, minutes: Number(process.env.HL_IDLE_MINUTES) || IDLE_MINUTES, maxLoad: Number(process.env.HL_IDLE_CPU) || IDLE_CPU });
fs.writeFileSync(stateFile, JSON.stringify(r.state, null, 1));
for (const c of r.close) {
  const what = `${c.project} (pid ${c.pid}, ${(c.load * 100).toFixed(1)}% CPU over ${c.minutes} min)`;
  if (dry) { log(`would close idle ${what}`); continue; }
  try { execFileSync('unity', ['close', c.project, '--timeout', '60', '--force', '--no-banner', '--non-interactive'], { stdio: 'pipe', timeout: 120000 }); log(`closed idle ${what}`); }
  catch (err) { log(`could not close ${what}: ${String(err.stderr || err.message).trim().split('\n').pop()}`); }
}
if (!r.close.length) console.log(`${editors.length} Editors watched, none idle ${Number(process.env.HL_IDLE_MINUTES) || IDLE_MINUTES} min`);
