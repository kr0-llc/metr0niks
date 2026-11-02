// Core layering (TDD-D26): Metr0niks.Core is engine-free and references nothing; both prototype sims may reference
// Core and nothing above it; no prototype sim declares a type that Core already declares; Core stays deterministic.
import { readFileSync, readdirSync, statSync } from 'node:fs';
import { join } from 'node:path';

const root = 'unity/Assets';
let bad = 0;
const fail = (m) => { console.error('FAIL ' + m); bad++; };
const read = (p) => JSON.parse(readFileSync(join(root, p), 'utf8'));
const walk = (d) => readdirSync(d).flatMap((n) => { const p = join(d, n); return statSync(p).isDirectory() ? walk(p) : p.endsWith('.cs') ? [p] : []; });
const typesIn = (files) => {
  const found = new Map();
  for (const f of files) for (const m of readFileSync(f, 'utf8').matchAll(/^\s*(?:public |internal )?(?:static |sealed |abstract |readonly |partial )*(?:class|struct|enum|interface)\s+(\w+)/gm)) found.set(m[1], f);
  return found;
};

const core = read('Core/Metr0niks.Core.asmdef');
if (!core.noEngineReferences) fail('Metr0niks.Core must set noEngineReferences');
if ((core.references || []).length) fail(`Metr0niks.Core references ${core.references.join(', ')}`);

const sims = { 'Metr0niks.Sim': 'Legacy/Metr0niks/Sim/Metr0niks.Sim.asmdef', 'Hardlight.Sim': 'Hardlight/Sim/Hardlight.Sim.asmdef' };
for (const [name, path] of Object.entries(sims)) {
  const a = read(path);
  if (!a.noEngineReferences) fail(`${name} must set noEngineReferences`);
  if (!(a.references || []).includes('Metr0niks.Core')) continue;   // not migrated yet
  for (const r of a.references) if (!/^Metr0niks\.(Core|CityLab\.Gen|RaidLab\.Gen)$/.test(r)) fail(`${name} references ${r}`);
}

const coreFiles = walk(join(root, 'Core')).filter((f) => !f.includes('Tests'));
for (const f of coreFiles) {
  const src = readFileSync(f, 'utf8');
  if (/using\s+(UnityEngine|UnityEditor|Unity\.)/.test(src)) fail(`${f} uses an engine namespace`);
  if (/\b(System\.Random|new Random\(|DateTime\.|Environment\.TickCount|Stopwatch)/.test(src)) fail(`${f} reads a clock or a non-seeded random`);
}

const coreTypes = typesIn(coreFiles);
for (const dir of ['Legacy/Metr0niks/Sim', 'Hardlight/Sim'])
  for (const [t, f] of typesIn(walk(join(root, dir)))) if (coreTypes.has(t)) fail(`${f} declares ${t}, which Core already declares`);

// The two prototypes do not reference each other: Hardlight asmdefs never see Metr0niks.Sim/Runtime/Micro, the voxel ones never see Hardlight.*.
const asmdefs = (d) => walk0(d).map((f) => [f, JSON.parse(readFileSync(f, 'utf8').replace(/^﻿/, ''))]);
function walk0(d) { return readdirSync(d).flatMap((n) => { const p = join(d, n); return statSync(p).isDirectory() ? walk0(p) : p.endsWith('.asmdef') ? [p] : []; }); }
for (const [f, a] of asmdefs(join(root, 'Hardlight'))) for (const r of a.references || []) if (/^Metr0niks\.(Sim|Runtime|Micro)$/.test(r)) fail(`${f} references the voxel prototype (${r})`);
for (const dir of ['Legacy/Metr0niks', 'Legacy/ArtBoards']) for (const [f, a] of asmdefs(join(root, dir))) for (const r of a.references || []) if (/^Hardlight\./.test(r)) fail(`${f} references Hardlight (${r})`);

if (bad) process.exit(1);
console.log(`core layering ok: ${coreTypes.size} Core types, engine-free, no duplicates in the prototype sims`);
