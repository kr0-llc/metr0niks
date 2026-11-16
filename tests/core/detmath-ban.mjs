// DetMath ban (TDD-D36): the sim's math must not call the runtime's C library, which rounds differently per platform.
// In Hardlight/Sim, Hardlight/Gen and Core (tests and Core/Det/DetMath.cs aside): no System.Math trig, exp, pow or
// log, no MathF and no `using static System.Math`. Use DetMath. Comments are ignored.
// PENDING lists the call sites the migration (Batch 3, commit 2) has not moved yet, by file and count: a file over
// its count, or a file not listed, fails; the migration shrinks the list to {} and deletes it.
import { readFileSync, readdirSync, statSync } from 'node:fs';
import { join, relative } from 'node:path';

const root = 'unity/Assets';
const dirs = ['Hardlight/Sim', 'Hardlight/Gen', 'Core'];
const allowed = (p) => p === 'Core/Det/DetMath.cs' || /(^|\/)Tests\//.test(p);
const PENDING = {
  'Hardlight/Gen/CityGen.cs': 2,
  'Hardlight/Sim/PilotInput.cs': 2,
  'Hardlight/Sim/Raid.cs': 5,
  'Hardlight/Sim/RaidBoss.cs': 19,
  'Hardlight/Sim/RaidBulwark.cs': 20,
  'Hardlight/Sim/RaidCombat.cs': 8,
  'Hardlight/Sim/RaidEnemies.cs': 23,
  'Hardlight/Sim/RaidSniper.cs': 1,
  'Hardlight/Sim/RaidTick.cs': 10,
};
const BANNED = /\b(?:System\.)?Math\.(?:Sin|Cos|Tan|Asin|Acos|Atan|Atan2|Sinh|Cosh|Tanh|Exp|Pow|Log|Log2|Log10|Cbrt|FusedMultiplyAdd|IEEERemainder)\b|\bMathF\.|\busing\s+static\s+System\.Math\b/g;

const walk = (d) => readdirSync(d).flatMap((n) => { const p = join(d, n); return statSync(p).isDirectory() ? walk(p) : p.endsWith('.cs') ? [p] : []; });
const strip = (s) => s.replace(/\/\*[\s\S]*?\*\//g, (m) => m.replace(/[^\n]/g, '')).replace(/\/\/.*$/gm, '');

let bad = 0, pending = 0;
const fail = (m) => { console.error('FAIL detmath-ban: ' + m); bad++; };
const seen = {};
for (const d of dirs) for (const f of walk(join(root, d))) {
  const p = relative(root, f).split('\\').join('/');
  if (allowed(p)) continue;
  const lines = strip(readFileSync(f, 'utf8')).split('\n');
  const hits = [];
  lines.forEach((l, i) => { for (const m of l.matchAll(BANNED)) hits.push(`${i + 1}: ${m[0]}`); });
  if (!hits.length) continue;
  seen[p] = hits.length;
  const cap = PENDING[p] ?? 0;
  if (hits.length > cap) fail(`${p} has ${hits.length} banned System.Math/MathF calls (pending allows ${cap}); use DetMath:\n  ${hits.join('\n  ')}`);
  pending += Math.min(hits.length, cap);
}
for (const [p, n] of Object.entries(PENDING)) if ((seen[p] ?? 0) < n) console.log(`detmath-ban: ${p} is down to ${seen[p] ?? 0} of ${n} pending; lower PENDING in tests/core/detmath-ban.mjs`);

if (bad) process.exit(1);
console.log(`detmath ban ok: no new System.Math trig or MathF in Sim, Gen or Core; ${pending} call sites pending migration in ${Object.keys(seen).length} files`);
