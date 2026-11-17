// DetMath ban (TDD-D36): the sim's math must not call the runtime's C library, which rounds differently per platform.
// In Hardlight/Sim, Hardlight/Gen and Core (tests and Core/Det/DetMath.cs aside): no System.Math trig, exp, pow or
// log (also the float./double./Complex. generic forms and SinCos or the estimate calls), no MathF, no `using static
// System.Math` and no alias of System.Math. Use DetMath. Strings and comments are ignored; a call split across lines
// is caught. The ban is total since the migration (Batch 3, commit 2, 2026-11-17) moved the last of the 90 call sites:
// there is no pending list, and any hit fails.
import { readFileSync, readdirSync, statSync } from 'node:fs';
import { join, relative } from 'node:path';

const root = 'unity/Assets';
const dirs = ['Hardlight/Sim', 'Hardlight/Gen', 'Core'];
const allowed = (p) => p === 'Core/Det/DetMath.cs' || /(^|\/)Tests\//.test(p);
const FNS = 'Sin|Cos|Tan|Asin|Acos|Atan|Atan2|Sinh|Cosh|Tanh|Asinh|Acosh|Atanh|Exp|Pow|Log|Log2|Log10|Cbrt|FusedMultiplyAdd|IEEERemainder|ScaleB|SinCos|SinPi|CosPi|TanPi|ReciprocalEstimate|ReciprocalSqrtEstimate|Exp2|Exp10|LogP1|ExpM1|Hypot|RootN';
const BANNED = new RegExp(`\\b(?:Math|float|double|Single|Double|Complex)\\s*\\.\\s*(?:${FNS})\\b|\\bMathF\\s*\\.|\\busing\\s+static\\s+(?:global::)?System\\s*\\.\\s*Math\\b|\\busing\\s+\\w+\\s*=\\s*(?:global::)?System\\s*\\.\\s*Math(?:F)?\\s*;`, 'g');

const walk = (d) => readdirSync(d).flatMap((n) => { const p = join(d, n); return statSync(p).isDirectory() ? walk(p) : p.endsWith('.cs') ? [p] : []; });
// One pass, so a // inside a string or a quote inside a comment cannot fool it: strings become "", comments go, and
// newlines are kept for line numbers. Verbatim (@"") strings and char literals included; interpolated ($"") strings stay.
const strip = (s) => s.replace(/@"(?:[^"]|"")*"|"(?:[^"\\\n]|\\.)*"|'(?:[^'\\\n]|\\.)*'|\/\*[\s\S]*?\*\/|\/\/[^\n]*/g,
  (m, at, all) => (all[at - 1] === '$' ? m                                   // interpolated: its holes are code, keep it
    : m[0] === '"' || m[0] === '@' ? '""' + m.replace(/[^\n]/g, '') : m[0] === "'" ? "' '" : m.replace(/[^\n]/g, '')));

let bad = 0;
const fail = (m) => { console.error('FAIL detmath-ban: ' + m); bad++; };
for (const d of dirs) for (const f of walk(join(root, d))) {
  const p = relative(root, f).split('\\').join('/');
  if (allowed(p)) continue;
  // Match the whole stripped file, so `Math` and `.Sin` split across lines are caught too; report the start line.
  const text = strip(readFileSync(f, 'utf8'));
  const hits = [];
  for (const m of text.matchAll(BANNED)) hits.push(`${text.slice(0, m.index).split('\n').length}: ${m[0].replace(/\s+/g, ' ')}`);
  if (hits.length) fail(`${p} has ${hits.length} banned System.Math/MathF calls; use DetMath:\n  ${hits.join('\n  ')}`);
}

if (bad) process.exit(1);
console.log('detmath ban ok: no System.Math trig, exp, pow or log and no MathF in Sim, Gen or Core');
