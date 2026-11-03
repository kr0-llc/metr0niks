// Legacy split (TDD-D27): everything under unity/Assets/Legacy is gated by the METR0NIKS_LEGACY define, and nothing outside
// Legacy references it. With the symbol unset the legacy code adds no compile time, no tests and nothing to a build.
import { readFileSync, readdirSync, statSync, existsSync } from 'node:fs';
import { join } from 'node:path';

const root = 'unity/Assets';
let bad = 0;
const fail = (m) => { console.error('FAIL ' + m); bad++; };
const walk = (d) => readdirSync(d).flatMap((n) => { const p = join(d, n); return statSync(p).isDirectory() ? walk(p) : [p]; });
const asmdefs = (d) => walk(d).filter((f) => f.endsWith('.asmdef')).map((f) => [f, JSON.parse(readFileSync(f, 'utf8').replace(/^﻿/, ''))]);

const legacy = asmdefs(join(root, 'Legacy'));
const legacyNames = new Set(legacy.map(([, a]) => a.name));
for (const [f, a] of legacy) if (!(a.defineConstraints || []).includes('METR0NIKS_LEGACY')) fail(`${f} lacks the METR0NIKS_LEGACY define constraint`);

for (const [f, a] of asmdefs(root)) {
  if (f.includes(join(root, 'Legacy'))) continue;
  for (const r of a.references || []) if (legacyNames.has(r)) fail(`${f} references the legacy assembly ${r}`);
  if (/^Metr0niks\.(Sim|Micro|Runtime|ArtBoards|MetroLab|CityLab|RaidLab)/.test(a.name) || /^(InkPoc|NetPoc)/.test(a.name)) fail(`${f} (${a.name}) should live under Legacy`);
}
for (const old of ['Metr0niks', 'ArtBoards', 'MetroLab', 'NetPoc', 'CityLab', 'RaidLab', 'InkPoc', '_Archive'])
  if (existsSync(join(root, old)) && walk(join(root, old)).some((f) => f.endsWith('.cs') || f.endsWith('.asmdef'))) fail(`${root}/${old} still has code outside Legacy`);
// Everything in a Resources folder ships in every build, Legacy or not: keep them small (the Tripo GLBs and breaker.glb were 64 MB each).
for (const f of walk(root)) {
  if (!/[\/]Resources[\/]/.test(f) || f.endsWith('.meta')) continue;
  if (statSync(f).size > 2 * 1024 * 1024) fail(`${f} is in a Resources folder and over 2 MB (it ships in every build)`);
}
if (!existsSync('tools/legacy.mjs')) fail('tools/legacy.mjs is missing');

if (bad) process.exit(1);
console.log(`legacy check ok: ${legacy.length} legacy assemblies gated, none referenced from outside`);
