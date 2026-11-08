// The review queue: everything waiting on kr0's marks, in one place.
//
//   npm run review:list            -> prints the open items (what an agent reads)
//   npm run review:build           -> writes .cache/review/items.json and .cache/review/dashboard.html
//                                     (the page Claude publishes to the Review Desk artifact)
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
// An item leaves the queue when its source changes state (spec -> canon, lore out of _proposed, row Accepted,
// question answered). kr0's marks live in the page (db collection `marks`, doc id = item id) and are
// transcribed into review/marks.json by tools/review/apply.mjs. See review/README.md.
import { pathToFileURL } from 'node:url';
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import { execFileSync } from 'node:child_process';
import { ROOT, loadLore, loadContent, loadArt, splitFrontMatter } from '../rag/lib.mjs';

const rd = p => fs.readFileSync(path.join(ROOT, p), 'utf8').split(String.fromCharCode(13)).join('');
const exists = p => fs.existsSync(path.join(ROOT, p));
const hash = s => crypto.createHash('sha1').update(String(s)).digest('hex').slice(0, 8);
const slug = s => String(s).toLowerCase().replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '').slice(0, 48);
const clip = (s, n = 420) => { s = String(s || '').replace(/\s+/g, ' ').trim(); return s.length > n ? s.slice(0, n - 1) + '…' : s; };
const IMG = /\.(png|jpe?g|webp)$/i;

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
  gallery:  { label: 'All art',     options: ['ok', 'fix', 'retire'] },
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

function artItems(art) {
  const out = [];
  for (const a of art) {
    if (a.art_status === 'canon' || a.art_status === 'retired') {
      if (a.art_status === 'canon') out.push({
        id: `canon-${slug(a.asset_id)}`, kind: 'canon', title: `${a.asset_id} ${a.name}`, ask: clip(a.look, 300),
        source: a.path, images: a.canon.filter(IMG.test.bind(IMG)), rounds: [], lore_ids: a.lore_ids,
        page: a.reference || '', rev: hash(a.canon.join()), group: canonGroup(a), ui: isUiAsset(a),
      });
      continue;
    }
    const rounds = roundsOf(a.asset_id);
    const images = rounds.flatMap(r => r.files).slice(0, 10);
    out.push({
      id: `art-${slug(a.asset_id)}`, kind: 'art', title: `${a.asset_id} ${a.name}`, status: a.art_status,
      ask: images.length ? `Keep makes it canon (star the images to keep). Fix starts a new run with your note.` : `No drafts yet (status ${a.art_status}). Mark drop to retire the spec, or note what you want.`,
      detail: clip(a.look || a.why, 420), last: lastMark(a.marks), source: a.path, lore_ids: a.lore_ids,
      images, rounds: rounds.map(r => ({ round: r.round, n: r.files.length })), rev: hash(images.join() + a.art_status), ui: isUiAsset(a),
    });
  }
  return out;
}

function loreItems() {
  return loadLore().filter(e => e.path.startsWith('lore/_proposed/') && e.fm?.id).map(e => ({
    id: `lore-${slug(e.fm.id)}`, kind: 'lore', title: `${e.fm.name || e.fm.id}`, status: e.fm.status || 'proposed',
    ask: `Accept makes \`${e.fm.id}\` canon (moves it out of _proposed).`, detail: clip(e.fm.summary, 300),
    body: clip(e.body, 900), source: e.path, lore_ids: [e.fm.id], from: clip(e.fm.source, 120), rev: hash(e.body + JSON.stringify(e.fm)),
  }));
}

function textItems() {
  const by = new Map();
  for (const c of loadContent()) {
    if (!c.path.startsWith('content/text/_proposed/') || c.path.includes('.candidates.')) continue;
    if (!by.has(c.path)) by.set(c.path, []);
    by.get(c.path).push(c);
  }
  return [...by].map(([p, lines]) => ({
    id: `text-${slug(path.basename(p, '.yaml'))}`, kind: 'text', title: path.basename(p, '.yaml'), status: 'proposed',
    ask: 'Accept moves these lines out of _proposed. Change: say which line and how.',
    lines: lines.slice(0, 12).map(l => ({ id: l.id, who: l.speaker || l.kind || '', context: clip(l.context, 140), text: clip(l.text, 600) })),
    source: p, lore_ids: [...new Set(lines.flatMap(l => l.grounded_in || []))], rev: hash(rd(p)),
  }));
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
    id: i.id, kind: 'question', title: i.title, ask: i.ask, options: i.options || [], links: i.links || [],
    from: i.from, source: 'review/questions.json', rev: hash(i.ask + (i.options || []).join()),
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

function galleryItems() {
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
  return [...dirs].sort((a, b) => a[0].localeCompare(b[0])).map(([dir, files]) => {
    files.sort();
    const cap = dir.includes('/sprites/') ? 1 : 24;
    const images = files.slice(0, cap);
    return {
      id: `gal-${slug(dir.slice(4))}`, kind: 'gallery', title: dir, ask: '', images, more: files.length - images.length,
      source: dir, rev: hash(dir + images.join() + files.length), group: galleryGroup(dir),
    };
  });
}

export function collect() {
  const items = [...artItems(loadArt()), ...loreItems(), ...textItems(), ...decisionItems(), ...questionItems(), ...referenceItems(), ...galleryItems()];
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
function thumbs(files, width = 560, quality = 70) {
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
  for (const f of files) out[f] = 'data:image/jpeg;base64,' + fs.readFileSync(out[f]).toString('base64');
  return out;
}

function build() {
  const items = collect();
  const outDir = path.join(ROOT, '.cache/review');
  fs.mkdirSync(outDir, { recursive: true });
  fs.writeFileSync(path.join(outDir, 'items.json'), JSON.stringify({ built: new Date().toISOString(), items }, null, 1));
  const gw = +(process.env.GALLERY_WIDTH || 220), gq = +(process.env.GALLERY_QUALITY || 55);
  const big = items.filter(i => i.kind !== 'gallery').flatMap(i => i.images || []);
  const imgs = thumbs([...new Set(big)]);
  // gallery images only in the small map (a few also appear in the big one, as the lightbox needs)
  const gimgs = thumbs([...new Set(items.filter(i => i.kind === 'gallery').flatMap(i => i.images))], gw, gq);
  const library = JSON.parse(rd('review/library.json')).links;
  for (const it of items) if (it.kind === 'gallery' && it.group === 'ui') it.ui = true;
  const data = { built: new Date().toISOString().slice(0, 16).replace('T', ' ') + 'Z', board: boardRows(), kinds: KINDS, items, imgs, gimgs, library };
  const tpl = rd('tools/review/page.html');
  const html = tpl.replace('/*__SYNTH__*/', () => rd('tools/review/synth.js')).replace('/*__DATA__*/null', () => JSON.stringify(data).replace(/</g, '\\u003c'));
  fs.writeFileSync(path.join(outDir, 'dashboard.html'), html);
  const mb = (Buffer.byteLength(html) / 1e6).toFixed(1);
  console.log(`review: ${items.length} items (${Object.keys(KINDS).map(k => `${k} ${items.filter(i => i.kind === k).length}`).join(', ')}), page ${mb} MB -> .cache/review/dashboard.html`);
}

function list() {
  const items = collect();
  for (const k of Object.keys(KINDS)) {
    const list = items.filter(i => i.kind === k);
    if (!list.length || k === 'canon' || k === 'gallery') continue;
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
  for (const [id, m] of Object.entries(readMarks())) if (!m.rev || !m.at) errs.push(`marks.json ${id}: needs rev and at`);
  JSON.parse(rd('review/library.json'));
  const seen = new Set();
  for (const i of collect()) { if (seen.has(i.id)) errs.push(`duplicate item id ${i.id}`); seen.add(i.id); }
  if (errs.length) { console.error(errs.join('\n')); process.exit(1); }
  console.log(`review: ok (${seen.size} items)`);
}

if (import.meta.url === pathToFileURL(process.argv[1]).href) {
  const cmd = process.argv[2] || 'list';
  const fn = { build, list, check }[cmd];
  if (!fn) { console.error('usage: build.mjs build|list|check'); process.exit(2); }
  fn();
}
