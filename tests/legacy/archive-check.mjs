// Archive layout (kr0 2026-12-02: fewer things imported, faster Editor): the old labs and the legacy voxel game live in
// unity/Archive, outside Assets, so Unity does not import them. They stay in git; no live assembly may reference them.
import { readFileSync, readdirSync, statSync, existsSync } from 'node:fs';
import { join } from 'node:path';

const archived = ['Legacy', 'Voxel2', 'MetroLab', 'ProtofactorMech', 'CircuitForms', 'TutorialInfo', 'FrameMech'];
let bad = 0;
const fail = (m) => { console.error('FAIL ' + m); bad++; };
const walk = (d) => readdirSync(d).flatMap((n) => { const p = join(d, n); return statSync(p).isDirectory() ? walk(p) : [p]; });
const asmdefs = (d) => walk(d).filter((f) => f.endsWith('.asmdef')).map((f) => [f, JSON.parse(readFileSync(f, 'utf8').replace(/^﻿/, ''))]);

for (const a of archived) {
  if (!existsSync(join('unity/Archive', a))) fail(`unity/Archive/${a} is missing`);
  if (existsSync(join('unity/Assets', a))) fail(`unity/Assets/${a} is back in Assets; the archive is outside Assets on purpose`);
}
const names = new Set(asmdefs('unity/Archive').map(([, d]) => d.name));
for (const [f, d] of asmdefs('unity/Assets')) for (const r of d.references || []) if (names.has(r)) fail(`${f} references the archived assembly ${r}`);

if (bad) process.exit(1);
console.log(`archive check ok: ${archived.length} folders archived, ${names.size} archived assemblies, none referenced from Assets`);
