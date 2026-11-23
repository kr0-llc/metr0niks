// Metr0niks lore bible + RAG: loading, chunking, BM25 search and the lore check.
// No dependencies. Used by tools/rag/*.mjs and tests/lore/lore-check.mjs.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

export const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');

export const TYPES = ['faction', 'character', 'place', 'frame', 'enemy', 'item', 'power', 'event', 'term'];
export const ID_PREFIX = { character: 'char' };
export const STATUSES = ['canon', 'proposed', 'retired'];
const REQUIRED = ['id', 'type', 'name', 'status', 'summary', 'updated'];

// Docs indexed besides lore/ and content/text/. kind decides ranking and filtering.
export const DOC_SOURCES = [
  { file: 'design/gdd.md', kind: 'rule' },
  { file: 'design/tdd.md', kind: 'rule' },
  { file: 'design/level-design.md', kind: 'rule' },
  { dir: 'design/prototypes', kind: 'prototype' },
  { file: 'design/proposals.md', kind: 'proposal' },
  { dir: 'design/concepts', kind: 'concept' },
  { file: 'art/bible.md', kind: 'style' },
  { dir: 'art/style', kind: 'style' },
  { dir: 'art/characters', kind: 'art' },
  { dir: 'art/levels', kind: 'art' },
  { file: 'design/city-planning.md', kind: 'proposal' },
  { file: 'design/open-questions.md', kind: 'proposal' },
  { file: 'decisions/gdd-decisions.md', kind: 'decision' },
  { file: 'decisions/tdd-decisions.md', kind: 'decision' },
  { file: 'decisions/lore-decisions.md', kind: 'decision' },
  { dir: 'feedback/human', kind: 'verdict' },
];
const KIND_BOOST = { decision: 0.9, verdict: 1.0, lore: 1.0, rule: 1.2, prototype: 1.25, content: 1.0, proposal: 0.8, concept: 0.8, 'lore-doc': 1.0, style: 1.1, art: 1.1 };
const STATUS_BOOST = { canon: 1.5, proposed: 1.0 };

// ---------- tiny YAML subset (front matter and content files) ----------

function scalar(v) {
  v = v.trim();
  if (v === '') return '';
  if (v.startsWith('[') && v.endsWith(']')) {
    const inner = v.slice(1, -1).trim();
    return inner ? splitTop(inner).map(scalar) : [];
  }
  if (v.startsWith('{') && v.endsWith('}')) {
    const o = {};
    for (const part of splitTop(v.slice(1, -1))) {
      const i = part.indexOf(':');
      if (i > 0) o[part.slice(0, i).trim()] = scalar(part.slice(i + 1));
    }
    return o;
  }
  if (v.startsWith('"') && v.endsWith('"')) return v.slice(1, -1).replace(/\\(["\\])/g, '$1');
  if (v.startsWith("'") && v.endsWith("'")) return v.slice(1, -1);
  if (/^-?\d+(\.\d+)?$/.test(v)) return Number(v);
  if (v === 'true' || v === 'false') return v === 'true';
  if (v === 'null') return null;
  return v;
}

function splitTop(s) {
  const out = []; let depth = 0, cur = '', q = null;
  for (const ch of s) {
    if (q) { cur += ch; if (ch === q) q = null; continue; }
    if (ch === '"' || ch === "'") { q = ch; cur += ch; continue; }
    if (ch === '[' || ch === '{') depth++;
    if (ch === ']' || ch === '}') depth--;
    if (ch === ',' && depth === 0) { out.push(cur); cur = ''; continue; }
    cur += ch;
  }
  if (cur.trim()) out.push(cur);
  return out;
}

const stripComment = l => l.replace(/\s+#\s.*$/, '');

// Parses "key: value" maps with inline lists/maps and block lists ("- item").
export function parseYamlMap(text) {
  const obj = {}; let key = null;
  for (const raw of text.split('\n')) {
    const line = stripComment(raw);
    if (!line.trim()) continue;
    const item = line.match(/^\s+-\s+(.*)$/) || line.match(/^-\s+(.*)$/);
    if (item && key) { if (!Array.isArray(obj[key])) obj[key] = []; obj[key].push(scalar(item[1])); continue; }
    const kv = line.match(/^([A-Za-z_][\w-]*):\s*(.*)$/);
    if (kv) { key = kv[1]; obj[key] = kv[2].trim() === '' ? [] : scalar(kv[2]); }
  }
  return obj;
}

// Parses a content file: a top-level list of maps, each starting with "- key: value".
export function parseYamlList(text) {
  const items = []; let cur = null;
  for (const raw of text.split('\n')) {
    const line = stripComment(raw);
    if (!line.trim()) continue;
    const start = line.match(/^-\s+([A-Za-z_][\w-]*):\s*(.*)$/);
    if (start) { cur = { [start[1]]: scalar(start[2]) }; items.push(cur); continue; }
    const kv = line.match(/^\s+([A-Za-z_][\w-]*):\s*(.*)$/);
    if (kv && cur) cur[kv[1]] = scalar(kv[2]);
  }
  return items;
}

export function splitFrontMatter(text) {
  const m = text.match(/^---\n([\s\S]*?)\n---\n?([\s\S]*)$/);
  if (!m) return { fm: null, body: text, bodyLine: 1 };
  return { fm: parseYamlMap(m[1]), body: m[2], bodyLine: m[1].split('\n').length + 3 };
}

// ---------- loading ----------
// Windows checkouts (core.autocrlf) give CRLF; parse as LF.
const readText = p => fs.readFileSync(p, 'utf8').replace(/^\uFEFF/, '').replace(/\r\n/g, '\n');

function walk(dir, ext, root = ROOT) {
  const abs = path.join(root, dir);
  if (!fs.existsSync(abs)) return [];
  const out = [];
  for (const e of fs.readdirSync(abs, { withFileTypes: true })) {
    const rel = path.posix.join(dir, e.name);
    if (e.isDirectory()) out.push(...walk(rel, ext, root));
    else if (e.name.endsWith(ext)) out.push(rel);
  }
  return out.sort();
}

const LORE_DOCS = ['lore/README.md', 'lore/INDEX.md', 'lore/bible.md', 'lore/style.md', 'lore/propaganda.md'];
// Generated indexes repeat the entries' own summaries; indexing them only crowds the results.
const NOT_INDEXED = new Set(['lore/INDEX.md']);

export function loadLore(root = ROOT) {
  const entries = [];
  for (const rel of walk('lore', '.md')) {
    if (LORE_DOCS.includes(rel) || rel.startsWith('lore/_templates/')) continue;
    const text = readText(path.join(root, rel));
    const { fm, body, bodyLine } = splitFrontMatter(text);
    entries.push({ path: rel, fm: fm || {}, body, bodyLine, hasFrontMatter: !!fm });
  }
  return entries;
}

export function loadContent(root = ROOT) {
  const lines = [];
  // *.candidates.yaml are generate-5 batches before the critic keeps 3: not content yet.
  for (const rel of walk('content/text', '.yaml').filter(r => !r.endsWith('.candidates.yaml'))) {
    const items = parseYamlList(readText(path.join(root, rel)));
    for (const it of items) lines.push({ path: rel, ...it });
  }
  return lines;
}

// ---------- art catalogue ----------
// One record per art/specs/ASSET-NNN-*.md: id, status, canon paths, the reference page and
// drafts on disk. Canon specs are the approved art; everything else is a draft under review.
const IMAGE = /\.(jpe?g|png|webp|gif|glb)$/i;

function walkFiles(root, dir) {
  const abs = path.join(root, dir);
  if (!fs.existsSync(abs)) return [];
  const out = [];
  for (const e of fs.readdirSync(abs, { withFileTypes: true })) {
    if (e.name === '_retired') continue;
    const rel = path.posix.join(dir, e.name);
    if (e.isDirectory()) out.push(...walkFiles(root, rel)); else if (IMAGE.test(e.name)) out.push(rel);
  }
  return out.sort((a, b) => a.localeCompare(b, 'en', { numeric: true }));
}

function referencePage(root, canon) {
  for (const c of canon) {
    const m = String(c).match(/^(art\/(?:characters|levels)\/[^/]+)\//);
    if (m && fs.existsSync(path.join(root, m[1], 'reference.html'))) return `${m[1]}/reference.html`;
  }
  return null;
}

function section(body, name) {
  const m = body.match(new RegExp(`^## ${name}\\s*\\n([\\s\\S]*?)(?=^## |$(?![\\s\\S]))`, 'm'));
  return m ? m[1].trim() : '';
}

// Tags: `tags:` on the spec applies to the whole asset; `canon_tags:` is a list of "path | tag tag tag" strings, one per canon file.
const tagList = v => (Array.isArray(v) ? v : typeof v === 'string' && v ? v.split(/[\s,]+/) : []).map(s => String(s).trim().toLowerCase()).filter(Boolean);
export function canonTags(items, canon = []) {
  const out = {};
  for (const it of Array.isArray(items) ? items : []) {
    const [file, rest = ''] = String(it).split('|').map(s => s.trim());
    if (file) out[file] = tagList(rest);
  }
  for (const c of canon) if (!(c in out)) out[c] = [];
  return out;
}

export function loadArt(root = ROOT) {
  const out = [];
  for (const rel of walk('art/specs', '.md', root)) {
    if (!/\/ASSET-\d+/.test(rel)) continue;
    const { fm, body } = splitFrontMatter(readText(path.join(root, rel)));
    if (!fm || !fm.id) continue;
    const canon = (Array.isArray(fm.canon) ? fm.canon : []).filter(c => c && !String(c).includes('/_retired/'));
    out.push({
      path: rel, asset_id: fm.id, name: fm.name || fm.id, art_status: fm.status || 'spec',
      category: fm.category || '', target: fm.target || '', lore_ids: Array.isArray(fm.lore_ids) ? fm.lore_ids : [],
      canon, tags: tagList(fm.tags), canon_tags: canonTags(fm.canon_tags, canon), reference: referencePage(root, canon), drafts: walkFiles(root, `art/drafts/${fm.id}`),
      look: section(body, 'Look'), marks: section(body, "kr0's marks"), why: section(body, 'Why'),
    });
  }
  return out;
}

// ---------- chunking ----------

function sections(body, firstLine) {
  const out = []; let cur = { heading: null, line: firstLine, text: [] };
  body.split('\n').forEach((l, i) => {
    const h = l.match(/^#{1,3}\s+(.*)$/);
    if (h) { if (cur.text.join('').trim() || cur.heading) out.push(cur); cur = { heading: h[1].trim(), line: firstLine + i, text: [] }; }
    else cur.text.push(l);
  });
  if (cur.text.join('').trim() || cur.heading) out.push(cur);
  return out.map(s => ({ ...s, text: s.text.join('\n').trim() })).filter(s => s.text);
}

const MAX_CHUNK = 1600;
function capped(chunk) {
  if (chunk.text.length <= MAX_CHUNK) return [chunk];
  const parts = []; let buf = '', n = 0;
  for (const para of chunk.text.split(/\n\s*\n/)) {
    if (buf && buf.length + para.length > MAX_CHUNK) { parts.push({ ...chunk, chunk_id: `${chunk.chunk_id}~${n++}`, text: buf }); buf = ''; }
    buf += (buf ? '\n\n' : '') + para;
  }
  if (buf) parts.push({ ...chunk, chunk_id: `${chunk.chunk_id}~${n}`, text: buf });
  return parts;
}

const slug = s => String(s || 'intro').toLowerCase().replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '');

export function buildChunks(root = ROOT, { entries = loadLore(root), content = loadContent(root), art = loadArt(root) } = {}) {
  const chunks = [];
  for (const a of art) {
    const status = a.art_status === 'canon' ? 'canon' : a.art_status === 'retired' ? 'retired' : 'proposed';
    const text = [`${a.name}. ${a.art_status} ${a.category} ${a.target} art.`,
      a.lore_ids.length ? `Lore: ${a.lore_ids.join(', ')}.` : '',
      a.canon.length ? `Canon: ${a.canon.join(', ')}.` : 'No canon image yet.',
      a.tags.length ? `Tags: ${a.tags.join(' ')}.` : '',
      ...a.canon.filter(c => a.canon_tags[c]?.length).map(c => `${path.posix.basename(c)} tags: ${a.canon_tags[c].join(' ')}.`),
      a.marks ? `kr0's marks: ${a.marks}` : '', a.look, a.why].filter(Boolean).join('\n');
    chunks.push(...capped({ path: a.path, lore_id: null, status, kind: 'art', chunk_id: `art:${a.asset_id}`, heading: `${a.asset_id} ${a.name}`, line: 1, text,
      asset_id: a.asset_id, art_status: a.art_status, canon: a.canon, tags: a.tags, canon_tags: a.canon_tags, reference: a.reference, drafts: a.drafts, lore_ids: a.lore_ids }));
  }
  for (const e of entries) {
    const f = e.fm;
    if (!f.id) continue;
    const aliases = Array.isArray(f.aliases) ? f.aliases.join(', ') : '';
    const base = { path: e.path, lore_id: f.id, status: f.status, kind: 'lore' };
    chunks.push({ ...base, chunk_id: `${f.id}#summary`, heading: f.name, line: 1,
      text: `${f.name}${aliases ? ` (${aliases})` : ''}. ${f.type} ${String(f.id).split('.').slice(1).join(' ').replace(/-/g, ' ')}. ${f.summary || ''}` });
    for (const s of sections(e.body, e.bodyLine)) chunks.push(...capped({ ...base, chunk_id: `${f.id}#${slug(s.heading)}`, heading: `${f.name}: ${s.heading}`, line: s.line, text: s.text }));
  }
  for (const rel of LORE_DOCS.filter(r => !NOT_INDEXED.has(r))) {
    const abs = path.join(root, rel);
    if (!fs.existsSync(abs)) continue;
    for (const s of sections(readText(abs), 1)) chunks.push(...capped({ path: rel, lore_id: null, status: null, kind: 'lore-doc', chunk_id: `${rel}#${slug(s.heading)}`, heading: s.heading, line: s.line, text: s.text }));
  }
  const files = DOC_SOURCES.flatMap(src => src.file ? [{ rel: src.file, kind: src.kind }] : walk(src.dir, '.md').map(rel => ({ rel, kind: src.kind })));
  for (const { rel, kind } of files) {
    const abs = path.join(root, rel);
    if (!fs.existsSync(abs)) continue;
    for (const s of sections(readText(abs), 1)) chunks.push(...capped({ path: rel, lore_id: null, status: null, kind, chunk_id: `${rel}#${slug(s.heading)}`, heading: s.heading, line: s.line, text: s.text }));
  }
  for (const c of content) {
    chunks.push({ path: c.path, lore_id: null, status: c.status || 'proposed', kind: 'content', chunk_id: `content:${c.id}`, heading: `${c.kind || 'line'} ${c.id}`, line: 1,
      text: `${c.speaker ? c.speaker + ': ' : ''}${c.text || ''}`, grounded_in: c.grounded_in });
  }
  // Duplicate headings in one file: make ids unique.
  const seen = new Map();
  for (const c of chunks) { const n = seen.get(c.chunk_id) || 0; seen.set(c.chunk_id, n + 1); if (n) c.chunk_id += `~d${n}`; }
  return chunks.filter(c => c.status !== 'retired');
}

// ---------- BM25 ----------

const STOP = new Set('a an and are as at be by for from has have in is it its of on or that the this to was were will with what who which how why when where does do not no can'.split(' '));
// Light stemmer: plural, -ing, -ed, -ies. Enough to join "walkers"/"walker", "healing"/"heal".
export function stem(t) {
  if (t.length > 4 && t.endsWith('ies')) return t.slice(0, -3) + 'y';
  if (t.length > 5 && t.endsWith('ing')) return t.slice(0, -3);
  if (t.length > 4 && t.endsWith('ed') && !t.endsWith('eed')) return t.slice(0, -2);
  if (t.length > 3 && t.endsWith('s') && !t.endsWith('ss') && !t.endsWith('us')) return t.slice(0, -1);
  return t;
}
export function tokenize(s) {
  return String(s).toLowerCase().split(/[^a-z0-9]+/).filter(t => t && !STOP.has(t)).map(stem);
}

// Query expansion: tools/rag/synonyms.json maps a word agents use to the words the docs use
// ("boss" -> warden). Expanded terms count at EXPAND_WEIGHT. Curated by the lore-writer (curate mode).
const EXPAND_WEIGHT = 0.5;
const HEAD_WEIGHT = 0.6;
let SYN = null;
export function synonyms(root = ROOT) {
  if (SYN && root === ROOT) return SYN;
  const p = path.join(root, 'tools/rag/synonyms.json');
  const raw = fs.existsSync(p) ? JSON.parse(readText(p)).groups || [] : [];
  const map = new Map();
  for (const group of raw) {
    const toks = [...new Set(group.flatMap(w => tokenize(w)))];
    for (const t of toks) map.set(t, [...new Set([...(map.get(t) || []), ...toks.filter(x => x !== t)])]);
  }
  if (root === ROOT) SYN = map;
  return map;
}
export function queryTerms(query, { expand = true } = {}) {
  const base = [...new Set(tokenize(query))];
  const w = new Map(base.map(t => [t, 1]));
  if (expand) for (const t of base) for (const x of synonyms().get(t) || []) if (!w.has(x)) w.set(x, EXPAND_WEIGHT);
  return w;
}

export function buildIndex(chunks) {
  const docs = chunks.map(c => {
    const toks = tokenize(`${c.heading || ''} ${c.heading || ''} ${c.text}`);
    const tf = {}; for (const t of toks) tf[t] = (tf[t] || 0) + 1;
    // The section heading's own words (without the entry name before a colon): a match there is a strong signal.
    const head = new Set(tokenize(String(c.heading || '').replace(/^[^:]*:\s*/, '')));
    return { tf, len: toks.length, head };
  });
  const df = {}; for (const d of docs) for (const t of Object.keys(d.tf)) df[t] = (df[t] || 0) + 1;
  const avg = docs.reduce((a, d) => a + d.len, 0) / Math.max(1, docs.length);
  return { chunks, docs, df, avg, N: docs.length };
}

// perPath caps how many chunks of one file come back, so one long spec cannot fill the list.
export function search(index, query, { k = 8, canonOnly = false, kinds = null, expand = true, perPath = 2 } = {}) {
  const q = queryTerms(query, { expand });
  const k1 = 1.2, b = 0.75, out = [];
  index.docs.forEach((d, i) => {
    const c = index.chunks[i];
    if (canonOnly && !(c.status === 'canon' || c.kind === 'rule')) return;
    if (kinds && !kinds.includes(c.kind)) return;
    let s = 0;
    for (const [t, wt] of q) {
      const f = d.tf[t]; if (!f) continue;
      const idf = Math.log(1 + (index.N - index.df[t] + 0.5) / (index.df[t] + 0.5));
      s += wt * idf * (f * (k1 + 1)) / (f + k1 * (1 - b + b * d.len / index.avg));
      if (d.head.has(t)) s += HEAD_WEIGHT * wt * idf;
    }
    // The canon boost ranks true lore over drafts; art specs carry the word canon in every canon path and mark,
    // so they keep only their kind boost (art:find filters art on its own).
    if (s > 0) out.push({ score: s * (KIND_BOOST[c.kind] || 1) * (c.kind === 'art' ? 1 : STATUS_BOOST[c.status] || 1), chunk: c });
  });
  out.sort((x, y) => y.score - x.score || x.chunk.chunk_id.localeCompare(y.chunk.chunk_id));
  const per = new Map(), kept = [];
  for (const h of out) {
    const n = per.get(h.chunk.path) || 0;
    if (perPath && n >= perPath) continue;
    per.set(h.chunk.path, n + 1); kept.push(h);
    if (kept.length >= k) break;
  }
  return kept;
}

// ---------- NPCs: voice profiles, backstories, relationship flags ----------
// A character's `## Voice` holds `- Personality:`, `- Speech:`, `- Behavior:` bullets plus quoted
// sample lines; `## Backstory` is a short history grounded in other entries. A relation may carry a
// `flag` (how this character relates to the other one) and a `note`.
export const FLAGS = ['ally', 'friend', 'family', 'mentor', 'protege', 'rival', 'distrusts', 'owes', 'fears', 'employer', 'employee', 'enemy', 'neutral', 'unknown'];
const VOICE_KEYS = ['personality', 'speech', 'behavior'];

export function npcProfile(e) {
  const voice = section(e.body, 'Voice'), back = section(e.body, 'Backstory');
  const out = { id: e.fm.id, name: e.fm.name, status: e.fm.status, summary: e.fm.summary, samples: [], backstory: back };
  for (const l of voice.split('\n')) {
    const kv = l.match(/^-\s*(Personality|Speech|Behaviou?r):\s*(.+)$/i);
    if (kv) out[kv[1].toLowerCase().replace('behaviour', 'behavior')] = kv[2].trim();
    else { const q = l.match(/^-\s*(["“].+["”])\s*$/); if (q) out.samples.push(q[1]); }
  }
  out.missing = [...VOICE_KEYS.filter(k => !out[k]), ...(back ? [] : ['backstory'])];
  return out;
}

// Every relation touching `id`, both ways, with its flag. Inbound rows say how others see this one.
export function relationsOf(id, entries = loadLore()) {
  const out = [];
  for (const e of entries) {
    for (const r of Array.isArray(e.fm.relations) ? e.fm.relations : []) {
      if (!r || !r.id) continue;
      if (e.fm.id === id) out.push({ dir: 'out', other: r.id, rel: r.rel, flag: r.flag || null, note: r.note || '' });
      else if (r.id === id) out.push({ dir: 'in', other: e.fm.id, rel: r.rel, flag: r.flag || null, note: r.note || '' });
    }
  }
  return out;
}

// ---------- lore check ----------

const BAD_SPELLING = [
  { re: /\bmetroniks\b/i, msg: 'write Metr0niks with a zero' },
  { re: /\bmetr0?1niks\b/i, msg: 'misspelled Metr0niks' },
  { re: /\bkro\b/, msg: 'write kr0 with a zero' },
];

export function checkLore({ entries = loadLore(), content = loadContent() } = {}) {
  const errors = [], warnings = [];
  const err = (p, m) => errors.push(`${p}: ${m}`), warn = (p, m) => warnings.push(`${p}: ${m}`);
  const byId = new Map();
  for (const e of entries) {
    const f = e.fm, p = e.path;
    if (!e.hasFrontMatter) { err(p, 'no front matter'); continue; }
    for (const k of REQUIRED) if (f[k] === undefined || f[k] === '' || (Array.isArray(f[k]) && !f[k].length)) err(p, `missing ${k}`);
    if (f.type && !TYPES.includes(f.type)) err(p, `unknown type ${f.type}`);
    if (f.status && !STATUSES.includes(f.status)) err(p, `unknown status ${f.status}`);
    const prefix = ID_PREFIX[f.type] || f.type;
    if (f.id && !new RegExp(`^${prefix}\\.[a-z0-9-]+$`).test(f.id)) err(p, `id ${f.id} must look like ${prefix}.<slug>`);
    if (f.id && path.posix.basename(p) !== `${f.id}.md`) err(p, `file name must be ${f.id}.md`);
    if (typeof f.summary === 'string' && f.summary.length > 200) err(p, 'summary over 200 characters');
    if (f.updated && !/^\d{4}-\d{2}-\d{2}$/.test(String(f.updated))) err(p, 'updated must be YYYY-MM-DD');
    const inProposed = p.includes('/_proposed/'), inRetired = p.includes('/_retired/');
    if (inProposed && f.status !== 'proposed') err(p, 'files in _proposed/ must be status proposed');
    if (inRetired && f.status !== 'retired') err(p, 'files in _retired/ must be status retired');
    if (f.status === 'retired' && !inRetired) err(p, 'retired entries live in lore/_retired/');
    if (f.id) { if (byId.has(f.id)) err(p, `duplicate id ${f.id} (also ${byId.get(f.id).path})`); else byId.set(f.id, e); }
    const text = `${f.name || ''} ${f.summary || ''} ${e.body}`;
    for (const s of BAD_SPELLING) if (s.re.test(text)) err(p, s.msg);
  }
  // relations
  for (const e of byId.values()) {
    const rels = Array.isArray(e.fm.relations) ? e.fm.relations : [];
    for (const r of rels) {
      const target = r && byId.get(r.id);
      if (!r || !r.id || !r.rel) { err(e.path, 'relation needs rel and id'); continue; }
      if (!target) { err(e.path, `relation to unknown id ${r.id}`); continue; }
      if (target.fm.status === 'retired' && e.fm.status !== 'retired') err(e.path, `relation to retired ${r.id}`);
      if (e.fm.status === 'canon' && target.fm.status === 'proposed') warn(e.path, `canon entry relates to proposed ${r.id}`);
      if (r.flag && !FLAGS.includes(r.flag)) err(e.path, `relation flag ${r.flag} must be one of ${FLAGS.join(', ')}`);
    }
    if (e.fm.type === 'character' && e.fm.status !== 'retired') {
      const m = npcProfile(e).missing;
      if (m.length) warn(e.path, `NPC profile missing ${m.join(', ')} (lore-writer, npc mode)`);
    }
  }
  // Two characters that flag each other in ways that cannot both be true.
  const CLASH = [['ally', 'enemy'], ['friend', 'enemy']];
  for (const e of byId.values()) for (const r of e.fm.relations || []) {
    const back = r && r.flag && (byId.get(r.id)?.fm.relations || []).find(x => x && x.id === e.fm.id && x.flag);
    if (back && CLASH.some(([a, b]) => (a === r.flag && b === back.flag) || (b === r.flag && a === back.flag)) && e.fm.id < r.id)
      warn(e.path, `${e.fm.id} flags ${r.id} ${r.flag}, but ${r.id} flags it ${back.flag}`);
  }
  // names and aliases
  const names = new Map();
  for (const e of byId.values()) {
    if (e.fm.status === 'retired') continue;
    const all = [e.fm.name, ...(Array.isArray(e.fm.aliases) ? e.fm.aliases : [])].filter(Boolean);
    for (const n of all) {
      const key = String(n).toLowerCase().replace(/^the\s+/, '');
      const other = names.get(key);
      if (other && other.fm.id !== e.fm.id) {
        const msg = `name "${n}" also used by ${other.fm.id}`;
        if (other.fm.status === 'canon' && e.fm.status === 'canon') err(e.path, msg); else warn(e.path, msg);
      } else names.set(key, e);
    }
  }
  // content lines
  const contentIds = new Set();
  for (const c of content) {
    const p = `${c.path} ${c.id || '(no id)'}`;
    if (!c.id) err(c.path, 'content line without id');
    else if (contentIds.has(c.id)) err(p, 'duplicate content id'); else contentIds.add(c.id);
    if (!c.text) err(p, 'content line without text');
    const g = Array.isArray(c.grounded_in) ? c.grounded_in : [];
    if (!g.length) err(p, 'grounded_in is empty');
    for (const id of g) {
      const t = byId.get(id);
      if (!t) err(p, `grounded_in unknown id ${id}`);
      else if (t.fm.status === 'retired') err(p, `grounded_in retired ${id}`);
      else if (c.status === 'canon' && t.fm.status !== 'canon') err(p, `canon line grounded in ${t.fm.status} ${id}`);
    }
    if (c.status && !['canon', 'proposed'].includes(c.status)) err(p, `unknown status ${c.status}`);
    if (c.path.includes('/_proposed/') && c.status === 'canon') err(p, 'lines in _proposed/ must be proposed');
    for (const s of BAD_SPELLING) if (s.re.test(c.text || '')) err(p, s.msg);
  }
  return { errors, warnings, count: byId.size, lines: content.length };
}

export function formatHit(h, i) {
  const c = h.chunk, tag = c.kind === 'lore' ? `${c.status} ${c.lore_id}` : c.kind === 'art' && c.asset_id ? `art ${c.art_status} ${c.asset_id}` : c.kind === 'art' ? 'art notes (status: see its spec)' : c.kind;
  const text = c.text.replace(/\s+/g, ' ');
  let out = `${i + 1}. [${tag}] ${c.path}:${c.line}  ${c.heading || ''}  (${h.score.toFixed(2)})\n   ${text.length > 240 ? text.slice(0, 240) + '…' : text}`;
  if (c.asset_id) {
    if (c.canon.length) out += `\n   canon: ${c.canon.map(f => (c.canon_tags?.[f]?.length ? `${f} [${c.canon_tags[f].join(' ')}]` : f)).join(', ')}`;
    if (c.tags?.length) out += `\n   tags: ${c.tags.join(' ')}`;
    if (c.reference) out += `\n   reference page: ${c.reference}`;
    if (!c.canon.length && c.drafts.length) out += `\n   drafts (not canon): ${c.drafts.slice(-4).join(', ')}`;
  }
  return out;
}
