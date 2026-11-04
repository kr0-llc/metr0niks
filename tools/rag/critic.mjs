// The deterministic half of the critic: generate 5, keep 3.
//   npm run lore:critic -- content/text/_proposed/<request_id>.candidates.yaml [--keep 3] [--verdicts <critic agent json>]
// Reads a batch of candidate lines (each may carry `slot`; candidates in one slot compete), runs check()
// on every one against the lore database, merges the critic agent's verdicts if given, keeps the best
// --keep per slot and writes:
//   content/text/_proposed/<request_id>.yaml          the kept lines (status proposed; kr0 still accepts)
//   feedback/synthetic/critic/<request_id>.json       every candidate: status, reasons, score, kept
// check(candidate) has the shape kr0 asked for: { status: 'pass' } or { status: 'fail', reason: [conflicts] }.
import fs from 'node:fs';
import path from 'node:path';
import { ROOT, loadLore, loadContent, parseYamlList, relationsOf, FLAGS } from './lib.mjs';

const read = p => fs.readFileSync(path.isAbsolute(p) ? p : path.join(ROOT, p), 'utf8').replace(/\r\n/g, '\n');
const words = s => String(s).trim().split(/\s+/).filter(Boolean).length;

// Word limits per kind, from the Lengths table in lore/style.md (so the style guide stays the one source).
export function lengthLimits() {
  const out = {}, map = { bark: 'bark', dialogue: 'dialogue', item: 'item', codex: 'codex', quest: 'quest' };
  for (const m of read('lore/style.md').matchAll(/^\|\s*([A-Za-z ]+?)\s*\|\s*at most (\d+) words/gm)) {
    const key = Object.keys(map).find(k => m[1].toLowerCase().startsWith(k));
    if (key) out[key] = Number(m[2]);
  }
  return { npc_profile: 150, npc_backstory: 150, ...out };
}

const COMMON = new Set('I A An The This That These Those It Its We Our You Your He She His Her They Their Them Me My No Not Yes OK Okay And But Or So If Then When Where Who What Why How All Every Each One Two Three Four Five Six Seven Eight Nine Ten Hold Stay Move Get Go Stop Keep Bring Pick Watch Look Down Up Left Right Back Front Pilot Personality Speech Behavior Behaviour Backstory Sample Lines Mark Mk II III Codex Security Bark Dialogue Item Quest'.split(' '));

export function loreDb(root = ROOT) {
  const entries = loadLore(root);
  const byId = new Map(entries.filter(e => e.fm.id).map(e => [e.fm.id, e]));
  const names = new Map();
  for (const e of byId.values()) for (const n of [e.fm.name, ...(e.fm.aliases || [])].filter(Boolean)) names.set(String(n).toLowerCase().replace(/^the\s+/, ''), e);
  // Every capitalised word the bible, the rules and existing content already use is a known name.
  const corpus = [...entries.map(e => `${e.fm.name} ${(e.fm.aliases || []).join(' ')} ${e.body}`),
    ...['lore/bible.md', 'lore/style.md', 'design/gdd.md', 'art/style/unit-lore.md'].filter(f => fs.existsSync(path.join(root, f))).map(read),
    ...loadContent(root).map(c => c.text || '')].join(' ');
  const known = new Set([...corpus.matchAll(/\b[A-Z][A-Za-z0-9+-]*\b/g)].map(m => m[0]));
  const lower = new Set(corpus.toLowerCase().match(/[a-z0-9+-]+/g));
  return { entries, byId, names, known, lower, limits: lengthLimits() };
}

// Sizes the candidate states ("5.3 m across", "an 8 m frame") against the sizes in its grounding facts.
const SIZE = /(\d+(?:\.\d+)?)\s?(?:m|metres?|meters?)\b(?=[\s-]*(?:tall|high|across|wide|long|frame|walker|mech|hull|drone|shell))/gi;
function sizesIn(text) { return [...String(text).matchAll(SIZE)].map(m => Number(m[1])); }

export function check(c, db = loreDb()) {
  const reasons = [], warnings = [];
  const g = Array.isArray(c.grounded_in) ? c.grounded_in : [];
  if (!c.text) reasons.push('no text');
  if (!g.length) reasons.push('grounded_in is empty: every line cites at least one lore id');
  for (const id of g) {
    const e = db.byId.get(id);
    if (!e) reasons.push(`grounded_in unknown id ${id}`);
    else if (e.fm.status === 'retired') reasons.push(`grounded_in retired ${id}`);
  }
  const text = String(c.text || '');
  const limit = db.limits[c.kind];
  if (limit && words(text) > limit) reasons.push(`${words(text)} words; a ${c.kind} is at most ${limit} (lore/style.md Lengths)`);
  if (/lorem ipsum|chosen one/i.test(text)) reasons.push('banned phrase (lore/style.md Banned)');
  if (/\bmetroniks\b/i.test(text) || /\bkro\b/.test(text)) reasons.push('write Metr0niks and kr0 with a zero');
  // New proper nouns: capitalised words that are not sentence starts and appear nowhere in the bible or rules.
  const unknown = new Set();
  // A new sentence starts after . ! ?, a line break, a label ("Samples:") or an opening quote.
  for (const sentence of text.split(/(?<=[.!?])['"\u201d]?\s+|\n+|:\s+|\s['"\u201c]|^['"\u201c]/)) {
    const toks = sentence.replace(/^[\s"'\u201c(\-]+/, '').split(/\s+/);
    toks.forEach((raw, i) => {
      const w = raw.replace(/^["'\u201c(]+|[^A-Za-z0-9+-]+$/g, '').replace(/'s$/, '');
      if (!/^[A-Z][A-Za-z0-9+-]+$/.test(w) || COMMON.has(w) || db.known.has(w)) return;
      // A sentence's first word is capitalised anyway: flag it only when it looks like a coined name
      // (a digit or an inner capital, like Dz33) and the docs never use it. The critic agent covers the rest.
      if (i === 0 && (!/\d|[a-z][A-Z]/.test(w) || db.lower.has(w.toLowerCase()))) return;
      unknown.add(w);
    });
  }
  if (unknown.size) reasons.push(`new proper noun ${[...unknown].join(', ')}: needs a lore entry first (lore/style.md Names)`);
  // Retired names must not come back.
  for (const e of db.byId.values()) if (e.fm.status === 'retired' && e.fm.name && new RegExp(`\\b${e.fm.name}\\b`, 'i').test(text)) reasons.push(`names retired ${e.fm.id}`);
  // Sizes must match the facts of what the line is grounded in.
  const stated = sizesIn(text);
  if (stated.length) {
    // Old values ("was 6.6 m at 10 m") are history, not facts.
    const facts = g.flatMap(id => sizesIn((db.byId.get(id)?.body || '').replace(/\bwas\s+\d+(?:\.\d+)?\s?m\b[^;).]*/gi, '')));
    if (facts.length) for (const n of stated) if (!facts.some(f => Math.abs(f - n) < 0.05)) reasons.push(`states ${n} m; the facts of ${g.join(', ')} say ${[...new Set(facts)].join(' / ')} m`);
  }
  // Relationship flags the candidate declares must not clash with the bible's.
  const CLASH = { ally: ['enemy'], friend: ['enemy'], enemy: ['ally', 'friend'] };
  const self = c.npc || (db.byId.has(c.speaker) ? c.speaker : null);
  for (const f of Array.isArray(c.flags) ? c.flags : []) {
    if (!f || !f.with || !f.flag) { reasons.push('flags entry needs with and flag'); continue; }
    if (!FLAGS.includes(f.flag)) reasons.push(`flag ${f.flag} is not one of ${FLAGS.join(', ')}`);
    if (!db.byId.has(f.with)) reasons.push(`flag toward unknown id ${f.with}`);
    if (self) for (const r of relationsOf(self, db.entries)) if (r.other === f.with && r.flag && (CLASH[f.flag] || []).includes(r.flag)) warnings.push(`flags ${f.with} ${f.flag}, but the bible has ${r.flag} (${r.dir === 'out' ? self : f.with} -> ${r.dir === 'out' ? f.with : self})`);
  }
  if (c.kind === 'npc_profile') for (const k of ['Personality', 'Speech', 'Behavior', 'Backstory']) if (!new RegExp(`\\b${k}:`).test(text)) reasons.push(`npc_profile needs ${k}:`);
  if (g.length === 1) warnings.push('grounded in one id only');
  if (limit && words(text) < Math.min(3, limit)) warnings.push('very short');
  return reasons.length ? { status: 'fail', reason: reasons, warnings } : { status: 'pass', warnings };
}

// Same opening (first two words) or near-identical text inside one slot: the later one loses points.
const opening = s => String(s).toLowerCase().replace(/[^a-z0-9 ]/g, '').split(/\s+/).slice(0, 2).join(' ');

export function select(cands, { keep = 3, verdicts = [], db = loreDb() } = {}) {
  const v = new Map(verdicts.map(x => [x.id, x]));
  const rows = cands.map((c, i) => {
    const r = check(c, db), agent = v.get(c.id);
    const reason = [...(r.reason || [])];
    if (agent && agent.status === 'fail') reason.push(`critic agent: ${[].concat(agent.reason || 'fail').join('; ')}`);
    let score = 1 - 0.1 * r.warnings.length + 0.05 * Math.min(3, (c.grounded_in || []).length);
    if (agent && typeof agent.score === 'number') score = (score + agent.score) / 2;
    if (verdicts.length && !agent) { score -= 0.5; r.warnings.push('no critic verdict'); }
    return { id: c.id, slot: c.slot || 'all', order: i, status: reason.length ? 'fail' : 'pass', reason, warnings: r.warnings, score: +score.toFixed(3), candidate: c };
  });
  for (const slot of new Set(rows.map(r => r.slot))) {
    const live = rows.filter(r => r.slot === slot && r.status === 'pass').sort((a, b) => b.score - a.score || a.order - b.order);
    const seen = new Set();
    for (const r of live) { const o = opening(r.candidate.text); if (seen.has(o)) { r.score = +(r.score - 0.3).toFixed(3); r.warnings.push(`same opening as a stronger candidate: "${o}"`); } seen.add(o); }
    live.sort((a, b) => b.score - a.score || a.order - b.order).forEach((r, i) => { r.kept = i < keep; });
  }
  for (const r of rows) r.kept = !!r.kept;
  return rows;
}

const yamlStr = v => Array.isArray(v) ? `[${v.map(x => (typeof x === 'object' ? `{ ${Object.entries(x).map(([k, y]) => `${k}: ${y}`).join(', ')} }` : x)).join(', ')}]` : JSON.stringify(String(v));
export function toYaml(lines) {
  return lines.map(l => Object.entries(l).filter(([, v]) => v !== undefined && v !== '').map(([k, v], i) => `${i ? '  ' : '- '}${k}: ${yamlStr(v)}`).join('\n')).join('\n\n') + '\n';
}

if (process.argv[1]?.endsWith('critic.mjs')) {
  const a = process.argv.slice(2);
  const file = a.find(x => !x.startsWith('--') && !/^\d+$/.test(x));
  const keep = a.includes('--keep') ? Number(a[a.indexOf('--keep') + 1]) : 3;
  const vPath = a.includes('--verdicts') ? a[a.indexOf('--verdicts') + 1] : null;
  if (!file || !file.endsWith('.candidates.yaml')) { console.error('usage: npm run lore:critic -- content/text/_proposed/<request_id>.candidates.yaml [--keep 3] [--verdicts file.json] [--dry-run]'); process.exit(2); }
  const cands = parseYamlList(read(file));
  const verdicts = vPath ? [].concat(JSON.parse(read(vPath)).verdicts || JSON.parse(read(vPath))) : [];
  const rows = select(cands, { keep, verdicts });
  for (const r of rows) console.log(`${r.kept ? 'KEEP' : r.status === 'fail' ? 'FAIL' : 'drop'}  ${r.slot.padEnd(14)} ${r.id.padEnd(28)} ${r.score.toFixed(2)}  ${[...r.reason, ...r.warnings].join(' | ')}`);
  const kept = rows.filter(r => r.kept).map(r => ({ ...r.candidate, status: 'proposed', critic: `pass ${r.score}` }));
  console.log(`\n${kept.length} kept of ${rows.length} (${rows.filter(r => r.status === 'fail').length} failed the check)`);
  if (!a.includes('--dry-run')) {
    const req = path.basename(file).replace(/\.candidates\.yaml$/, '');
    const outYaml = path.join(path.dirname(path.isAbsolute(file) ? file : path.join(ROOT, file)), `${req}.yaml`);
    const outJson = path.join(ROOT, 'feedback/synthetic/critic', `${req}.json`);
    // Round 2 only carries the slots that came up short: keep round 1's lines for the other slots.
    const slots = new Set(rows.map(r => r.slot));
    const prior = fs.existsSync(outYaml) ? parseYamlList(read(outYaml)).filter(l => !slots.has(l.slot || 'all')) : [];
    fs.writeFileSync(outYaml, toYaml([...prior, ...kept]));
    fs.mkdirSync(path.dirname(outJson), { recursive: true });
    fs.writeFileSync(outJson, JSON.stringify({ request_id: req, keep, candidates: rows.map(({ candidate, order, ...r }) => r) }, null, 2) + '\n');
    console.log(`wrote ${path.relative(ROOT, outYaml)} and ${path.relative(ROOT, outJson)}`);
  }
  process.exit(kept.length ? 0 : 1);
}
