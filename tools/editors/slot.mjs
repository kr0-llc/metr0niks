#!/usr/bin/env node
// Editor cap gate (README.md, "Cap and sentinel"). Run it before you start any Unity Editor (`unity open`, a batchmode run, a build):
//   npm run editor:slot              waits until fewer than the cap are open or starting and enough memory is free, reserves a slot, exits 0
//   npm run editor:slot -- status    prints the count, the cap and free memory (exit 0 if a slot is free now, 1 if not)
//   --timeout <min>                  give up after this many minutes (default 60; exit 3)
//   --project <unity dir>            also move that project's Temp/__Backupscenes aside (if no Editor has it open), so the
//                                    Editor does not stop on "Scene Backup Detected" with nobody there to answer
// Env: HL_EDITOR_CAP (6), HL_EDITOR_START_FREE_GB (12).
import { slot } from './cap-lib.mjs';
import fs from 'node:fs'; import os from 'node:os'; import path from 'node:path';
import { editors, mem, limits, disk } from './probe.mjs';
import { mainCheckout } from './probe.mjs';
import { resolve as resolvePath } from 'node:path';
const isKr0 = (p) => !!p && resolvePath(p) === resolvePath(process.env.HL_KR0_PROJECT || mainCheckout());
import { reserve } from './reserve.mjs';

const argv = process.argv.slice(2);
const ti = argv.indexOf('--timeout'); const timeoutMin = ti >= 0 ? Number(argv[ti + 1]) : 60;
const check = () => { const eds = editors(); const L = limits(); return { eds, r: slot(eds, mem().availGB, { ...L, isKr0, diskGB: disk() }), L }; };

if (argv[0] === 'status') {
  const { eds, r, L } = check();
  console.log(`${r.ok ? 'free' : 'full'}: ${r.reason}`);
  for (const e of eds) console.log(`  ${e.batch ? 'batch' : 'edit '} pid ${e.pid}  ${Math.round(e.ageSec / 60)} min  ${e.project}`);
  console.log(`cap ${L.cap} Editors (utest runners at most ${L.utestMax}); a new one needs ${L.startFreeGB} GB free`);
  process.exit(r.ok ? 0 : 1);
}
const pi = argv.indexOf('--project');
if (pi >= 0) {
  const u = path.resolve(argv[pi + 1]); const b = path.join(u, 'Temp/__Backupscenes');
  if (fs.existsSync(b) && !editors().some(e => e.project === u)) {
    const to = path.join(os.homedir(), '.local/share/metr0niks-editors/scene-backups', `${u.replace(/^\/+/, '').replace(/[^A-Za-z0-9._-]+/g, '_')}-${new Date().toISOString().replace(/[:.]/g, '-')}`);
    fs.mkdirSync(path.dirname(to), { recursive: true }); fs.renameSync(b, to); console.log(`moved scene backups to ${to}`);
  }
}
// Take a reservation under the machine-wide lock (reserve.mjs), so two starts checking at once cannot both pass. It counts as an open
// Editor until this project's Editor shows up in ps (or for 3 minutes), so open the Editor right after this exits.
const project = pi >= 0 ? path.resolve(argv[pi + 1]) : process.cwd();
const r = await reserve(project, {}, timeoutMin, (why) => console.log(`waiting for an Editor slot: ${why}`));
if (r.ok) { console.log(`editor slot reserved for ${project} (3 min to start it): ${r.reason}`); process.exit(0); }
console.error(`no Editor slot in ${timeoutMin} min: ${r.reason}`); process.exit(3);
