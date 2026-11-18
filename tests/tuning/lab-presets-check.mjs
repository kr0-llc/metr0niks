// tuning-runs/lab-presets.jsonl: every line is a Lab preset saved as a sweep row (TDD-D48, Lab redesign L4).
// Fields: date, label, persona, source, build, profile, level, rulesHash, tune {key: number}, defaults {key: number} (same keys), note.
import fs from 'node:fs';
const KEY = /^[A-Za-z][A-Za-z0-9]*(\.[A-Za-z0-9]+)?$/;   // a RulesProfile or HlMoveTune field, or WaveN.Drones

// The problems of one row (empty = fine).
export function problems(r) {
  const p = [];
  if (!r || typeof r !== 'object' || Array.isArray(r)) return ['not an object'];
  if (!/^\d{4}-\d{2}-\d{2}$/.test(r.date)) p.push('date');
  for (const f of ['label', 'build', 'note']) if (typeof r[f] !== 'string') p.push(f);
  if (typeof r.label === 'string' && !r.label.length) p.push('label empty');
  if (r.persona !== 'kr0-hand' || r.source !== 'lab') p.push('persona/source');
  if (!['arena', 'undercity'].includes(r.profile)) p.push('profile');
  if (!Number.isInteger(r.level) || r.level < 1) p.push('level');
  if (!/^[0-9a-f]{16}$/.test(r.rulesHash)) p.push('rulesHash');
  for (const f of ['tune', 'defaults']) if (!r[f] || typeof r[f] !== 'object' || Array.isArray(r[f])) p.push(f);
  if (p.length) return p;
  const tk = Object.keys(r.tune).sort(), dk = Object.keys(r.defaults).sort();
  if (JSON.stringify(tk) !== JSON.stringify(dk)) p.push('tune and defaults name different sliders');
  for (const k of tk) {
    if (!KEY.test(k)) p.push('key ' + k);
    if (!Number.isFinite(r.tune[k]) || !Number.isFinite(r.defaults[k])) p.push(k + ' not a number');
    else if (r.tune[k] === r.defaults[k]) p.push(k + ' equals its default');
  }
  return p;
}

const good = { date: '2026-11-18', label: 'x', persona: 'kr0-hand', source: 'lab', build: 'b', profile: 'arena', level: 1, rulesHash: '0123456789abcdef', tune: { RingGood: 0.5, 'Wave1.Drones': 4 }, defaults: { RingGood: 0.31, 'Wave1.Drones': 6 }, note: '' };
let n = 0; const ok = (c, m) => { if (!c) throw new Error('lab-presets-check: ' + m); n++; };
ok(problems(good).length === 0, 'the checker rejects a good row: ' + problems(good));
ok(problems({ ...good, persona: 'x' }).length > 0, 'accepts a wrong persona');
ok(problems({ ...good, defaults: { RingGood: 0.31 } }).length > 0, 'accepts mismatched keys');
ok(problems({ ...good, tune: { RingGood: 0.31, 'Wave1.Drones': 4 } }).length > 0, 'accepts a slider equal to its default');
ok(problems({ ...good, rulesHash: 'abc' }).length > 0, 'accepts a short hash');
ok(problems({ ...good, tune: { 'bad key': 1 }, defaults: { 'bad key': 2 } }).length > 0, 'accepts a bad key');

const file = new URL('../../tuning-runs/lab-presets.jsonl', import.meta.url);
const lines = fs.existsSync(file) ? fs.readFileSync(file, 'utf8').split('\n').filter(l => l.trim()) : [];
lines.forEach((l, i) => {
  let r; try { r = JSON.parse(l); } catch (e) { throw new Error(`lab-presets.jsonl line ${i + 1} is not JSON`); }
  const p = problems(r); ok(p.length === 0, `lab-presets.jsonl line ${i + 1}: ${p.join(', ')}`);
});
console.log(`lab-presets-check: ${lines.length} rows, ${n} checks pass`);
