// Metro Lab layering (TDD-D32, design/prototypes/metrolab-tdd.md section 10): the lab is gated by METR0NIKS_LABS (TDD-D34; it compiled by default under D32), stands alone
// (references only itself, Unity packages and the shared feedback modal Metr0niks.Feedback (kr0 2026-12-01); nothing references it), keeps nothing in Resources, has no auto-start hook,
// is not in Build Settings, and its Gen is free of UnityEngine. TDD-D33 (Slice 2): one exception, the Levels assembly (and
// its PlayMode test assembly) may reference Hardlight and Core; Gen, Rendering and Runtime stay Hardlight-free.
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
const allowedRefs = /^(Metr0niks\.Feedback|Unity\.InputSystem|Unity\.RenderPipelines\.(Core|Universal)\.Runtime|UnityEngine\.TestRunner|UnityEditor\.TestRunner)$/;
// TDD-D33: only these may reference Hardlight and Core (the Levels assembly, and the PlayMode tests that look inside the Hardlight runner).
const hardlightRefs = /^(Hardlight\.(Runtime|Sim|Gen|Net|Ink)|Metr0niks\.Core|UnityEngine\.UI)$/;
const mayRefHardlight = new Set(['Metr0niks.MetroLab.Levels', 'Metr0niks.MetroLab.Levels.PlayTests']);
for (const n of ['Gen', 'Rendering', 'Runtime', 'Levels', 'Levels.Editor', 'Tests', 'PlayTests', 'Levels.PlayTests']) if (!ownNames.has(`Metr0niks.MetroLab.${n}`)) fail(`assembly Metr0niks.MetroLab.${n} is missing`);
for (const [f, a] of asmdefs) {
  const dc = a.defineConstraints || [];
  const isTest = /\.(Tests|PlayTests)$/.test(a.name);
  const isEditor = /\.Editor$/.test(a.name);
  if (dc.join() !== (isTest ? 'UNITY_INCLUDE_TESTS,METR0NIKS_LABS' : 'METR0NIKS_LABS')) fail(`${f} has define constraints [${dc.join(', ')}]; runtime assemblies take only METR0NIKS_LABS and test assemblies UNITY_INCLUDE_TESTS and METR0NIKS_LABS (TDD-D34)`);
  if (isEditor ? (a.includePlatforms || []).join() !== 'Editor' : !isTest && (a.includePlatforms || []).length) fail(`${f} sets includePlatforms [${(a.includePlatforms || []).join(', ')}]; a runtime assembly compiles for every platform and an Editor assembly for Editor only`);
  if (a.autoReferenced !== false) fail(`${f} must set autoReferenced false`);
  for (const r of a.references || []) {
    if (hardlightRefs.test(r)) { if (!mayRefHardlight.has(a.name)) fail(`${f} references ${r}; only Metr0niks.MetroLab.Levels (and its PlayMode tests) may reference Hardlight or Core (TDD-D33)`); }
    else if (!ownNames.has(r) && !allowedRefs.test(r)) fail(`${f} references ${r}`);
  }
  if (a.name === 'Metr0niks.MetroLab.Gen' && !a.noEngineReferences) fail(`${f} must set noEngineReferences`);
}
// Levels is the only runtime assembly that sees Hardlight, and no lab code but its own folder and its PlayMode tests names it.
const lvl = asmdefs.find(([, a]) => a.name === 'Metr0niks.MetroLab.Levels');
if (lvl) for (const need of ['Hardlight.Runtime', 'Hardlight.Gen', 'Metr0niks.Core']) if (!(lvl[1].references || []).includes(need)) fail(`${lvl[0]} must reference ${need}`);
const levelsDir = norm(join(lab, 'Levels')) + '/', levelPlay = norm(join(lab, 'Tests', 'PlayMode', 'Levels')) + '/';

// Nothing outside the lab references a lab assembly.
for (const f of walk(root).map(norm).filter((p) => p.endsWith('.asmdef') && !p.startsWith(norm(lab) + '/')))
  for (const r of json(f).references || []) if (ownNames.has(r)) fail(`${f} references the Metro Lab assembly ${r}`);

const cs = files.filter((f) => f.endsWith('.cs'));
for (const f of cs) {
  const src = readFileSync(f, 'utf8');
  if (/\b(CityLab|RaidLab|InkPoc)\b/.test(src.replace(/\/\/.*$/gm, ''))) fail(`${f} names CityLab, RaidLab or InkPoc in code`);
  if (/RuntimeInitializeOnLoadMethod|AlwaysLinkAssembly/.test(src)) fail(`${f} runs at load or is always linked`);
  if (f.includes('/Gen/') && /using\s+UnityEngine|UnityEngine\./.test(src)) fail(`${f} uses UnityEngine inside Gen`);
  if (!f.startsWith(levelsDir) && !f.startsWith(levelPlay) && /^\s*(using\s+(Hardlight|Metr0niks\.Core)\b|using\s+\w+\s*=\s*Hardlight)/m.test(src.replace(/\/\/.*$/gm, ''))) fail(`${f} uses Hardlight or Core outside the Levels assembly`);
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
  // The scene must resolve its host script: the GUID in MetroLevelHost.cs.meta has to be in the scene as a script reference (Slice 2:
  // the scene holds the level host, not a runner; the city runner is made under it when the city loads).
  const sceneText = readFileSync(scene, 'utf8');
  const scriptGuid = (rel) => { const m = join(lab, rel); if (!existsSync(m)) { fail(`${m} is missing`); return null; } const g = /^guid:\s*([0-9a-f]{32})/m.exec(readFileSync(m, 'utf8')); if (!g) fail(`${m} has no guid`); return g && g[1]; };
  const host = scriptGuid('Levels/MetroLevelHost.cs.meta');
  if (host && !sceneText.includes(`m_Script: {fileID: 11500000, guid: ${host}, type: 3}`)) fail(`the scene does not reference MetroLevelHost (${host}): it would load with no level`);
  const runner = scriptGuid('Runtime/MetroLabRunner.cs.meta');
  if (runner && sceneText.includes(`guid: ${runner}`)) fail('the scene holds a MetroLabRunner: it would plan a city before a level is picked');
}

// A Metro Lab prefab references only the two committed FrameMech materials (and Unity built-ins). Not "any GUID with a .meta on disk":
// on a PC with the paid FRAME pack installed every pack asset has one, so a re-bake that picked up pack art would pass there.
{
  const allowed = new Set();
  for (const m of ['FmFloor.mat.meta', 'FmBlock.mat.meta']) {
    const f = join(root, 'FrameMech', m);
    const g = existsSync(f) && /^guid: *([0-9a-f]{32})/m.exec(readFileSync(f, 'utf8'));
    if (!g) fail(`unity/Assets/FrameMech/${m} is missing: the sandbox prefab needs it`); else allowed.add(g[1]);
  }
  const prefabs = files.filter((f) => f.endsWith('.prefab'));
  if (!prefabs.some((f) => f.endsWith('/FrameSandbox.prefab'))) fail('Levels/FrameSandbox.prefab is missing (Metr0niks > MetroLab > Bake Frame Sandbox)');
  for (const f of prefabs) {
    const text = readFileSync(f, 'utf8');
    for (const m of text.matchAll(/guid: *([0-9a-f]{32})/g)) if (!m[1].startsWith('0000000000000000') && !allowed.has(m[1])) fail(`${f} references ${m[1]}, which is not FmFloor.mat, FmBlock.mat or a built-in`);
    if (/m_Script:/.test(text)) fail(`${f} carries a script; the sandbox must load without any FrameMech component`);
  }
}
// Showcase Street (Slice 3): the hand-written manifest (Gen/Showcase/ShowcaseManifest.cs) is tied to design/city-planning.md section 4. Every row of the
// doc's table must be in the manifest, with every spec id it names, every canon image on disk, and the same status words ("canon name" or "proposed").
{
  const manifest = join(lab, 'Gen', 'Showcase', 'ShowcaseManifest.cs');
  const doc = 'design/city-planning.md';
  if (!existsSync(manifest)) fail(`${manifest} is missing`);
  else if (!existsSync(doc)) fail(`${doc} is missing`);
  else {
    const src = readFileSync(manifest, 'utf8');
    const lines = new Map();
    for (const m of src.matchAll(/^\s*R\((\d+), "([^"]+)",.*$/gm)) lines.set(Number(m[1]), m[0]);
    const sec = readFileSync(doc, 'utf8').split(/^## 4\./m)[1]?.split(/^## 5\./m)[0] ?? '';
    const rows = sec.split(String.fromCharCode(10)).filter((l) => /^\| \d+ \|/.test(l));
    const canonDir = 'art/levels/megacity/canon';
    if (rows.length !== 26) fail(`${doc} section 4 has ${rows.length} table rows, not 26`);
    if (lines.size !== 26) fail(`the manifest has ${lines.size} rows, not 26`);
    for (const row of rows) {
      const cells = row.split('|').map((c) => c.trim());
      const n = Number(cells[1]); const line = lines.get(n);
      if (!line) { fail(`manifest row ${n} (${cells[2]}) is missing`); continue; }
      const specCell = cells[6] ?? '';
      for (const id of specCell.match(/\b\d{3}\b/g) ?? []) {
        if (!new RegExp(`"${id}"`).test(line)) fail(`manifest row ${n} lacks spec ${id}`);
        if (!readdirSync('art/specs').some((f) => f.startsWith(`ASSET-${id}`))) fail(`row ${n}: art/specs/ASSET-${id}*.md does not exist`);
      }
      for (const m of specCell.matchAll(/`([a-z0-9-]+(?:\.jpg)?)`/g)) {
        const name = m[1].endsWith('.jpg') ? m[1] : `${m[1]}-v1.jpg`;
        if (!line.includes(`"${name}"`)) fail(`manifest row ${n} lacks canon image ${name}`);
        if (!existsSync(join(canonDir, name))) fail(`row ${n}: ${canonDir}/${name} does not exist`);
      }
      for (const m of line.matchAll(/"([a-z0-9-]+-v\d+\.jpg)"/g)) if (!existsSync(join(canonDir, m[1]))) fail(`manifest row ${n}: canon image ${m[1]} is not on disk`);
      if (/No canon art|No canon sheet/.test(specCell) && /"\w[\w-]*-v\d+\.jpg"/.test(line)) fail(`manifest row ${n} names a canon image the doc says does not exist`);
      if (!/"(proposed|canon name)"/.test(line)) fail(`manifest row ${n} has no status`);
      // the stage digit and the first x range of the doc's slot cell must be the manifest's
      const slotCell = cells[3] ?? '';
      const stage = /\((\d)/.exec(slotCell)?.[1];
      const lineStage = /^\s*R\(\d+, "[^"]+", "[^"]+", (\d),/.exec(line)?.[1];
      if (stage && stage !== lineStage) fail(`manifest row ${n} is stage ${lineStage}, the doc says ${stage}`);
      const xr = /\b(\d+)-(\d+)\b/.exec(slotCell);
      if (xr && !new RegExp(String.raw`S\((?:G|D)\(${xr[1]}, -?\d+, ${xr[2]},`).test(line)) fail(`manifest row ${n}: the first slot is not x ${xr[1]} to ${xr[2]}, as the doc says`);
      const canonName = /"canon name"/.test(line);
      if (canonName && !/`place\.[a-z-]+`/.test(cells[2])) fail(`manifest row ${n} says "canon name" but the doc names no lore id`);
      if (/`place\.[a-z-]+`/.test(cells[2]) && !/"canon name"/.test(line)) fail(`manifest row ${n}: a name with a lore id is a canon name`);
    }
  }
}
const ebs = 'unity/ProjectSettings/EditorBuildSettings.asset';
if (existsSync(ebs) && /MetroLab/.test(readFileSync(ebs, 'utf8'))) fail('the MetroLab scene is in Build Settings');

if (bad) process.exit(1);
console.log(`metrolab layering ok: ${ownNames.size} assemblies, ${cs.length} scripts, no Legacy reference, Gen engine-free`);
