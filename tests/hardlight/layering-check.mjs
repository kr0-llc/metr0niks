// Hardlight layering (multiplayer plan section 6): the rules in Hardlight.Sim know nothing of the network or the views.
// Hardlight.Sim may not reference Hardlight.Net, Hardlight.Runtime or any Unity.* assembly, and must stay engine-free;
// Hardlight.Net may not reference Hardlight.Runtime (the runner talks to it through INetFeed, never the other way round).
import { readFileSync, readdirSync, statSync } from 'node:fs';
import { join } from 'node:path';

const root = 'unity/Assets/Hardlight';
const read = (p) => JSON.parse(readFileSync(join(root, p), 'utf8'));
let bad = 0;
const files = (d, ext) => readdirSync(d).flatMap((n) => { const p = join(d, n); return statSync(p).isDirectory() ? files(p, ext) : p.endsWith(ext) ? [p] : []; });
const asmdefs = (d) => files(d, '.asmdef').map((f) => [f, JSON.parse(readFileSync(f, 'utf8').replace(/^﻿/, ''))]);
const fail = (m) => { console.error('FAIL ' + m); bad++; };

const sim = read('Sim/Hardlight.Sim.asmdef');
if (!sim.noEngineReferences) fail('Hardlight.Sim must set noEngineReferences');
for (const r of sim.references || []) if (/^Hardlight\.(Net|Runtime)/.test(r) || /^Unity/.test(r) || /^InkPoc/.test(r)) fail(`Hardlight.Sim references ${r}`);

const net = read('Net/Hardlight.Net.asmdef');
for (const r of net.references || []) if (/^Hardlight\.Runtime/.test(r) || /^InkPoc/.test(r)) fail(`Hardlight.Net references ${r}`);
if (!(net.references || []).includes('Hardlight.Sim')) fail('Hardlight.Net should reference Hardlight.Sim');

// Hardlight owns its generator and ink kit: Gen is engine-free and references nothing; Ink references only Unity packages;
// every Hardlight assembly references only Core, Hardlight.* and Unity packages (nothing from the Legacy split or the old labs).
const gen = read('Gen/Hardlight.Gen.asmdef');
if (!gen.noEngineReferences) fail('Hardlight.Gen must set noEngineReferences');
if ((gen.references || []).length) fail(`Hardlight.Gen references ${gen.references.join(', ')}`);
for (const r of read('Ink/Hardlight.Ink.asmdef').references || []) if (!/^(Unity|UnityEngine)/.test(r)) fail(`Hardlight.Ink references ${r}`);
for (const [f, a] of asmdefs(root)) for (const r of a.references || [])
  if (!/^(Metr0niks\.(Core|Feedback)$|Hardlight\.|Unity|UnityEngine|UnityEditor)/.test(r)) fail(`${f} references ${r}`);
// The shared feedback widget (unity/Assets/Feedback) is used by every scene, so it references only Unity packages (never a game).
for (const r of JSON.parse(readFileSync('unity/Assets/Feedback/Runtime/Metr0niks.Feedback.asmdef', 'utf8')).references || [])
  if (!/^(Unity|UnityEngine)/.test(r)) fail(`Metr0niks.Feedback references ${r}`);

const walk = (d) => readdirSync(d).flatMap((n) => { const p = join(d, n); return statSync(p).isDirectory() ? walk(p) : p.endsWith('.cs') ? [p] : []; });
for (const f of walk(join(root, 'Gen'))) if (/using\s+(UnityEngine|UnityEditor|Unity\.)/.test(readFileSync(f, 'utf8'))) fail(`${f} uses an engine namespace`);
for (const f of walk(join(root, 'Sim'))) if (/using\s+(UnityEngine|Unity\.Netcode|Hardlight\.Netplay)/.test(readFileSync(f, 'utf8'))) fail(`${f} uses an engine or net namespace`);

if (bad) process.exit(1);
console.log('hardlight layering ok: Sim and Gen have no engine, net or view references; assemblies reference only Core, Feedback, Hardlight.* and Unity');
