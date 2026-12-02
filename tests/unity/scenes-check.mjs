// Scene registry guard (kr0 2026-12-02): maps are data, not scenes. Every git-tracked .unity under unity/Assets must be on
// the allowed list (design/prototypes/hardlight-tdd.md, "Scenes"); Build Settings hold exactly one enabled scene, the
// Latest Game; no Hardlight or Core assembly references Metr0niks.Sandbox. unity/Archive/ is ignored.
import { execFileSync } from 'node:child_process';
import { readFileSync } from 'node:fs';

let bad = 0;
const fail = (m) => { console.error('FAIL ' + m); bad++; };

const ALLOWED = [
  'unity/Assets/Scenes/Metr0niks - Latest Game.unity',
  'unity/Assets/Scenes/Metr0niks - Sandbox.unity',
  'unity/Assets/Scenes/Tools/*.unity',
  'unity/Assets/Scenes/HardlightLab.unity',
  'unity/Assets/Scenes/FoundryLab.unity',
  'unity/Assets/SailOut/Scenes/*.unity',
  // Transitional: old labs waiting for the move to unity/Archive/. Remove each line once its folder has moved.
  'unity/Assets/Legacy/**/*.unity',
  'unity/Assets/Voxel2/**/*.unity',
  'unity/Assets/MetroLab/**/*.unity',
  'unity/Assets/ProtofactorMech/**/*.unity',
  'unity/Assets/CircuitForms/**/*.unity',
  'unity/Assets/FrameMech/**/*.unity',
];
const rx = (g) => new RegExp('^' + g.replace(/[.+^${}()|[\]\\]/g, '\\$&').replace(/\*\*/g, '\u0000').replace(/\*/g, '[^/]*').replace(/\u0000/g, '.*') + '$');
const allowed = ALLOWED.map(rx);
const ls = (...pats) => execFileSync('git', ['ls-files', '-z', ...pats], { encoding: 'utf8' }).split('\0').filter(Boolean);

const tracked = ls('*.unity').filter((p) => p.startsWith('unity/Assets/'));
for (const s of tracked) if (!allowed.some((r) => r.test(s))) fail(`scene not on the allowed list: ${s} (add a row to hardlight-tdd.md "Scenes" and here)`);

const ebs = readFileSync('unity/ProjectSettings/EditorBuildSettings.asset', 'utf8');
const entries = [...ebs.matchAll(/- enabled: (\d)\s+path: ([^\n]*)/g)];
const scenes = entries.filter((m) => m[1] === '1').map((m) => m[2].trim());
if (scenes.length !== 1 || scenes[0] !== 'Assets/Scenes/Metr0niks - Latest Game.unity') fail(`Build Settings must hold exactly Assets/Scenes/Metr0niks - Latest Game.unity, found: ${scenes.join(' | ') || 'none'}`);
if (entries.length !== scenes.length) fail('Build Settings lists a disabled scene');

const asmdefs = ls('unity/Assets/Hardlight/*.asmdef', 'unity/Assets/Core/*.asmdef').filter((f) => f.startsWith('unity/Assets/Hardlight/') || f.startsWith('unity/Assets/Core/'));
for (const f of asmdefs) {
  const j = JSON.parse(readFileSync(f, 'utf8'));
  if ((j.references || []).includes('Metr0niks.Sandbox')) fail(`${f} references Metr0niks.Sandbox`);
}

if (bad) { console.error(`scenes-check: ${bad} problem(s)`); process.exit(1); }
console.log(`scenes-check ok: ${tracked.length} scenes, ${asmdefs.length} asmdefs checked`);
