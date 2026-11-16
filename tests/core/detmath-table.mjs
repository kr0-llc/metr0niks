// DetMath table and constants (TDD-D36). Rebuilds the Sin table and the float constants of Core/Det/DetMath.cs with
// BigInt fixed-point arithmetic (pi by Machin, sin by Taylor, both at 2^-320), rounds each to the nearest float32
// exactly, and checks the generated block in DetMath.cs bit for bit. It then runs a model of DetMath's float arithmetic
// (Math.fround after every + - * /, which equals IEEE single rounding) to check the accuracy bounds and the two pinned
// hashes in Core/Tests/DetMathTests.cs (the golden and the fingerprint). The model mirrors the C# line by line: change
// both together. `node tests/core/detmath-table.mjs --write` rewrites the block and the pinned hashes.
import { readFileSync, writeFileSync } from 'node:fs';

const SRC = 'unity/Assets/Core/Det/DetMath.cs';
const TESTS = 'unity/Assets/Core/Tests/DetMathTests.cs';
const write = process.argv.includes('--write');
let bad = 0;
const fail = (m) => { console.error('FAIL detmath: ' + m); bad++; };

// ---------- exact arithmetic ----------
const P = 320n;                        // fixed point: v / 2^P
const ONE = 1n << P;
const bitlen = (n) => (n === 0n ? 0 : n.toString(2).length);

function atanInv(n) {                  // atan(1/n) * 2^P
  const N = BigInt(n), N2 = N * N;
  let term = ONE / N, sum = 0n, k = 0n;
  while (term !== 0n) { sum += (k % 2n === 0n ? 1n : -1n) * (term / (2n * k + 1n)); term /= N2; k++; }
  return sum;
}
const PI = 16n * atanInv(5) - 4n * atanInv(239);   // error a few units of 2^-P

function sinFixed(t) {                 // Taylor, t fixed point
  const t2 = (t * t) >> P;
  let term = t, sum = t, k = 1n;
  while (term !== 0n) { term = -((term * t2) >> P) / ((2n * k) * (2n * k + 1n)); sum += term; k++; }
  return sum;
}

// Round num/den (den > 0) to the nearest float32 (ties to even). `slack` > 0 asserts the value is at least that many
// units of den/2^shift away from a tie, for inputs that are themselves approximations. Subnormals included.
function ratToF32(num, den, slack = 0n) {
  if (num === 0n) return 0;
  const neg = num < 0n; if (neg) num = -num;
  if (num * (1n << 126n) < den) {                             // below 2^-126: subnormal, m = round(value * 2^149)
    const a = num << 149n; let m = a / den; const r2 = 2n * (a - m * den);
    if (r2 > den || (r2 === den && (m & 1n) === 1n)) m++;
    return ((neg ? 1 : 0) << 31 | Number(m)) >>> 0;
  }
  let s = 24 - (bitlen(num) - bitlen(den));                  // m = floor(num * 2^s / den) in [2^23, 2^24)
  const at = (s) => (s >= 0 ? [num << BigInt(s), den] : [num, den << BigInt(-s)]);
  let [a, b] = at(s), m = a / b;
  while (m >= 1n << 24n) { s--; [a, b] = at(s); m = a / b; }
  while (m < 1n << 23n) { s++; [a, b] = at(s); m = a / b; }
  const r2 = 2n * (a - m * b);
  if (slack > 0n) { const gap = r2 > b ? r2 - b : b - r2; if (gap * (1n << 40n) < b) throw new Error('value too close to a float32 tie'); }
  if (r2 > b || (r2 === b && (m & 1n) === 1n)) m++;
  if (m === 1n << 24n) { m >>= 1n; s--; }
  const e = 23 - s;                                           // value = m * 2^(e-23)
  if (e > 127) throw new Error('outside the float32 range');
  return ((neg ? 1 : 0) << 31 | (e + 127) << 23 | Number(m - (1n << 23n))) >>> 0;
}
const fixedToF32 = (v) => ratToF32(v, ONE, 1n);
function decToF32(str) {                                      // exact: "1.25e-3" -> bits
  const m = /^(-?)(\d+)(?:\.(\d*))?(?:e([+-]?\d+))?$/i.exec(str); if (!m) throw new Error('bad literal ' + str);
  let num = BigInt(m[2] + (m[3] || '')), exp = (m[4] ? Number(m[4]) : 0) - (m[3] || '').length;
  if (m[1]) num = -num;
  return exp >= 0 ? ratToF32(num * 10n ** BigInt(exp), 1n) : ratToF32(num, 10n ** BigInt(-exp));
}
const dv = new DataView(new ArrayBuffer(4));
const bitsToF = (u) => { dv.setUint32(0, u >>> 0); return dv.getFloat32(0); };
const fToBits = (x) => { dv.setFloat32(0, x); return dv.getUint32(0); };
function f32ToFixed(u) {                                      // exact value of a float32 as fixed point (normals)
  const e = ((u >>> 23) & 255) - 127, m = BigInt((u & 0x7fffff) | 0x800000), sh = BigInt(e - 23) + P;
  const v = sh >= 0n ? m << sh : m >> -sh; if (sh < 0n && (v << -sh) !== m) throw new Error('not exact');
  return u >>> 31 ? -v : v;
}
const clearLow12 = (u) => (u & 0xfffff000) >>> 0;
const hex = (u) => '0x' + (u >>> 0).toString(16).toUpperCase().padStart(8, '0');

// Shortest decimal literal that rounds to these bits both exactly and through a double (Roslyn and older parsers agree).
function literal(u) {
  const x = bitsToF(u);
  for (let p = 6; p <= 12; p++) {
    let s = x.toPrecision(p); if (s.includes('e')) s = Number(s).toString();
    if (decToF32(s) === u && fToBits(Math.fround(Number(s))) === u) return s.replace(/^(-?\d+)$/, '$1.0') + 'f';
  }
  throw new Error('no literal for ' + hex(u));
}

// ---------- the table and constants ----------
const STEPS = 4096;
const table = [];
for (let i = 0; i <= STEPS; i++) {
  if (i % (STEPS / 2) === 0) { table.push(0); continue; }    // sin(k pi) is exactly 0
  table.push(fixedToF32(sinFixed((PI * BigInt(i)) / BigInt(STEPS / 2))));
}
const TWO_PI = 2n * PI;
const hi = clearLow12(fixedToF32(TWO_PI));
const mid = clearLow12(fixedToF32(TWO_PI - f32ToFixed(hi)));
const lo = fixedToF32(TWO_PI - f32ToFixed(hi) - f32ToFixed(mid));
// Abramowitz and Stegun 4.4.49: atan(z) = z (1 + a2 z^2 + ... + a16 z^16), 0 <= z <= 1, |error| <= 2e-8.
const AS = { A2: '-0.3333314528', A4: '0.1999355085', A6: '-0.1420889944', A8: '0.1065626393', A10: '-0.0752896400', A12: '0.0429096138', A14: '-0.0161657367', A16: '0.0028662257' };
const consts = [
  ['public', 'Pi', fixedToF32(PI), 'pi'],
  ['public', 'HalfPi', fixedToF32(PI / 2n), 'pi / 2'],
  ['public', 'TwoPi', fixedToF32(TWO_PI), '2 pi'],
  ['', 'InvTwoPi', ratToF32(ONE * ONE / TWO_PI, ONE, 1n), '1 / (2 pi)'],
  ['', 'StepsPerRad', ratToF32(BigInt(STEPS) * ONE * ONE / TWO_PI, ONE, 1n), '4096 / (2 pi)'],
  ['', 'TwoPiHi', hi, '2 pi, high part (12 low bits clear: n * TwoPiHi is exact for n < 2^12)'],
  ['', 'TwoPiMid', mid, '2 pi - TwoPiHi, high part (12 low bits clear)'],
  ['', 'TwoPiLo', lo, '2 pi - TwoPiHi - TwoPiMid'],
  ...Object.entries(AS).map(([k, v]) => ['', k, decToF32(v), `A&S 4.4.49 ${v}`]),
];
const C = Object.fromEntries(consts.map(([, n, u]) => [n, bitsToF(u)]));

const lines = ['        // <generated by tests/core/detmath-table.mjs: do not edit by hand>'];
for (const [vis, name, u, what] of consts) lines.push(`        ${vis ? vis + ' ' : ''}const float ${name} = ${literal(u)};`.padEnd(64) + ` // ${hex(u)}, ${what}`);
lines.push('', `        // sin(2 pi i / ${STEPS}), i = 0..${STEPS}, as float bits rounded to nearest from exact values.`);
lines.push(`        static readonly uint[] SinBits =`, '        {');
for (let i = 0; i < table.length; i += 8) lines.push('            ' + table.slice(i, i + 8).map(hex).join(', ') + ',');
lines.push('        };', '        // </generated>');
const block = lines.join('\n');

const src = readFileSync(SRC, 'utf8');
const re = /        \/\/ <generated by tests\/core\/detmath-table\.mjs[^\n]*\n[\s\S]*?        \/\/ <\/generated>/;
if (!re.test(src)) fail(`${SRC} has no generated block`);
else if (write) writeFileSync(SRC, src.replace(re, () => block));
else if (src.match(re)[0] !== block) fail(`${SRC}: the generated block differs from the exact rebuild (run with --write and review the diff)`);

// ---------- model of DetMath.cs (keep in step with the C#) ----------
const f = Math.fround;
const T = table.map(bitsToF);
const Floor = Math.floor;                     // (float)Math.Floor(v): exact
// Every line below is one C# statement with its (float)(...) cast; f() is that cast.
function turn(a, offset) {
  const q = f(a * C.InvTwoPi); const n = Floor(q);
  const m1 = f(n * C.TwoPiHi); let r = f(a - m1);
  const m2 = f(n * C.TwoPiMid); r = f(r - m2);
  const m3 = f(n * C.TwoPiLo); r = f(r - m3);
  const u = f(r * C.StepsPerRad); let fl = Floor(u); const fr = f(u - fl);
  if (fl > 16777216) fl = 16777216; if (fl < -16777216) fl = -16777216;
  const i = ((fl | 0) + offset) & (STEPS - 1);
  const lo = T[i], hi = T[i + 1]; const d = f(hi - lo); const p = f(fr * d); return f(lo + p);
}
function sin(x) { if (x === 0) return x; const a = x < 0 ? -x : x; if (!(a < Infinity)) return 0; const s = turn(a, 0); return x < 0 ? -s : s; }
function cos(x) { const a = x < 0 ? -x : x; if (!(a < Infinity)) return 0; return turn(a, STEPS / 4); }
function atanUnit(z) {
  const z2 = f(z * z); let p = C.A16, t;
  for (const k of ['A14', 'A12', 'A10', 'A8', 'A6', 'A4', 'A2']) { t = f(p * z2); p = f(t + C[k]); }
  t = f(p * z2); p = f(t + 1); return f(p * z);
}
function atan2(y, x) {
  if (Number.isNaN(y) || Number.isNaN(x)) return 0;
  const ay = y < 0 ? -y : y, ax = x < 0 ? -x : x, steep = ay > ax;
  const mn = steep ? ax : ay, mx = steep ? ay : ax;
  if (mx === 0) return 0;
  let z = f(mn / mx); if (!(z <= 1)) z = 1;
  let r = atanUnit(z);
  if (steep) r = f(C.HalfPi - r);
  if (x < 0) r = f(C.Pi - r);
  if (y < 0) r = -r;
  return r;
}
// The float literals the hashed sweeps use parse to the same bits exactly and through a double, so f(Number(s)) is
// what the C# compiler makes of them.
for (const s of ['0.0402123', '0.01', '0.3926991', '0.000244140625', '1.5', '1e-39', '1e-38', '0.5']) if (decToF32(s) !== fToBits(f(Number(s)))) fail(`literal ${s}f parses differently through a double`);
// StateHasher: Value ^= v; Value *= Prime (mod 2^64); F(v) hashes the float's bits.
const PRIME = 1099511628211n, M64 = (1n << 64n) - 1n;
const hasher = () => { let v = 1469598103934665603n; return { U(x) { v = ((v ^ BigInt(x)) * PRIME) & M64; }, F(x) { this.U(fToBits(x)); }, get value() { return v; } }; };

function golden() {                          // DetMathTests.Golden
  const h = hasher();
  for (let i = 0; i <= STEPS; i++) h.U(table[i]);
  const step = f(0.0402123);
  for (let k = 0; k < 10000; k++) {
    const x = f(f(k - 5000) * step);
    h.F(sin(x)); h.F(cos(x));
    const ay = f(f((k * 7919) % 10007 - 5003) * f(0.01));
    const ax = f(f((k * 104729) % 10009 - 5004) * f(0.01));
    h.F(atan2(ay, ax));
  }
  return h.value;
}
function fingerprint() {                     // DetMath.Fingerprint
  const h = hasher();
  const eighth = f(0.3926991);
  for (let k = -256; k <= 256; k++) {
    const x = f(f(k) * eighth);
    h.F(sin(x)); h.F(cos(x)); h.F(atan2(x, 1.5)); h.F(atan2(-1.5, x));
  }
  for (let k = 1; k <= 64; k++) {
    const e = f(f(k) * f(0.000244140625));
    const a = f(1 + e); const c = -f(1 + f(e + e));
    const p = f(a * a); h.F(f(p + c));
  }
  for (let k = 1; k <= 16; k++) {
    const tiny = f(f(k) * f(1e-39)); const s = f(tiny * f(0.01));
    const big = f(f(k) * f(1e-38)); const half = f(big * 0.5);
    h.F(s); h.F(half); h.F(sin(tiny)); h.F(atan2(tiny, 1));
  }
  return h.value;
}

// ---------- accuracy of the model (the C# tests assert the same bounds in Unity) ----------
let seed = 12345;
const rnd = () => { seed = (seed * 16807) % 2147483647; return (seed - 1) / 2147483646; };
let es = 0, ec = 0, ea = 0, ep = 0;
for (let k = 0; k < 400000; k++) {
  const x = f((rnd() * 2 - 1) * 64 * Math.PI);
  const s = sin(x), c = cos(x);
  es = Math.max(es, Math.abs(s - Math.sin(x))); ec = Math.max(ec, Math.abs(c - Math.cos(x)));
  ep = Math.max(ep, Math.abs(s * s + c * c - 1));
  const y = f((rnd() * 2 - 1) * 100), xx = f((rnd() * 2 - 1) * 100);
  ea = Math.max(ea, Math.abs(atan2(y, xx) - Math.atan2(y, xx)));
}
if (!(es < 2e-6 && ec < 2e-6 && ea < 2e-6 && ep < 1e-5)) fail(`model error over the bound: sin ${es} cos ${ec} atan2 ${ea} pyth ${ep}`);
if (sin(-0) !== 0 || 1 / sin(-0) !== -Infinity || cos(0) !== 1 || sin(NaN) !== 0 || atan2(0, 0) !== 0 || atan2(-0, -1) !== C.Pi) fail('model special values');

// ---------- pinned hashes in the tests ----------
const pins = { GoldenBits: golden(), FingerprintBits: fingerprint() };
let tsrc = readFileSync(TESTS, 'utf8');
for (const [name, v] of Object.entries(pins)) {
  const want = `const ulong ${name} = 0x${v.toString(16).toUpperCase().padStart(16, '0')}UL;`;
  const pin = new RegExp(`const ulong ${name} = 0x[0-9A-F]+UL;`);
  if (!pin.test(tsrc)) { fail(`${TESTS} has no ${name} pin`); continue; }
  if (write) tsrc = tsrc.replace(pin, want);
  else if (!tsrc.includes(want)) fail(`${TESTS}: ${name} is not the model's ${want}`);
}
if (write) writeFileSync(TESTS, tsrc);

if (bad) process.exit(1);
console.log(`detmath ok: ${table.length} table entries and ${consts.length} constants exact; model max error sin ${es.toExponential(2)}, cos ${ec.toExponential(2)}, atan2 ${ea.toExponential(2)}${write ? ' (written)' : ''}`);
