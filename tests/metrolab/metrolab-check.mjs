// Metro Lab layering (TDD-D32, design/prototypes/metrolab-tdd.md section 10): the lab compiles by default, stands alone
// (references only itself and Unity packages; nothing references it), keeps nothing in Resources, has no auto-start hook,
// is not in Build Settings, and its Gen is free of UnityEngine.
import { readFileSync, readdirSync, statSync, existsSync } from 'node:fs';
import { join } from 'node:path';

const root = 'unity/Assets';
const lab = join(root, 'MetroLab');
let bad = 0;
const fail = (m) => { console.error('FAIL ' + m); bad++; };
const norm = (p) => p.replace(/\\/g, '/');
const walk = (d) => readdirSync(d).flatMap((n) => { const p = join(d, n); return statSync(p).isDirectory() ? walk(p) : [p]; });
const json = (f) => JSON.parse(readFileSync(f, 'utf8').replace(/^﻿/, ''));

if (!existsSync(lab)) { fail(`${lab} is missing`); process.exit(1); }
if (existsSync(join(root, 'Legacy', 'MetroLab'))) fail('unity/Assets/Legacy/MetroLab still exists');
if (existsSync(join(root, 'Legacy', 'Scenes', 'MetroLab.unity'))) fail('the MetroLab scene is still under Legacy/Scenes');

const files = walk(lab).map(norm);
const asmdefs = files.filter((f) => f.endsWith('.asmdef')).map((f) => [f, json(f)]);
const ownNames = new Set(asmdefs.map(([, a]) => a.name));
const allowedRefs = /^(Unity\.InputSystem|Unity\.RenderPipelines\.(Core|Universal)\.Runtime|UnityEngine\.TestRunner|UnityEditor\.TestRunner)$/;
for (const n of ['Gen', 'Rendering', 'Runtime', 'Tests', 'PlayTests']) if (!ownNames.has(`Metr0niks.MetroLab.${n}`)) fail(`assembly Metr0niks.MetroLab.${n} is missing`);
for (const [f, a] of asmdefs) {
  const dc = a.defineConstraints || [];
  const isTest = /\.(Tests|PlayTests)$/.test(a.name);
  if (isTest ? dc.length !== 1 || dc[0] !== 'UNITY_INCLUDE_TESTS' : dc.length) fail(`${f} has define constraints [${dc.join(', ')}]; runtime assemblies take none and test assemblies only UNITY_INCLUDE_TESTS`);
  if (!isTest && (a.includePlatforms || []).length) fail(`${f} sets includePlatforms [${a.includePlatforms.join(', ')}]; a runtime assembly compiles for every platform`);
  if (a.autoReferenced !== false) fail(`${f} must set autoReferenced false`);
  for (const r of a.references || []) if (!ownNames.has(r) && !allowedRefs.test(r)) fail(`${f} references ${r}`);
  if (a.name === 'Metr0niks.MetroLab.Gen' && !a.noEngineReferences) fail(`${f} must set noEngineReferences`);
}

// Nothing outside the lab references a lab assembly.
for (const f of walk(root).map(norm).filter((p) => p.endsWith('.asmdef') && !p.startsWith(norm(lab) + '/')))
  for (const r of json(f).references || []) if (ownNames.has(r)) fail(`${f} references the Metro Lab assembly ${r}`);

const cs = files.filter((f) => f.endsWith('.cs'));
for (const f of cs) {
  const src = readFileSync(f, 'utf8');
  if (/\b(CityLab|RaidLab|InkPoc)\b/.test(src.replace(/\/\/.*$/gm, ''))) fail(`${f} names CityLab, RaidLab or InkPoc in code`);
  if (/RuntimeInitializeOnLoadMethod|AlwaysLinkAssembly/.test(src)) fail(`${f} runs at load or is always linked`);
  if (f.includes('/Gen/') && /using\s+UnityEngine|UnityEngine\./.test(src)) fail(`${f} uses UnityEngine inside Gen`);
}
if (files.some((f) => /\/Resources\//.test(f))) fail('Metro Lab has a Resources folder');

// The scene: no GUID that resolves under Legacy; not in Build Settings.
const scene = join(lab, 'Scenes', 'MetroLab.unity');
if (!existsSync(scene)) fail(`${scene} is missing`);
else {
  const legacyGuids = new Set();
  for (const f of walk(join(root, 'Legacy')).map(norm).filter((p) => p.endsWith('.meta'))) {
    const m = /^guid:\s*([0-9a-f]{32})/m.exec(readFileSync(f, 'utf8'));
    if (m) legacyGuids.add(m[1]);
  }
  for (const m of readFileSync(scene, 'utf8').matchAll(/guid:\s*([0-9a-f]{32})/g)) if (legacyGuids.has(m[1])) fail(`the scene references a Legacy asset (${m[1]})`);
  // The scene must resolve its runner script: the GUID in MetroLabRunner.cs.meta has to be in the scene as a script reference.
  const runnerMeta = join(lab, 'Runtime', 'MetroLabRunner.cs.meta');
  if (!existsSync(runnerMeta)) fail(`${runnerMeta} is missing`);
  else {
    const g = /^guid:\s*([0-9a-f]{32})/m.exec(readFileSync(runnerMeta, 'utf8'));
    if (!g) fail(`${runnerMeta} has no guid`);
    else if (!readFileSync(scene, 'utf8').includes(`m_Script: {fileID: 11500000, guid: ${g[1]}, type: 3}`)) fail(`the scene does not reference MetroLabRunner (${g[1]}): it would load with no runner`);
  }
}
const ebs = 'unity/ProjectSettings/EditorBuildSettings.asset';
if (existsSync(ebs) && /MetroLab/.test(readFileSync(ebs, 'utf8'))) fail('the MetroLab scene is in Build Settings');

if (bad) process.exit(1);
console.log(`metrolab layering ok: ${ownNames.size} assemblies, ${cs.length} scripts, no Legacy reference, Gen engine-free`);
