#!/usr/bin/env node
// Editor cap gate (README.md, "Cap and sentinel"). Run it before you start any Unity Editor (`unity open`, a batchmode run, a build):
//   npm run editor:slot              waits until fewer than the cap are open and enough memory is free, then exits 0
//   npm run editor:slot -- status    prints the count, the cap and free memory (exit 0 if a slot is free now, 1 if not)
//   --timeout <min>                  give up after this many minutes (default 60; exit 3)
//   --project <unity dir>            also move that project's Temp/__Backupscenes aside (if no Editor has it open), so the
//                                    Editor does not stop on "Scene Backup Detected" with nobody there to answer
// Env: HL_EDITOR_CAP (6), HL_EDITOR_START_FREE_GB (12).
import { slot } from './cap-lib.mjs';
import fs from 'node:fs'; import os from 'node:os'; import path from 'node:path';
import { editors, mem, limits, sleep } from './probe.mjs';

const argv = process.argv.slice(2);
const ti = argv.indexOf('--timeout'); const timeoutMin = ti >= 0 ? Number(argv[ti + 1]) : 60;
const check = () => { const eds = editors(); const L = limits(); return { eds, r: slot(eds, mem().availGB, L), L }; };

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
const until = Date.now() + timeoutMin * 60000; let said = '';
for (;;) {
  const { r } = check();
  if (r.ok) { console.log(`editor slot free: ${r.reason}`); process.exit(0); }
  if (Date.now() > until) { console.error(`no Editor slot in ${timeoutMin} min: ${r.reason}`); process.exit(3); }
  if (r.reason !== said) { console.log(`waiting for an Editor slot: ${r.reason}`); said = r.reason; }
  await sleep(15000);
}
