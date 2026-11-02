// Hardlight layering (multiplayer plan section 6): the rules in Hardlight.Sim know nothing of the network or the views.
// Hardlight.Sim may not reference Hardlight.Net, Hardlight.Runtime or any Unity.* assembly, and must stay engine-free;
// Hardlight.Net may not reference Hardlight.Runtime (the runner talks to it through INetFeed, never the other way round).
import { readFileSync, readdirSync, statSync } from 'node:fs';
import { join } from 'node:path';

const root = 'unity/Assets/Hardlight';
const read = (p) => JSON.parse(readFileSync(join(root, p), 'utf8'));
let bad = 0;
const fail = (m) => { console.error('FAIL ' + m); bad++; };

const sim = read('Sim/Hardlight.Sim.asmdef');
if (!sim.noEngineReferences) fail('Hardlight.Sim must set noEngineReferences');
for (const r of sim.references || []) if (/^Hardlight\.(Net|Runtime)/.test(r) || /^Unity/.test(r) || /^InkPoc/.test(r)) fail(`Hardlight.Sim references ${r}`);

const net = read('Net/Hardlight.Net.asmdef');
for (const r of net.references || []) if (/^Hardlight\.Runtime/.test(r) || /^InkPoc/.test(r)) fail(`Hardlight.Net references ${r}`);
if (!(net.references || []).includes('Hardlight.Sim')) fail('Hardlight.Net should reference Hardlight.Sim');

const walk = (d) => readdirSync(d).flatMap((n) => { const p = join(d, n); return statSync(p).isDirectory() ? walk(p) : p.endsWith('.cs') ? [p] : []; });
for (const f of walk(join(root, 'Sim'))) if (/using\s+(UnityEngine|Unity\.Netcode|Hardlight\.Netplay)/.test(readFileSync(f, 'utf8'))) fail(`${f} uses an engine or net namespace`);

if (bad) process.exit(1);
console.log('hardlight layering ok: Sim has no engine, net or view references');
