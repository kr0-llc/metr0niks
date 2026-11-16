// Labs gate (TDD-D34): the five old labs (Metro Lab, Voxel2, FrameMech, ProtofactorMech, CircuitForms) compile only with the
// METR0NIKS_LABS define, the same way Legacy is gated by METR0NIKS_LEGACY. Every asmdef in them carries the constraint, every .cs
// sits under an asmdef (so none leaks into Assembly-CSharp), and no Hardlight or Core assembly references a lab assembly.
import { readFileSync, readdirSync, statSync, existsSync } from 'node:fs';
import { join, dirname } from 'node:path';

const root = 'unity/Assets';
const LABS = ['MetroLab', 'Voxel2', 'FrameMech', 'ProtofactorMech', 'CircuitForms'];
let bad = 0;
const fail = (m) => { console.error('FAIL ' + m); bad++; };
const norm = (p) => p.replace(/\\/g, '/');
const walk = (d) => readdirSync(d).flatMap((n) => { const p = join(d, n); return statSync(p).isDirectory() ? walk(p) : [p]; });
const json = (f) => JSON.parse(readFileSync(f, 'utf8').replace(/^﻿/, ''));

const labAsmdefs = [];
for (const lab of LABS) {
  const dir = join(root, lab);
  if (!existsSync(dir)) { fail(`${dir} is missing`); continue; }
  const files = walk(dir).map(norm);
  const defs = files.filter((f) => f.endsWith('.asmdef')).map((f) => [f, json(f)]);
  labAsmdefs.push(...defs);
  for (const [f, a] of defs) if (!(a.defineConstraints || []).includes('METR0NIKS_LABS')) fail(`${f} lacks the METR0NIKS_LABS define constraint`);
  const dirs = new Set(defs.map(([f]) => dirname(f)));
  for (const f of files.filter((p) => p.endsWith('.cs'))) {
    let d = dirname(f), ok = false;
    while (d.length >= norm(dir).length) { if (dirs.has(d)) { ok = true; break; } d = dirname(d); }
    if (!ok) fail(`${f} is under no asmdef, so it would compile into Assembly-CSharp even with the labs off`);
  }
}

const labNames = new Set(labAsmdefs.map(([, a]) => a.name));
for (const f of walk(root).map(norm).filter((p) => p.endsWith('.asmdef'))) {
  if (LABS.some((l) => f.startsWith(`${root}/${l}/`))) continue;
  const a = json(f);
  for (const r of a.references || []) if (labNames.has(r)) fail(`${f} (${a.name}) references the lab assembly ${r}`);
}
if (!readFileSync('tools/legacy.mjs', 'utf8').includes('METR0NIKS_LABS')) fail('tools/legacy.mjs has no `labs` switch for METR0NIKS_LABS');

if (bad) process.exit(1);
console.log(`labs check ok: ${labAsmdefs.length} lab assemblies gated, no stray scripts, none referenced from outside`);
