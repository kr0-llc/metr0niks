// DetMath ban (TDD-D36): the sim's math must not call the runtime's C library, which rounds differently per platform.
// In Hardlight/Sim, Hardlight/Gen and Core (tests and Core/Det/DetMath.cs aside): no System.Math trig, exp, pow or
// log, no MathF, no `using static System.Math` and no alias of System.Math. Use DetMath. Strings and comments are
// ignored. PENDING lists the call sites the migration (Batch 3, commit 2) has not moved yet, by file and count. It
// ratchets: a file over or under its count fails (lower the count as calls move), and so does a file not listed;
// the list may only shrink, from 90 calls in the 9 files below, and the migration empties it.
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
const PENDING_FILES_2026_11_16 = ['Hardlight/Gen/CityGen.cs', 'Hardlight/Sim/PilotInput.cs', 'Hardlight/Sim/Raid.cs', 'Hardlight/Sim/RaidBoss.cs', 'Hardlight/Sim/RaidBulwark.cs', 'Hardlight/Sim/RaidCombat.cs', 'Hardlight/Sim/RaidEnemies.cs', 'Hardlight/Sim/RaidSniper.cs', 'Hardlight/Sim/RaidTick.cs'];
const PENDING_CAP = 90;
const FNS = 'Sin|Cos|Tan|Asin|Acos|Atan|Atan2|Sinh|Cosh|Tanh|Asinh|Acosh|Atanh|Exp|Pow|Log|Log2|Log10|Cbrt|FusedMultiplyAdd|IEEERemainder|ScaleB';
const BANNED = new RegExp(`\\bMath\\s*\\.\\s*(?:${FNS})\\b|\\bMathF\\s*\\.|\\busing\\s+static\\s+(?:global::)?System\\s*\\.\\s*Math\\b|\\busing\\s+\\w+\\s*=\\s*(?:global::)?System\\s*\\.\\s*Math(?:F)?\\s*;`, 'g');

const walk = (d) => readdirSync(d).flatMap((n) => { const p = join(d, n); return statSync(p).isDirectory() ? walk(p) : p.endsWith('.cs') ? [p] : []; });
// One pass, so a // inside a string or a quote inside a comment cannot fool it: strings become "", comments go, and
// newlines are kept for line numbers. Verbatim (@"") strings and char literals included; interpolated ($"") strings stay.
const strip = (s) => s.replace(/@"(?:[^"]|"")*"|"(?:[^"\\\n]|\\.)*"|'(?:[^'\\\n]|\\.)*'|\/\*[\s\S]*?\*\/|\/\/[^\n]*/g,
  (m, at, all) => (all[at - 1] === '$' ? m                                   // interpolated: its holes are code, keep it
    : m[0] === '"' || m[0] === '@' ? '""' + m.replace(/[^\n]/g, '') : m[0] === "'" ? "' '" : m.replace(/[^\n]/g, '')));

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
for (const [p, n] of Object.entries(PENDING)) {
  if (!PENDING_FILES_2026_11_16.includes(p)) fail(`PENDING may not add ${p}: only the files pending on 2026-11-16 may be listed`);
  if ((seen[p] ?? 0) < n) fail(`${p} is down to ${seen[p] ?? 0} of ${n} pending: lower its PENDING count (drop it at 0)`);
}
const total = Object.values(PENDING).reduce((a, b) => a + b, 0);
if (total > PENDING_CAP) fail(`PENDING totals ${total}, over the cap of ${PENDING_CAP}: the list may only shrink`);

if (bad) process.exit(1);
console.log(`detmath ban ok: no new System.Math trig or MathF in Sim, Gen or Core; ${pending} call sites pending migration in ${Object.keys(seen).length} files`);
