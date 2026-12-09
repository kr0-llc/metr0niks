// The review queue: everything waiting on kr0's marks, in one place.
//
//   npm run review:list            -> prints the open items (what an agent reads)
//   npm run review:build           -> writes .cache/review/items.json and .cache/review/dashboard.html
//                                     (the page the Review Desk service serves, tools/desk/)
//   npm run review:check           -> validates review/questions.json and review/marks.json (in npm test)
//
// Items are collected from the repo, so an agent adds an item by doing its normal job:
//   art     art/specs/ASSET-NNN-*.md with status spec | drafting | review (images: art/drafts/ASSET-NNN/<round>/)
//   lore    lore/_proposed/*.md
//   text    content/text/_proposed/*.yaml (not *.candidates.yaml)
//   decision rows marked Proposed in decisions/{gdd,tdd,lore}-decisions.md
//   question review/questions.json (status open) and design/proposals.md section 3 "Open calls"
//   canon   art specs with status canon (view and flag only)
//   sheet, board, sound, question (from review/reference.json: the folded-in Hardlight Reference Sheets page)
//   gallery one card per folder under art/ (browse, flag fix or retire)
//   audio   every unique .mp3/.ogg/.wav of the game (unity HlAudio), art/ink-proto/audio and the rest of art/ (Listen tab + Krew radio)
//   mesh    every .glb/.gltf under art/ (browse, 3D preview in the page; the files are published next to the page)
// Lore entries and text files are also split into parts (kind lore-fact / text-line, field `parent`): one per
// bullet of a lore entry and one per text line, so kr0 can accept some and reject others. Every top-level item
// carries `tags_suggested` (hashtags kr0 can add with one click).
// An item leaves the queue when its source changes state (spec -> canon, lore out of _proposed, row Accepted,
// question answered). kr0's marks live in the page (db collection `marks`, doc id = item id) and are
// transcribed into review/marks.json by tools/review/apply.mjs. See review/README.md.
import { pathToFileURL } from 'node:url';
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import { execFileSync } from 'node:child_process';
import { ROOT, loadLore, loadContent, loadArt, splitFrontMatter } from '../rag/lib.mjs';
import { parseBacklog } from '../desk/backlog.mjs';

const rd = p => fs.readFileSync(path.join(ROOT, p), 'utf8').split(String.fromCharCode(13)).join('');
const exists = p => fs.existsSync(path.join(ROOT, p));
const hash = s => crypto.createHash('sha1').update(Buffer.isBuffer(s) ? s : String(s)).digest('hex').slice(0, 8);
const slug = s => String(s).toLowerCase().replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '').slice(0, 48);
// Keeps line breaks (the desk renders Markdown); a cut never leaves an open ** or ` behind.
const clip = (s, n = 420) => {
  s = String(s || '').replace(/[ \t]+/g, ' ').replace(/ *\n */g, '\n').replace(/\n{3,}/g, '\n\n').trim();
  if (s.length <= n) return s;
  let c = s.slice(0, n - 1);
  if ((c.match(/\*\*/g) || []).length % 2) c = c.slice(0, c.lastIndexOf('**'));
  if ((c.match(/`/g) || []).length % 2) c = c.slice(0, c.lastIndexOf('`'));
  return c.trimEnd() + '…';
};
const IMG = /\.(png|jpe?g|webp)$/i;
const MODEL = /\.(glb|gltf)$/i;

export const KINDS = {
  art:      { label: 'Concept art', options: ['keep', 'fix', 'drop'] },
  lore:     { label: 'Lore',        options: ['accept', 'change', 'reject'] },
  text:     { label: 'Text',        options: ['accept', 'change', 'reject'] },
  decision: { label: 'Decisions',   options: ['accept', 'change', 'reject'] },
  question: { label: 'Questions',   options: [] },
  canon:    { label: 'Canon',       options: ['ok', 'fix', 'retire'] },
  sheet:    { label: 'Reference sheets', options: ['keep', 'fix', 'drop'] },
  board:    { label: 'Ink and originals', options: ['Keep as canon', 'Fix', 'Drop'] },
  sound:    { label: 'Sounds',      options: ['keep', 'fix', 'drop'] },
  audio:    { label: 'Listen',      options: ['keep', 'fix', 'drop'] },
  gallery:  { label: 'All art',     options: ['ok', 'fix', 'retire'] },
  mesh:     { label: '3D model',    options: ['ok', 'fix', 'retire'] },
  backlog:  { label: 'Backlog',     options: ['archive', 'kick off'] },
  'lore-fact': { label: 'Lore fact', options: ['accept', 'change', 'reject'] },
  'text-line': { label: 'Text line', options: ['accept', 'change', 'reject'] },
};

function roundsOf(id) {
  const dir = `art/drafts/${id}`;
  if (!exists(dir)) return [];
  const rounds = new Map();
  const walk = rel => {
    for (const e of fs.readdirSync(path.join(ROOT, rel), { withFileTypes: true })) {
      if (e.name.startsWith('_') || e.name.startsWith('.')) continue;
      const p = `${rel}/${e.name}`;
      if (e.isDirectory()) walk(p);
      else if (IMG.test(e.name)) {
        const r = path.posix.relative(dir, path.posix.dirname(p)).split('/')[0] || '.';
        if (!rounds.has(r)) rounds.set(r, []);
        rounds.get(r).push(p);
      }
    }
  };
  walk(dir);
  const num = r => +(r.match(/(\d+)(?!.*\d)/)?.[1] ?? 0);
  return [...rounds].sort((a, b) => num(b[0]) - num(a[0]) || b[0].localeCompare(a[0])).map(([round, files]) => ({ round, files: files.sort() }));
}

function lastMark(marks) {
  const rows = String(marks || '').split('\n').filter(l => /^\|\s*\d{4}-/.test(l));
  if (!rows.length) return '';
  const c = rows.at(-1).split('|').map(s => s.trim()).filter(Boolean);
  return `${c[0]} ${c[1] || ''}: ${c[2] || ''}${c[3] ? ` · "${c[3]}"` : ''}`;
}

// ---------- grouping for the dashboard views (the page reads `group`, it hard-codes no ids) ----------
const num = id => +(String(id).match(/(\d+)/)?.[1] ?? 0);
const inList = (n, ...spans) => spans.some(s => Array.isArray(s) ? n >= s[0] && n <= s[1] : n === s);
// Reference/concept group of a canon spec: concepts | krew | enemies | places | meshes
export function canonGroup(a) {
  const n = num(a.asset_id);
  if (inList(n, [2, 4], [18, 25])) return 'concepts';
  if (inList(n, [5, 11])) return 'enemies';
  if (inList(n, [12, 16], [36, 38], 41)) return 'krew';
  if (inList(n, 17, 33, 34, 42)) return 'meshes';
  if (inList(n, [26, 32], 35, 40)) return 'places';
  return { enemy: 'enemies', mech: 'krew', character: 'krew', item: 'meshes' }[a.category] || 'places';
}
const isUiAsset = a => inList(num(a.asset_id), 34, 43, 44);
// UI sub-view: items (item and part cards), concepts (screen concepts), game (captures of the game's screens as built)
const uiGroupOfAsset = a => inList(num(a.asset_id), 34, 43) ? 'items' : 'concepts';
export function uiGroupOfDir(dir) {
  if (/(^|[\/-])items([\/-]|$)/i.test(dir)) return 'items';
  if (/^art\/hardlight\//.test(dir)) return 'game';   // captures of the build
  return 'concepts';
}
// Captures and prototypes sub-view of a gallery folder: ui | playtest | hardlight | prototypes | characters | drafts | other
export function galleryGroup(dir) {
  const rel = dir.replace(/^art\//, '');
  if (/(^|[\/-])(ui|garage|hud|screens?|items)([\/-]|$)/i.test(rel)) return 'ui';
  if (rel.startsWith('hardlight/playtest')) return 'playtest';
  if (rel.startsWith('hardlight')) return 'hardlight';
  if (rel.startsWith('characters')) return 'characters';
  if (rel.startsWith('drafts')) return 'drafts';
  const top = rel.split('/')[0];
  if (['frame-mech', 'circuitforms', 'voxel2', 'protofactor', 'metro-lab', 'raid-lab', 'ink-poc', 'ink-proto', 'net-poc', 'unity-proof', 'unity-proto', 'prototype', 'city-concepts', 'voxel-boards', 'screenshots'].includes(top)) return 'prototypes';
  return 'other';
}

// First markdown table under "## Next for the crew" in BOARD.md: [{task, who, notes}]
function boardRows() {
  if (!exists('BOARD.md')) return [];
  const sec = rd('BOARD.md').split(/^## /m).find(x => /^Next for the crew/.test(x)) || '';
  const rows = [];
  let seen = false;
  for (const line of sec.split('\n').slice(1)) {
    if (!line.startsWith('|')) { if (seen) break; continue; }
    seen = true;
    const c = line.split('|').slice(1, -1).map(x => x.trim());
    if (c[0] === 'Task' || /^-+$/.test(c[0].replace(/[ :]/g, ''))) continue;
    rows.push({ task: fmtMd(c[0]), who: fmtMd(c[1] || ''), notes: clip(fmtMd(c[2] || ''), 160) });
  }
  return rows;
}
const fmtMd = s => String(s).replace(/`([^`]+)`/g, '$1').replace(/\*\*([^*]+)\*\*/g, '$1');

// caps: the artifact page shows at most 10 images per spec and 24 (40) per gallery folder; the Project Desk
// (tools/desk, caps false) shows every image. rev is always taken from the capped list, so ids and rev match.
function artItems(art, caps = true) {
  const out = [];
  for (const a of art) {
    if (a.art_status === 'canon' || a.art_status === 'retired') {
      if (a.art_status === 'canon') out.push({
        id: `canon-${slug(a.asset_id)}`, kind: 'canon', title: `${a.asset_id} ${a.name}`, ask: clip(a.look, 300),
        source: a.path, images: a.canon.filter(IMG.test.bind(IMG)), rounds: [], lore_ids: a.lore_ids,
        page: a.reference || '', rev: hash(a.canon.join()), group: canonGroup(a), ui: isUiAsset(a) && uiGroupOfAsset(a),
      });
      continue;
    }
    const rounds = roundsOf(a.asset_id);
    const all = rounds.flatMap(r => r.files), capped = all.slice(0, 10), images = caps ? capped : all;
    const models = modelsUnder(`art/drafts/${a.asset_id}`);
    out.push({
      id: `art-${slug(a.asset_id)}`, kind: 'art', title: `${a.asset_id} ${a.name}`, status: a.art_status,
      ask: images.length ? `Keep makes it canon (star the images to keep). Fix starts a new run with your note.` : `No drafts yet (status ${a.art_status}). Mark drop to retire the spec, or note what you want.`,
      detail: clip(a.look || a.why, 420), last: lastMark(a.marks), source: a.path, lore_ids: a.lore_ids,
      images, models, rounds: rounds.map(r => ({ round: r.round, n: r.files.length })), rev: hash(capped.join() + models.join() + a.art_status), ui: isUiAsset(a) && uiGroupOfAsset(a),
    });
  }
  return out;
}

// The bullets of a lore entry body, by section: [{section, text}]. Continuation lines join their bullet.
export function loreFacts(body) {
  const out = [];
  let section = '';
  for (const line of String(body || '').split('\n')) {
    const h = line.match(/^#{2,4}\s+(.*)/);
    if (h) { section = h[1].trim(); continue; }
    const b = line.match(/^\s*[-*]\s+(.*)/);
    if (b) out.push({ section, text: b[1].trim() });
    else if (line.trim() && out.length && /^\s+/.test(line)) out.at(-1).text += ' ' + line.trim();
  }
  return out;
}

function loreItems() {
  const out = [];
  for (const e of loadLore().filter(e => e.path.startsWith('lore/_proposed/') && e.fm?.id)) {
    const id = `lore-${slug(e.fm.id)}`;
    const facts = loreFacts(e.body);
    const parts = facts.map(f => ({
      id: `${id}--${hash(f.section + f.text).slice(0, 6)}`, kind: 'lore-fact', parent: id, title: `${e.fm.name || e.fm.id} · ${f.section || 'fact'}: ${clip(f.text, 70)}`,
      section: f.section, text: f.text, source: e.path, lore_ids: [e.fm.id], rev: hash(f.section + f.text),
    }));
    out.push({
      id, kind: 'lore', title: `${e.fm.name || e.fm.id}`, status: e.fm.status || 'proposed',
      ask: parts.length ? `Mark each fact below on its own, or mark the whole entry here (Accept makes \`${e.fm.id}\` canon).` : `Accept makes \`${e.fm.id}\` canon (moves it out of _proposed).`,
      detail: clip(e.fm.summary, 300), body: parts.length ? '' : clip(e.body, 900), parts: parts.map(p => p.id),
      source: e.path, lore_ids: [e.fm.id], from: clip(e.fm.source, 120), rev: hash(e.body + JSON.stringify(e.fm)),
    }, ...parts);
  }
  return out;
}

function textItems() {
  const by = new Map();
  for (const c of loadContent()) {
    if (!c.path.startsWith('content/text/_proposed/') || c.path.includes('.candidates.')) continue;
    if (!by.has(c.path)) by.set(c.path, []);
    by.get(c.path).push(c);
  }
  return [...by].flatMap(([p, lines]) => {
    const id = `text-${slug(path.basename(p, '.yaml'))}`;
    const parts = lines.map((l, i) => ({
      id: `${id}--${slug(l.id || 'line-' + (i + 1))}`, kind: 'text-line', parent: id, title: `${path.basename(p, '.yaml')} · ${l.id || 'line ' + (i + 1)}`,
      who: l.speaker || l.kind || '', context: clip(l.context, 140), text: clip(l.text, 900), line_id: l.id || '',
      source: p, lore_ids: l.grounded_in || [], rev: hash(JSON.stringify(l)),
    }));
    return [{
      id, kind: 'text', title: path.basename(p, '.yaml'), status: 'proposed',
      ask: 'Mark each line below on its own, or the whole file here (Accept moves these lines out of _proposed).',
      parts: parts.map(x => x.id), source: p, lore_ids: [...new Set(lines.flatMap(l => l.grounded_in || []))], rev: hash(rd(p)),
    }, ...parts];
  });
}

// design/backlog.md: every ranked row and every section row is an item kr0 can archive or kick off, with a note (kind backlog).
export function backlogItems() {
  if (!exists('design/backlog.md')) return [];
  const b = parseBacklog(rd('design/backlog.md')), out = [];
  for (const r of b.ranked) out.push({ id: r.id, kind: 'backlog', title: r.item, ask: clip(r.why, 600), detail: `Rank ${r.rank}${r.section ? ' · ' + r.section : ''}${r.serves.length ? ' · serves ' + r.serves.join(', ') : ''}${r.status ? ' · ' + r.status : ''}`, status: '', group: 'backlog', source: 'design/backlog.md', rev: hash(JSON.stringify([r.item, r.why, r.rank, r.serves])) });
  for (const s of b.sections) for (const i of s.items) out.push({ id: i.id, kind: 'backlog', title: i.item, ask: clip(i.rule, 600), detail: s.title, status: '', group: 'backlog', source: 'design/backlog.md', rev: hash(JSON.stringify([s.title, i.item, i.rule])) });
  return out;
}

function decisionItems() {
  const out = [];
  for (const f of ['decisions/gdd-decisions.md', 'decisions/tdd-decisions.md', 'decisions/lore-decisions.md']) {
    if (!exists(f)) continue;
    let head = null;
    for (const line of rd(f).split('\n')) {
      if (!line.startsWith('|')) { head = null; continue; }
      const cells = line.split('|').slice(1, -1).map(s => s.trim());
      if (cells[0] === 'ID') { head = cells; continue; }
      if (!head || !/^(GDD|TDD|LORE)-D\d+$/.test(cells[0])) continue;
      const col = n => cells[head.indexOf(n)] || '';
      const status = col('Status');
      if (!/^proposed/i.test(status)) continue;
      out.push({
        id: `dec-${slug(cells[0])}`, kind: 'decision', title: `${cells[0]} (${col('Date')})`, status: 'proposed',
        ask: clip(col('Decision'), 700), detail: clip(col('Why'), 400), options_considered: clip(col('Options considered'), 300),
        note_in_row: /\(/.test(status) ? clip(status, 300) : '', source: f, rev: hash(line),
      });
    }
  }
  return out;
}

function questionItems() {
  const q = JSON.parse(rd('review/questions.json'));
  const out = q.items.filter(i => i.status === 'open').map(i => ({
    id: i.id, kind: 'question', title: i.title, ask: i.ask, options: i.options || [], links: i.links || [], images: i.images || [], videos: i.videos || [],
    from: i.from, source: 'review/questions.json', rev: hash(i.ask + (i.options || []).join() + (i.images || []).join() + (i.videos || []).join()),
  }));
  if (exists('design/proposals.md')) {
    const sec = rd('design/proposals.md').split(/^## /m).find(s => /^3\. Open calls/.test(s)) || '';
    for (const m of sec.matchAll(/^- \*\*(.+?)\*\*:?\s*(.*)$/gm)) {
      const title = m[1].replace(/[:.]$/, '');
      if (/Rejected|Accepted/.test(title)) continue;
      out.push({
        id: `call-${slug(title)}`, kind: 'question', title, ask: clip(m[2], 600), options: ['Adopt', 'Drop', 'Later'],
        links: ['design/proposals.md'], from: 'proposals.md (open calls)', source: 'design/proposals.md', rev: hash(m[0]),
      });
    }
  }
  return out;
}

function referenceItems() {
  if (!exists('review/reference.json')) return [];
  const r = JSON.parse(rd('review/reference.json'));
  const out = [];
  for (const s of r.sheets || []) out.push({
    id: s.id, kind: 'sheet', title: `${s.asset} ${s.title}`, status: s.group, ask: '',
    source: s.images[0] || s.asset, images: s.images, group: s.group, rev: hash(s.title + s.images.join()),
  });
  for (const b of r.boards || []) out.push({
    id: b.id, kind: 'board', title: b.title, status: b.group, ask: b.caption,
    source: b.image || '(image no longer in the repo)', images: b.image ? [b.image] : [], rev: hash(b.title + b.image),
  });
  for (const s of r.sounds || []) out.push({
    id: s.id, kind: 'sound', title: s.title, status: s.group, ask: s.when, detail: s.plays ? `plays: ${s.plays}` : '',
    source: 'tools/review/synth.js', steps: s.steps, rev: hash(s.title + JSON.stringify(s.steps)),
  });
  for (const q of (r.questions || []).filter(q => !q.status || q.status === 'open')) out.push({
    id: q.id, kind: 'question', title: q.title, ask: q.ask, options: q.options, links: [],
    from: 'Reference Sheets page', source: 'review/reference.json', rev: hash(q.title + q.ask + q.options.join()),
  });
  return out;
}

function galleryItems(caps = true) {
  const dirs = new Map();
  const walk = rel => {
    for (const e of fs.readdirSync(path.join(ROOT, rel), { withFileTypes: true })) {
      if (e.name.startsWith('_') || e.name.startsWith('.')) continue;
      const p = `${rel}/${e.name}`;
      if (e.isDirectory()) walk(p);
      else if (IMG.test(e.name)) { if (!dirs.has(rel)) dirs.set(rel, []); dirs.get(rel).push(p); }
    }
  };
  walk('art');
  // A playtest folder whose images are numbered screens (01-title, 02-garage, ...) is a walk through the game's UI.
  const screenSets = [...dirs].filter(([d, f]) => /hardlight\/playtest\/\d{4}-\d\d-\d\d/.test(d) && f.filter(x => /\/\d\d-[a-z]/.test(x)).length >= 5 && f.some(x => /title|garage|briefing/.test(x))).map(([d]) => d).sort();
  const newest = screenSets.at(-1);
  return [...dirs].sort((a, b) => a[0].localeCompare(b[0])).map(([dir, files]) => {
    files.sort();
    const cap = dir.includes('/sprites/') ? 1 : dir === newest ? 40 : 24;
    const capped = files.slice(0, cap), images = caps ? capped : files;
    const g = galleryGroup(dir);
    return {
      id: `gal-${slug(dir.slice(4))}`, kind: 'gallery', title: dir === newest ? `Game UI now (captured ${dir.match(/\d{4}-\d\d-\d\d/)[0]})` : dir, ask: dir === newest ? 'The newest playtest walk through every screen of the build. Flag a screen with Fix and a note.' : '', images, more: files.length - images.length,
      source: dir, rev: hash(dir + capped.join() + files.length), group: g,
      ui: dir === newest ? 'game' : g === 'ui' && !screenSets.includes(dir) && uiGroupOfDir(dir) !== 'game' ? uiGroupOfDir(dir) : false, current: dir === newest || undefined, screens: screenSets.includes(dir) || undefined,
    };
  });
}

// Superseded models the desk no longer shows or serves (review/desk.json models_retired); the files stay in the repo.
const RETIRED_MODELS = new Set(exists('review/desk.json') ? JSON.parse(rd('review/desk.json')).models_retired || [] : []);
// .glb/.gltf files under a folder of art/ (skips _retired and dot folders)
function modelsUnder(rel) {
  if (!exists(rel)) return [];
  const out = [];
  const walk = r => {
    for (const e of fs.readdirSync(path.join(ROOT, r), { withFileTypes: true })) {
      if (e.name.startsWith('_') || e.name.startsWith('.')) continue;
      const p = `${r}/${e.name}`;
      if (e.isDirectory()) walk(p); else if (MODEL.test(e.name) && !RETIRED_MODELS.has(p)) out.push(p);
    }
  };
  walk(rel);
  return out.sort();
}

export const servedModel = p => p.replace(/\.(glb|gltf)$/i, '.gltf.json');
// A .glb is a JSON chunk plus one binary chunk; the same asset as plain glTF JSON carries the binary as a data: URI.
export function glbToGltfJson(buf) {
  if (buf.readUInt32LE(0) !== 0x46546c67) throw new Error('not a glb');
  let off = 12, json = null, bin = null;
  while (off < buf.length) {
    const len = buf.readUInt32LE(off), type = buf.readUInt32LE(off + 4), chunk = buf.subarray(off + 8, off + 8 + len);
    if (type === 0x4e4f534a) json = JSON.parse(chunk.toString('utf8')); else if (type === 0x004e4942) bin = chunk;
    off += 8 + len;
  }
  if (bin && json.buffers && json.buffers[0]) json.buffers[0].uri = 'data:application/octet-stream;base64,' + bin.toString('base64');
  return JSON.stringify(json);
}

// The desk serves smaller copies of the models (the repo files are untouched): every texture is re-encoded to at most
// SHRINK_PX on its long side, JPEG q85 when it has no alpha, else PNG. Trellis and Tripo meshes are mostly texture
// bytes, so this cuts a model to about a quarter. Cached by source hash in .cache/review/mesh-shrunk/.
const SHRINK_PX = 1024, SHRINK = `tex${SHRINK_PX}q85`;
function parseGlb(buf) {
  let off = 12, json = null, bin = null;
  while (off < buf.length) {
    const len = buf.readUInt32LE(off), type = buf.readUInt32LE(off + 4), chunk = buf.subarray(off + 8, off + 8 + len);
    if (type === 0x4e4f534a) json = JSON.parse(chunk.toString('utf8')); else if (type === 0x004e4942) bin = chunk;
    off += 8 + len;
  }
  return { json, bin };
}
function packGlb(json, bin) {
  const pad = (b, c) => b.length % 4 ? Buffer.concat([b, Buffer.alloc(4 - b.length % 4, c)]) : b;
  const j = pad(Buffer.from(JSON.stringify(json), 'utf8'), 0x20), b = pad(bin, 0);
  const head = Buffer.alloc(12); head.writeUInt32LE(0x46546c67, 0); head.writeUInt32LE(2, 4); head.writeUInt32LE(12 + 8 + j.length + 8 + b.length, 8);
  const ch = (len, type) => { const x = Buffer.alloc(8); x.writeUInt32LE(len, 0); x.writeUInt32LE(type, 4); return x; };
  return Buffer.concat([head, ch(j.length, 0x4e4f534a), j, ch(b.length, 0x004e4942), b]);
}
export function shrinkGlb(buf) {
  const key = path.join(ROOT, '.cache/review/mesh-shrunk', hash(buf) + SHRINK + '.glb');
  if (fs.existsSync(key)) return fs.readFileSync(key);
  const { json, bin } = parseGlb(buf);
  const imgs = (json.images || []).filter(i => i.bufferView != null);
  if (!bin || !imgs.length || (json.buffers || []).length !== 1) return buf;
  const tmp = fs.mkdtempSync(path.join(ROOT, '.cache/review/shrink-'));
  const jobs = imgs.map((im, k) => { const bv = json.bufferViews[im.bufferView], f = path.join(tmp, `${k}`); fs.writeFileSync(f, bin.subarray(bv.byteOffset || 0, (bv.byteOffset || 0) + bv.byteLength)); return [f, f + '.out']; });
  const py = `import sys,json\nfrom PIL import Image\nfor s,d in json.load(sys.stdin):\n  im=Image.open(s); im.load(); a=im.mode in ('RGBA','LA','P') and im.convert('RGBA').getextrema()[3][0]<250\n  im=im.convert('RGBA' if a else 'RGB'); im.thumbnail((${SHRINK_PX},${SHRINK_PX}), Image.LANCZOS)\n  im.save(d,'PNG',optimize=True) if a else im.save(d,'JPEG',quality=85,optimize=True)\n  print('png' if a else 'jpeg')`;
  const kinds = execFileSync(process.platform === 'win32' ? 'python' : 'python3', ['-I', '-c', py], { input: JSON.stringify(jobs) }).toString().trim().split(/\s+/);
  const repl = new Map(imgs.map((im, k) => [im.bufferView, fs.readFileSync(jobs[k][1])]));
  imgs.forEach((im, k) => { im.mimeType = 'image/' + kinds[k]; });
  fs.rmSync(tmp, { recursive: true, force: true });
  const parts = []; let off = 0;
  json.bufferViews.forEach((bv, i) => {
    const data = repl.get(i) || bin.subarray(bv.byteOffset || 0, (bv.byteOffset || 0) + bv.byteLength);
    if (off % 4) { parts.push(Buffer.alloc(4 - off % 4)); off += 4 - off % 4; }
    bv.byteOffset = off; bv.byteLength = data.length; parts.push(data); off += data.length;
  });
  const nb = Buffer.concat(parts); json.buffers[0].byteLength = nb.length;
  const out = packGlb(json, nb);
  const small = out.length < buf.length ? out : buf;
  fs.mkdirSync(path.dirname(key), { recursive: true }); fs.writeFileSync(key, small);
  return small;
}

function meshItems() {
  // models in art/drafts/ASSET-NNN/ show on that spec's card, not again as their own card
  return modelsUnder('art').filter(p => !/^art\/drafts\/ASSET-\d+\//.test(p)).map(p => {
    const st = fs.statSync(path.join(ROOT, p));
    const dir = path.posix.dirname(p);
    return {
      id: `mesh-${slug(p.slice(4).replace(MODEL, ''))}`, kind: 'mesh', title: path.posix.basename(p), status: dir.replace(/^art\//, ''),
      ask: '', models: [p], size_mb: +(st.size / 1e6).toFixed(1), source: p, group: galleryGroup(dir), rev: hash(p + st.size),
    };
  });
}

// ---------- audio: one item per unique file (by content hash) ----------
const AUDIO = /\.(mp3|ogg|wav)$/i;
const AUDIO_UNITY = 'unity/Assets/Hardlight/Resources/HlAudio';
export const servedAudio = id => `audio/${id}.mp3`;
// Audio is served from the desk's asset store as .webm (Opus): the asset store takes webm, not mp3, and it does not count
// against the 256 MiB version. review/assets.json maps aud-<sha1 16> -> the url the upload returned; until then the
// file is published next to the page at audio/<id>.mp3 (counts against the version, so plan may leave it out).
let _audAssets;
const audioAssets = () => _audAssets ??= (exists('review/assets.json') ? JSON.parse(rd('review/assets.json')).assets || {} : {});
function audioUploads(items) {
  const dir = path.join(ROOT, '.cache/review/aud-up'); fs.mkdirSync(dir, { recursive: true });
  const todo = [];
  for (const it of items) if (it.kind === 'audio' && !/^(https:|\/)/.test(it.audio.served)) {
    const f = path.join(dir, it.audio.key + '.webm');
    if (!fs.existsSync(f)) {
      try { execFileSync('ffmpeg', ['-v', 'error', '-y', '-t', '120', '-i', path.join(ROOT, it.audio.source), '-vn', '-c:a', 'libopus', '-b:a', '96k', f]); }
      catch { continue; }   // no ffmpeg: the mp3 is published as a file instead
    }
    todo.push(path.relative(ROOT, f).split(path.sep).join('/'));
  }
  return todo;
}
function audioFilesUnder(rel) {
  if (!exists(rel)) return [];
  const out = [];
  const walk = r => {
    for (const e of fs.readdirSync(path.join(ROOT, r), { withFileTypes: true })) {
      if (e.name.startsWith('_') || e.name.startsWith('.')) continue;
      const p = `${r}/${e.name}`;
      if (e.isDirectory()) walk(p); else if (AUDIO.test(e.name)) out.push(p);
    }
  };
  walk(rel);
  return out.sort();
}
// Length in seconds with ffprobe, cached by content hash in .cache/review/audio-dur.json; null when ffprobe is missing.
function durations(list) {
  const f = path.join(ROOT, '.cache/review/audio-dur.json');
  let cache = {};
  try { cache = JSON.parse(fs.readFileSync(f, 'utf8')); } catch (e) {}
  let dirty = false, noProbe = false;
  for (const a of list) {
    if (a.sha in cache || noProbe) continue;
    let d = null;
    try { d = +(+execFileSync('ffprobe', ['-v', 'error', '-show_entries', 'format=duration', '-of', 'csv=p=0', path.join(ROOT, a.paths[0])], { stdio: ['ignore', 'pipe', 'ignore'] }).toString().trim()).toFixed(1); if (!isFinite(d)) d = null; } catch (e) { if (e.code === 'ENOENT') { noProbe = true; continue; } }
    cache[a.sha] = d; dirty = true;
  }
  if (dirty) { fs.mkdirSync(path.dirname(f), { recursive: true }); fs.writeFileSync(f, JSON.stringify(cache)); }
  for (const a of list) a.secs = cache[a.sha] ?? null;
}
// Where the game plays a music file: MusicPlan.File in HlMusic.cs maps each MusicCue to its clip; the soundtrack README
// names the state each one is for, and the Sfx each sound file would hook to.
function audioPlays(file) {
  const name = path.posix.basename(file).replace(/\.\w+$/, '');
  const readme = exists('art/drafts/hardlight-soundtrack-2026-11-02/README.md') ? rd('art/drafts/hardlight-soundtrack-2026-11-02/README.md') : '';
  const row = readme.split('\n').find(l => l.startsWith('|') && l.includes(`${name}.mp3`));
  const cols = row ? row.split('|').map(x => x.trim()) : [];
  const music = exists('unity/Assets/Hardlight/Runtime/Feel/HlMusic.cs') ? rd('unity/Assets/Hardlight/Runtime/Feel/HlMusic.cs') : '';
  const cue = [...music.matchAll(/MusicCue\.(\w+) => "([\w-]+)"/g)].find(m => m[2] === name)?.[1];
  if (!file.startsWith(AUDIO_UNITY)) return '';
  if (/^music-/.test(name)) {
    const state = cols[2] || '';
    if (cue) return `${state ? state + ' · ' : ''}MusicCue.${cue}`;
    if (music.includes(`"HlAudio/Music/${name}"`)) return `${state ? state + ' · ' : ''}Netsight layer under the raid track`;
    return state;
  }
  if (/^sfx-/.test(name)) return cols[2] ? `Sfx ${cols[2]} (the clip bank is not filled yet; the synth plays now)` : '';
  return '';
}
function audioItems() {
  const roots = [[AUDIO_UNITY + '/Music', 'music', 'Music'], [AUDIO_UNITY + '/Sfx', 'sfx', 'SFX'], ['art/ink-proto/audio', 'ink', 'Ink prototype'], ['art', 'drafts', 'Drafts']];
  const seen = new Map(), order = [];
  for (const [dir, group, label] of roots) for (const p of audioFilesUnder(dir)) {
    const sha = crypto.createHash('sha1').update(fs.readFileSync(path.join(ROOT, p))).digest('hex');
    if (seen.has(sha)) { const a = seen.get(sha); if (!a.paths.includes(p)) a.paths.push(p); continue; }
    const a = { sha, paths: [p], group, label };
    seen.set(sha, a); order.push(a);
  }
  durations(order);
  const ids = new Set();
  return order.map(a => {
    const p = a.paths[0], base = path.posix.basename(p).replace(/\.\w+$/, '');
    const origin = { music: '', sfx: '', ink: 'ink-', drafts: 'draft-' }[a.group];
    let id = `aud-${origin}${slug(base)}`, n = 2;
    while (ids.has(id)) id = `aud-${origin}${slug(base)}-${n++}`;
    ids.add(id);
    const bytes = fs.statSync(path.join(ROOT, p)).size;
    const plays = audioPlays(p);
    const len = a.secs == null ? '' : `${Math.floor(a.secs / 60)}:${String(Math.round(a.secs % 60)).padStart(2, '0')}`;
    return {
      id, kind: 'audio', title: `${a.label} · ${base.replace(/_/g, '-')}`, status: a.label, group: a.group,
      ask: plays ? `plays: ${plays}` : '', detail: [len, `${(bytes / 1e6).toFixed(2)} MB`, a.paths.length > 1 ? `same file in: ${a.paths.slice(1).join(', ')}` : ''].filter(Boolean).join(' · '),
      source: p, audio: { served: audioAssets()[`aud-${a.sha.slice(0, 16)}`] || servedAudio(id), key: `aud-${a.sha.slice(0, 16)}`, source: p, paths: a.paths, bytes, secs: a.secs ?? null, sha: a.sha.slice(0, 8) },
      rev: hash(a.sha + a.group),
    };
  });
}

// Hashtags the page offers on each top-level item; kr0 adds or removes them (saved with the mark as `tags`).
const STOP = new Set('the and for with from that this not are was its into out has but you all one new old any per via of to in on at by an a is it be as or v1 v2 v3 r1 r2 r3 asset md glb png jpg'.split(' '));
export function suggestTags(it) {
  const t = new Set();
  const add = s => { s = slug(String(s)).replace(/-+/g, '-'); if (s && s.length > 1 && s.length < 24 && !STOP.has(s) && !/^\d+$/.test(s)) t.add(s); };
  const hay = [it.title, it.source, it.ask, it.detail, it.status, it.group, ...(it.images || []).slice(0, 3), ...(it.models || [])].join(' ');
  if (['sound', 'sheet', 'board', 'audio'].includes(it.kind) || /hardlight|\bHl[A-Z]|netsight|blackout|bandwidth|uplink|extraction/i.test(hay)) add('hardlight');
  add({ backlog: 'backlog', art: 'concept-art', canon: 'canon', lore: 'lore', text: 'text', decision: 'decision', question: 'question', sheet: 'reference', board: 'ink', sound: 'sound', audio: 'audio', gallery: 'capture', mesh: '3d' }[it.kind]);
  if (it.group && it.group !== 'other') add(it.group);
  if (it.ui) add('ui');
  for (const id of it.lore_ids || []) { const [type, name] = String(id).split('.'); if (name) add(name); add(type); }
  const m = String(it.title).match(/\b(ASSET-\d+)\b/); if (m) add(m[1]);
  const d = String(it.title).match(/^(GDD|TDD|LORE)-D\d+/); if (d) add(d[1]);
  if (!['gallery', 'text', 'decision'].includes(it.kind)) for (const w of String(it.title).replace(/ASSET-\d+/, '').split(/[^A-Za-z0-9]+/)) if (w.length > 3) add(w);
  if (/boss|juggernaut|warden/i.test(it.title + ' ' + (it.ask || ''))) add('boss');
  return [...t].slice(0, 6);
}

// Which thread gets kr0's marks on an item: review/threads.json, first rule whose pattern matches the item id
// (or its parent's). No match: the coordinator routes it.
export function owners() {
  if (!exists('review/threads.json')) return { threads: [], fallback: null };
  const t = JSON.parse(rd('review/threads.json'));
  return { threads: (t.threads || []).map(x => ({ ...x, re: x.match.map(m => new RegExp(m)) })), fallback: t.fallback || null };
}
export function ownerOf(id, o = owners()) {
  const hit = o.threads.find(t => t.re.some(r => r.test(id)));
  return hit ? { thread: hit.thread, title: hit.title } : o.fallback;
}

// ---------- video: .mp4/.webm/.gif on an item (`videos`, or listed in `images`) ----------
// Served like audio: one webm (VP9, Opus when it has sound, max 1280 px wide) per unique file at
// .cache/review/vid-up/vid-<sha1 16>.webm; review/assets.json maps vid-<sha1 16> -> the url the upload returned.
const VIDEO = /\.(mp4|webm|gif)$/i;
const vidKey = p => 'vid-' + crypto.createHash('sha1').update(fs.readFileSync(path.join(ROOT, p))).digest('hex').slice(0, 16);
export function videoUploads(items, assets) {
  const dir = path.join(ROOT, '.cache/review/vid-up'); fs.mkdirSync(dir, { recursive: true });
  const todo = [], seen = new Set();
  for (const p of [...new Set(items.flatMap(i => i.videos || []))]) {
    if (!exists(p)) continue;
    const key = vidKey(p);
    if (assets[key] || seen.has(key)) continue; seen.add(key);
    const f = path.join(dir, key + '.webm');
    if (!fs.existsSync(f)) {
      const gif = /\.gif$/i.test(p);
      const sound = !gif && (() => { try { return execFileSync('ffprobe', ['-v', 'error', '-select_streams', 'a', '-show_entries', 'stream=index', '-of', 'csv=p=0', path.join(ROOT, p)]).toString().trim() !== ''; } catch { return false; } })();
      const args = ['-v', 'error', '-y', '-t', '120', '-i', path.join(ROOT, p), '-vf', gif ? "scale='min(1280,iw)':-2:flags=lanczos,format=yuv420p" : "scale='min(1280,iw)':-2", '-c:v', 'libvpx-vp9', '-b:v', '1.2M', '-deadline', 'good', '-cpu-used', '4', ...(sound ? ['-c:a', 'libopus', '-b:a', '96k'] : ['-an']), f];
      try { execFileSync('ffmpeg', args); } catch { fs.rmSync(f, { force: true }); continue; }
    }
    todo.push(path.relative(ROOT, f).split(path.sep).join('/'));
  }
  return todo;
}

// Decisions and questions only: what the slim desk (tools/review/calls.mjs) needs; reads no art, so it runs in a sparse checkout.
export function collectCalls() { return [...decisionItems(), ...questionItems(), ...referenceItems()].filter(i => i.kind === 'decision' || i.kind === 'question'); }

export function collect({ caps = true } = {}) {
  const o = owners();
  const items = [...artItems(loadArt(), caps), ...loreItems(), ...textItems(), ...decisionItems(), ...questionItems(), ...referenceItems(), ...galleryItems(caps), ...meshItems(), ...audioItems(), ...backlogItems()];
  for (const it of items) if (!it.parent) { it.tags_suggested = suggestTags(it); it.owner = ownerOf(it.id, o); }
  const byId = new Map(items.map(i => [i.id, i]));
  for (const it of items) if (it.parent) it.owner = byId.get(it.parent)?.owner || null;
  // Videos: .mp4/.webm/.gif entries in `images` move to `videos` (served as webm, never as images).
  for (const it of items) {
    const all = it.images || [];
    if (all.some(p => VIDEO.test(p)) || (it.videos || []).length) {
      it.videos = [...new Set([...(it.videos || []), ...all.filter(p => VIDEO.test(p))])];
      it.images = all.filter(p => !VIDEO.test(p));
    }
  }
  const marks = readMarks();
  for (const it of items) {
    const m = marks[it.id];
    it.transcribed = m && m.rev === it.rev ? m : null;
  }
  return items;
}

export function readMarks() {
  return exists('review/marks.json') ? JSON.parse(rd('review/marks.json')).marks || {} : {};
}

// ---------- thumbnails (Pillow; cached in .cache/review/thumbs) ----------
function thumbs(files, width = 560, quality = 70, asFiles = false) {
  const cache = path.join(ROOT, '.cache/review/thumbs');
  fs.mkdirSync(cache, { recursive: true });
  const jobs = [], out = {};
  for (const f of files) {
    const st = fs.statSync(path.join(ROOT, f));
    const key = path.join(cache, hash(f + st.size + width + (quality === 70 ? '' : 'q' + quality)) + '.jpg');
    out[f] = key;
    if (!fs.existsSync(key)) jobs.push([path.join(ROOT, f), key]);
  }
  if (jobs.length) {
    const py = `import sys,json\nfrom PIL import Image\nfor s,d in json.load(sys.stdin):\n  im=Image.open(s).convert('RGB'); im.thumbnail((${width},${width}*2)); im.save(d,'JPEG',quality=${quality},optimize=True)`;
    execFileSync(process.platform === 'win32' ? 'python' : 'python3', ['-I', '-c', py], { input: JSON.stringify(jobs) });
  }
  if (asFiles) return out;
  for (const f of files) out[f] = 'data:image/jpeg;base64,' + fs.readFileSync(out[f]).toString('base64');
  return out;
}

// The parts of the page data both the artifact build and the Project Desk use (no images, no items).
export function deskMeta() {
  const commit = (() => { try { return execFileSync('git', ['rev-parse', '--short', 'HEAD'], { cwd: ROOT, stdio: ['ignore', 'pipe', 'ignore'] }).toString().trim(); } catch (e) { return ''; } })();
  // The project view: BOARD.md sections, verbatim markdown (the page renders tables, bullets, bold and code).
  const board = exists('BOARD.md') ? rd('BOARD.md') : '';
  const project = board.split(/^## /m).slice(1).map(sec => ({ title: sec.split('\n')[0].trim(), md: sec.split('\n').slice(1).join('\n').trim() }))
    .filter(x => /^(Goal|In flight|Open for kr0|Last 5 decisions)/.test(x.title));
  return { commit, project, threads: JSON.parse(exists('review/threads.json') ? rd('review/threads.json') : '{}'), built: new Date().toISOString().slice(0, 16).replace('T', ' ') + 'Z', board: boardRows(), kinds: KINDS, library: JSON.parse(rd('review/library.json')).links };
}

// page.html with the data object and the synth inlined (the same page for the artifact and the Project Desk).
export function renderPage(data) {
  return rd('tools/review/page.html').replace('/*__SYNTH__*/', () => rd('tools/review/synth.js')).replace('/*__DATA__*/null', () => JSON.stringify(data).replace(/</g, '\\u003c'));
}

// The Project Desk's data (tools/desk/server.mjs): the same items, ids and rev, but every image (no caps) and every
// file referenced by URL under /media/ (originals, ?w= thumbnails), nothing inlined, no page budget. Read only in M1:
// kr0's submitted marks come from review/marks.json (D.marks); nothing is written.
export function buildData({ images = 'urls', media = '/media/' } = {}) {
  if (images !== 'urls') throw new Error('buildData: only images "urls" (the artifact build inlines in build())');
  const items = collect({ caps: false });
  const u = p => media + p.split('/').map(encodeURIComponent).join('/');
  const imgs = {}, gimgs = {}, full = {};
  for (const it of items) for (const p of it.images || []) {
    if (it.kind === 'gallery') gimgs[p] ??= u(p) + '?w=320'; else imgs[p] ??= u(p) + '?w=640';
    full[p] = u(p);
  }
  const models = [...new Set(items.flatMap(i => i.models || []))];
  for (const it of items) if (it.kind === 'audio') {
    const p = it.audio.paths.find(x => x.startsWith('art/')) || it.audio.source;
    it.audio.served = u(p);
  }
  return { ...deskMeta(), mode: 'server', readonly: true, pending: 0, sync: null, notify: null, items, imgs, gimgs, full, served: Object.fromEntries(models.map(p => [p, u(p)])), audioServed: items.filter(i => i.kind === 'audio').map(i => i.audio.served), vids: Object.fromEntries([...new Set(items.flatMap(i => i.videos || []))].map(p => [p, u(p)])), marks: readMarks() };
}

async function build() {
  const items = collect();
  const outDir = path.join(ROOT, '.cache/review');
  fs.mkdirSync(outDir, { recursive: true });
  fs.writeFileSync(path.join(outDir, 'items.json'), JSON.stringify({ built: new Date().toISOString(), items }, null, 1));
  // Images. Review images (everything but the gallery) are served full size from the desk's asset store:
  // the build prepares each one once (long side 2400 px, JPEG q88) as .cache/review/up/<key>.jpg, where key is
  // the hash of the source file, and review/assets.json maps key -> the url the upload returned. Images not
  // uploaded yet fall back to an inline thumbnail until the next sync uploads them (see review/README.md, Sync).
  const assetsMan = exists('review/assets.json') ? JSON.parse(rd('review/assets.json')).assets || {} : {};
  const big = [...new Set(items.filter(i => i.kind !== 'gallery').flatMap(i => i.images || []))];
  const gal = [...new Set(items.filter(i => i.kind === 'gallery').flatMap(i => i.images))];
  const keyOf = f => 'rd-' + crypto.createHash('sha1').update(fs.readFileSync(path.join(ROOT, f))).digest('hex').slice(0, 16);
  const keys = Object.fromEntries(big.map(f => [f, keyOf(f)]));
  const full = {}, pending = [];
  const prepped = thumbs(big.filter(f => !assetsMan[keys[f]]), 2400, 88, true);
  const upDir = path.join(outDir, 'up');
  fs.mkdirSync(upDir, { recursive: true });
  for (const f of big) {
    if (assetsMan[keys[f]]) { full[f] = assetsMan[keys[f]]; continue; }
    const dest = path.join(upDir, keys[f] + '.jpg');
    if (!fs.existsSync(dest)) fs.copyFileSync(prepped[f], dest);
    pending.push(path.relative(ROOT, dest).split(path.sep).join('/'));
  }
  const uniq = [...new Set(pending)];
  fs.writeFileSync(path.join(outDir, 'upload.json'), JSON.stringify({ batches: Array.from({ length: Math.ceil(uniq.length / 25) }, (_, i) => uniq.slice(i * 25, i * 25 + 25)) }, null, 1));
  // Inline thumbnails: only for review images still waiting for upload, and the gallery (browse-only; too many
  // files to host one by one). The gallery takes the page budget, as large as fits.
  const imgs = thumbs(big.filter(f => !full[f]), 320, 65);
  const BUDGET = +(process.env.REVIEW_IMG_BUDGET || 14.2e6) - JSON.stringify(imgs).length;
  const STEPS = [[400, 74], [360, 72], [320, 70], [280, 66], [240, 62], [220, 58], [200, 54], [180, 50]];
  let gimgs;
  for (const [w, q] of STEPS) {
    gimgs = thumbs(gal.filter(f => !full[f]), w, q);
    const bytes = JSON.stringify(gimgs).length;
    if (bytes <= BUDGET) { console.log(`review: gallery thumbnails ${w}px q${q} (${(bytes / 1e6).toFixed(1)} MB)`); break; }
  }
  // Game UI now: the newest screen set at full size, published as image files next to the page (not inlined).
  const fullSrc = thumbs([...new Set(items.filter(i => i.current).flatMap(i => i.images))].filter(f => !full[f]), 1600, 82, true);
  for (const [f, cached] of Object.entries(fullSrc)) {
    const served = 'shots/' + f.replace(/^art\//, '').replace(/\.(png|jpe?g|webp)$/i, '.jpg');
    fs.mkdirSync(path.dirname(path.join(outDir, 'files', served)), { recursive: true });
    fs.copyFileSync(cached, path.join(outDir, 'files', served));
    full[f] = served;
  }
  const desk = exists('review/desk.json') ? JSON.parse(rd('review/desk.json')) : {};
  const models = [...new Set(items.flatMap(i => i.models || []))];
  // Artifacts do not serve .glb, so each model is published as the same glTF in its JSON form (buffers embedded)
  // at <path>.gltf.json (see servedModel); the page's viewer loads that.
  const manifest = models.map(p => {
    const out = path.join(outDir, 'files', servedModel(p));
    fs.mkdirSync(path.dirname(out), { recursive: true });
    const src = fs.readFileSync(path.join(ROOT, p));
    fs.writeFileSync(out, /\.glb$/i.test(p) ? glbToGltfJson(shrinkGlb(src)) : src);
    return { path: p, served: servedModel(p), source: path.relative(ROOT, out).split(path.sep).join('/'), bytes: fs.statSync(out).size, sha: hash(Buffer.concat([src, Buffer.from(SHRINK)])) };
  });
  fs.writeFileSync(path.join(outDir, 'models.json'), JSON.stringify(manifest, null, 1));
  // Audio is published as the files themselves at audio/<item id>.mp3 (never inlined; the page stays under 16 MB).
  const audioMan = items.filter(i => i.kind === 'audio' && !/^(https:|\/)/.test(i.audio.served)).map(i => ({ served: i.audio.served, source: i.audio.source, bytes: i.audio.bytes, sha: i.audio.sha, id: i.id }));
  const audUp = audioUploads(items);
  fs.writeFileSync(path.join(outDir, 'audio-upload.json'), JSON.stringify({ batches: Array.from({ length: Math.ceil(audUp.length / 25) }, (_, i) => audUp.slice(i * 25, i * 25 + 25)) }, null, 1));
  fs.writeFileSync(path.join(outDir, 'audio.json'), JSON.stringify(audioMan, null, 1));
  // Videos are never inlined: served from the asset store once uploaded (vids: path -> url), else a note on the card.
  const vidAssets = exists('review/assets.json') ? JSON.parse(rd('review/assets.json')).assets || {} : {};
  const vids = {};
  for (const p of new Set(items.flatMap(i => i.videos || []))) if (exists(p) && vidAssets[vidKey(p)]) vids[p] = vidAssets[vidKey(p)];
  const vidUp = videoUploads(items, vidAssets);
  fs.writeFileSync(path.join(outDir, 'video-upload.json'), JSON.stringify({ batches: Array.from({ length: Math.ceil(vidUp.length / 25) }, (_, i) => vidUp.slice(i * 25, i * 25 + 25)) }, null, 1));
  // The lore agent's corpus: the same chunks the RAG searches (tools/rag), published next to the page as rag/chunks.json.
  const rag = await import('../rag/lib.mjs');
  const chunks = rag.buildChunks().map(c => ({ i: c.chunk_id, h: c.heading || '', t: String(c.text).slice(0, 1800), p: c.path, k: c.kind, s: c.status || '', id: c.lore_id || '' }));
  const syn = exists('tools/rag/synonyms.json') ? JSON.parse(rd('tools/rag/synonyms.json')).groups || [] : [];
  fs.mkdirSync(path.join(outDir, 'files/rag'), { recursive: true });
  fs.writeFileSync(path.join(outDir, 'files/rag/chunks.json'), JSON.stringify({ built: new Date().toISOString(), chunks, synonyms: syn }));
  const data = { ...deskMeta(), pending: uniq.length, sync: desk.sync || null, items, imgs, gimgs, notify: desk.notify || null, full, served: Object.fromEntries(manifest.map(m => [m.path, m.served])), audioServed: audioMan.map(a => a.served), vids };
  const html = renderPage(data);
  fs.writeFileSync(path.join(outDir, 'dashboard.html'), html);
  const mb = (Buffer.byteLength(html) / 1e6).toFixed(1);
  console.log(`review: ${items.length} items (${Object.keys(KINDS).map(k => `${k} ${items.filter(i => i.kind === k).length}`).join(', ')}), page ${mb} MB -> .cache/review/dashboard.html`);
  console.log(`review: ${uniq.length} review images to upload (${Math.ceil(uniq.length / 25)} batches in .cache/review/upload.json), ${Object.keys(full).length} served from the asset store`);
  console.log(`review: ${audioMan.length} audio files (${(audioMan.reduce((s, a) => s + a.bytes, 0) / 1e6).toFixed(1)} MB) in .cache/review/audio.json; published as files at audio/<id>.mp3, not inlined`);
  console.log(`review: ${vidUp.length} videos to upload (.cache/review/video-upload.json), ${Object.keys(vids).length} served from the asset store`);
  console.log(`review: ${models.length} 3D models (${(manifest.reduce((s, m) => s + m.bytes, 0) / 1e6).toFixed(1)} MB as glTF JSON) in .cache/review/models.json; publish new or changed ones in files as {served: source}`);
}

function list() {
  const items = collect();
  for (const k of Object.keys(KINDS)) {
    const list = items.filter(i => i.kind === k && (!i.parent || i.transcribed));
    if (k === 'backlog') list.splice(0, list.length, ...list.filter(i => i.transcribed));   // 90 rows: only the ones kr0 marked
    if (!list.length || k === 'canon' || k === 'gallery' || k === 'mesh') continue;
    console.log(`\n## ${KINDS[k].label} (${list.length})`);
    for (const i of list) console.log(`- ${i.id}  ${i.title}${i.transcribed ? `  [kr0: ${i.transcribed.mark || ''} ${i.transcribed.note ? '"' + clip(i.transcribed.note, 80) + '"' : ''}]` : ''}  (${i.source})`);
  }
}

function check() {
  const errs = [];
  const q = JSON.parse(rd('review/questions.json'));
  const ids = new Set();
  for (const i of q.items || []) {
    if (!/^q-[a-z0-9-]+$/.test(i.id || '')) errs.push(`questions.json: bad id ${i.id}`);
    if (ids.has(i.id)) errs.push(`questions.json: duplicate id ${i.id}`); ids.add(i.id);
    for (const k of ['title', 'ask', 'from', 'added', 'status']) if (!i[k]) errs.push(`questions.json ${i.id}: missing ${k}`);
    if (i.status && !['open', 'answered', 'dropped'].includes(i.status)) errs.push(`questions.json ${i.id}: status must be open|answered|dropped`);
    if (i.status === 'answered' && !i.answer) errs.push(`questions.json ${i.id}: answered needs answer`);
    if (i.options && (!Array.isArray(i.options) || i.options.length > 4)) errs.push(`questions.json ${i.id}: options is a list of at most 4`);
  }
  for (const [id, m] of Object.entries(readMarks())) {
    if (!m.rev || !m.at) errs.push(`marks.json ${id}: needs rev and at`);
    if (m.tags && (!Array.isArray(m.tags) || m.tags.some(t => !/^[a-z0-9-]{1,32}$/.test(t)))) errs.push(`marks.json ${id}: tags are lowercase words (a-z, 0-9, -)`);
  }
  if (exists('review/threads.json')) { const t = JSON.parse(rd('review/threads.json')); for (const x of t.threads || []) { if (!/^cmsg_/.test(x.thread || '')) errs.push(`threads.json: ${x.title}: thread must be a cmsg_ id`); for (const m of x.match || []) try { new RegExp(m); } catch (e) { errs.push(`threads.json: bad pattern ${m}`); } } }
  if (exists('review/desk.json')) { const d = JSON.parse(rd('review/desk.json')); if (d.notify && !/^trig_/.test(d.notify.trigger_id || '')) errs.push('desk.json: notify.trigger_id must be a trig_ id'); }
  JSON.parse(rd('review/library.json'));
  const seen = new Set();
  for (const i of collect()) { if (seen.has(i.id)) errs.push(`duplicate item id ${i.id}`); seen.add(i.id); }
  for (const i of collect()) for (const p of i.videos || []) if (!VIDEO.test(p)) errs.push(`${i.id}: video ${p} must be .mp4, .webm or .gif`); else if (!exists(p)) errs.push(`${i.id}: missing video ${p}`);
  { const q = JSON.parse(rd('review/questions.json')); for (const i of q.items) { if (i.videos && !Array.isArray(i.videos)) errs.push(`question ${i.id}: videos must be a list`); for (const p of Array.isArray(i.videos) ? i.videos : []) if (!VIDEO.test(p)) errs.push(`question ${i.id}: video ${p} must be .mp4, .webm or .gif`); else if (!exists(p)) errs.push(`question ${i.id}: missing video ${p}`); } }
  const aud = collect().filter(i => i.kind === 'audio'), served = new Set();
  for (const a of aud) {
    if (!/^aud-[a-z0-9-]+$/.test(a.id)) errs.push(`audio ${a.id}: bad id`);
    if (served.has(a.audio.served)) errs.push(`audio ${a.id}: duplicate served path ${a.audio.served}`); served.add(a.audio.served);
    for (const p of a.audio.paths) if (!exists(p)) errs.push(`audio ${a.id}: missing ${p}`);
    if (a.audio.bytes > 16e6) errs.push(`audio ${a.id}: over the 16 MiB file limit`);
  }
  if (!aud.length) errs.push('audio: no audio items found (unity HlAudio, art/ink-proto/audio)');
  if (errs.length) { console.error(errs.join('\n')); process.exit(1); }
  console.log(`review: ok (${seen.size} items, ${aud.length} audio)`);
}

// The sync plan (after build): what this publish must send. review/published.json remembers which model files
// the desk already serves (served path -> sha), so a fresh container sends only new or changed ones.
function plan() {
  const out = path.join(ROOT, '.cache/review');
  const pub = exists('review/published.json') ? JSON.parse(rd('review/published.json')).models || {} : {};
  const models = JSON.parse(fs.readFileSync(path.join(out, 'models.json'), 'utf8'));
  const audio = JSON.parse(fs.readFileSync(path.join(out, 'audio.json'), 'utf8'));
  const pubAudio = exists('review/published.json') ? JSON.parse(rd('review/published.json')).audio || {} : {};
  const files = {};
  // A version holds at most 256 MiB and 16 MiB a file: models that would pass either limit are left out (listed).
  let total = models.filter(m => pub[m.served] === m.sha).reduce((s, m) => s + m.bytes, 0) + 20e6;
  const skipped = [], skippedAudio = [];
  // Audio first (small, and kr0 asked to listen): it counts against the version even when already served.
  total += audio.filter(a => pubAudio[a.served] === a.sha).reduce((s, a) => s + a.bytes, 0);
  for (const a of audio) if (pubAudio[a.served] !== a.sha) {
    if (a.bytes > 16e6 || total + a.bytes > 262e6) { skippedAudio.push(a.served); continue; }
    files[a.served] = a.source; total += a.bytes;
  }
  for (const m of models) if (pub[m.served] !== m.sha) {
    if (m.bytes > 16e6 || total + m.bytes > 262e6) { skipped.push(m.served); continue; }
    files[m.served] = m.source; total += m.bytes;
  }
  // Served models that left the set (retired, or their .glb dropped from art/) are removed from the version (null).
  const live = new Set(models.map(m => m.served));
  const removed = Object.keys(pub).filter(k => !live.has(k));
  for (const k of removed) files[k] = null;
  files['rag/chunks.json'] = '.cache/review/files/rag/chunks.json';
  const walk = d => { for (const e of fs.readdirSync(d, { withFileTypes: true })) { const f = path.join(d, e.name); if (e.isDirectory()) walk(f); else files[path.relative(path.join(out, 'files'), f).split(path.sep).join('/')] = path.relative(ROOT, f).split(path.sep).join('/'); } };
  if (fs.existsSync(path.join(out, 'files/shots'))) walk(path.join(out, 'files/shots'));
  const up = JSON.parse(fs.readFileSync(path.join(out, 'upload.json'), 'utf8')).batches;
  const vup = fs.existsSync(path.join(out, 'video-upload.json')) ? JSON.parse(fs.readFileSync(path.join(out, 'video-upload.json'), 'utf8')).batches : [];
  const aup = fs.existsSync(path.join(out, 'audio-upload.json')) ? JSON.parse(fs.readFileSync(path.join(out, 'audio-upload.json'), 'utf8')).batches : [];
  // One publish sends at most 64 MB: the page goes with publish-files.json; the rest follow as publish-files-2.json, ...
  const batches = [{}]; let used = 0;
  // removals (null) go first, so the first publish frees room before anything is added
  for (const [k, v] of Object.entries(files).sort((a, b) => (a[1] === null ? 0 : 1) - (b[1] === null ? 0 : 1))) {
    const b = v ? fs.statSync(path.join(ROOT, v)).size : 0;
    if (used + b > 48e6 && Object.keys(batches.at(-1)).length) { batches.push({}); used = 0; }
    batches.at(-1)[k] = v; used += b;
  }
  for (const f of fs.readdirSync(out)) if (/^publish-files(-\d+)?\.json$/.test(f)) fs.rmSync(path.join(out, f));
  batches.forEach((b, i) => fs.writeFileSync(path.join(out, i ? `publish-files-${i + 1}.json` : 'publish-files.json'), JSON.stringify(b, null, 1)));
  const mb = (fs.statSync(path.join(out, 'dashboard.html')).size / 1e6).toFixed(1);
  console.log(`
Review Desk sync plan (${JSON.parse(rd('review/desk.json')).url})
1. Upload ${up.reduce((s, b) => s + b.length, 0)} new images in ${up.length} batch(es) of up to 25: Artifact publish with url, asset: true,
   file_paths = each batch in .cache/review/upload.json. Write every {file, url} the results give to a JSON list
   and run: npm run review:assets -- <that file>; then npm run review:build again (the page now serves them).
   Audio: upload the ${aup.reduce((s, b) => s + b.length, 0)} .webm files in .cache/review/audio-upload.json the same way (record them with
   review:assets too); until then those tracks are published as mp3 files below, if they fit.
   Video: upload the ${vup.reduce((s, b) => s + b.length, 0)} .webm files in .cache/review/video-upload.json the same way (review:assets records them);
   until then a card shows "Video not on the desk yet".${vup.flat().length ? '\n   ' + vup.flat().join('\n   ') : ''}
2. Publish .cache/review/dashboard.html (${mb} MB) to the desk url with files = .cache/review/publish-files.json
   (${Object.keys(batches[0]).length} files; models and audio only when new or changed). Read the desk first if this session has not.${batches.length > 1 ? `
   Then publish the same page again to the same url with files = publish-files-2.json${batches.length > 2 ? ` ... publish-files-${batches.length}.json, one publish each` : ''} (64 MB per publish).` : ''}${removed.length ? `
   Removes ${removed.length} retired model file(s) (null in files): ${removed.join(', ')}` : ''}
   Capabilities: omit to keep them (the desk declares db, mcp, sample, assets).
3. node tools/review/build.mjs published   (records the models now served), then commit review/assets.json and
   review/published.json to main.
Totals: version about ${(total / 1e6).toFixed(0)} MB of the 262 MB cap (audio ${(audio.reduce((s, a) => s + a.bytes, 0) / 1e6).toFixed(1)} MB in ${audio.length} files, ${audio.filter(a => pubAudio[a.served] !== a.sha).length} to send; models; 20 MB reserved for the rest).${skippedAudio.length ? `\nNot served (audio, over the version limit): ${skippedAudio.join(', ')}` : ''}${skipped.length ? `\nNot served (over the 16 MiB file or 256 MiB version limit; retire old models to make room): ${skipped.join(', ')}` : ''}`);
}

function published() {
  const models = JSON.parse(fs.readFileSync(path.join(ROOT, '.cache/review/models.json'), 'utf8'));
  const p = path.join(ROOT, 'review/published.json');
  const cur = fs.existsSync(p) ? JSON.parse(fs.readFileSync(p, 'utf8')) : { _how: 'Model and audio files the Review Desk serves (served path -> source sha), so a sync sends only new or changed ones. Written by `node tools/review/build.mjs published` after a publish.', models: {} };
  // Only what the last plan sent (publish-files.json), so models left out stay unserved.
  const dir = path.join(ROOT, '.cache/review');
  const sent = Object.assign({}, ...fs.readdirSync(dir).filter(f => /^publish-files(-\d+)?\.json$/.test(f)).map(f => JSON.parse(fs.readFileSync(path.join(dir, f), 'utf8'))));
  for (const m of models) if (sent[m.served]) cur.models[m.served] = m.sha;
  for (const [k, v] of Object.entries(sent)) if (v === null) delete cur.models[k];
  const audio = JSON.parse(fs.readFileSync(path.join(ROOT, '.cache/review/audio.json'), 'utf8'));
  cur.audio = cur.audio || {};
  for (const a of audio) if (sent[a.served]) cur.audio[a.served] = a.sha;
  fs.writeFileSync(p, JSON.stringify(cur, null, 2) + '\n');
  console.log(`review: ${Object.keys(cur.models).length} served models and ${Object.keys(cur.audio).length} served audio files recorded in review/published.json`);
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  const cmd = process.argv[2] || 'list';
  const fn = { build, list, check, plan, published }[cmd];
  if (!fn) { console.error('usage: build.mjs build|list|check|plan|published'); process.exit(2); }
  await fn();
}
