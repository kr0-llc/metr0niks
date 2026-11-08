// One-off import: the old "Hardlight Reference Sheets" artifact (https://claude.ai/artifact/F8uDKj1rCLpBJydcgUmspU)
// -> review/reference.json (sheets, ink/original boards, sounds, questions) so the Review Desk can show them.
// Kept for provenance. Usage: node tools/review/import-reference.mjs <old-page.html with base64 stripped>
// Ids are copied exactly from the old page so kr0's old marks (doc id = item id) carry over unchanged.
// The old synth (HL IIFE) lives in tools/review/synth.js.
import fs from 'node:fs';
import path from 'node:path';
import { ROOT, loadArt } from '../rag/lib.mjs';

const src = process.argv[2];
if (!src) { console.error('usage: node tools/review/import-reference.mjs <stripped.html>'); process.exit(2); }
const html = fs.readFileSync(src, 'utf8');
const exists = p => fs.existsSync(path.join(ROOT, p));
const IMG = /\.(png|jpe?g|webp)$/i;
const unent = s => s.replace(/&#9654;/g, '').replace(/&amp;/g, '&').replace(/&lt;/g, '<').replace(/&gt;/g, '>').replace(/&quot;/g, '"').replace(/&#0?39;|&apos;/g, "'");
const text = s => unent(s.replace(/<br\s*\/?>/g, ' ').replace(/<[^>]+>/g, '')).replace(/\s+/g, ' ').trim();
const missing = [];
// Files moved since the old page: kept boards went to <dir>/canon/, dropped ones to <dir>/_retired/ (shown so the mark still has its picture).
const moved = p => { const d = path.posix.dirname(p), b = path.posix.basename(p);
  return [p, `${d}/canon/${b}`, `${d}/_retired/${b}`, `${d}/canon/_retired/${b}`].find(exists); };
const keepExisting = (paths, what) => paths.map(p => moved(p) || (missing.push(`${what}: ${p}`), null)).filter(Boolean);

// ---- sheets ----
const art = new Map(loadArt().map(a => [a.asset_id, a]));
const idList = JSON.parse(html.match(/const ids = (\[\[.*?\]\]);/s)[1]);
const idOf = new Map(idList.filter(r => r[0] !== 'SFX').map(r => [r[0], r[1]]));
const panelAt = g => html.indexOf(`id="p-${g}"`);
// kr0 2026-11-08: the old Levels sheets (002, 003, 004) move to the concepts group.
const groupAt = i => { const g = ['concepts', 'levels', 'enemies', 'crew'].find(g => i > panelAt(g)); return g === 'levels' ? 'concepts' : g; };
const sheets = [];
for (const chunk of html.split('<article class="unit"').slice(1)) {
  const pos = html.indexOf(chunk.slice(0, 200));
  const title = text(chunk.match(/<h3>(.*?)<\/h3>/)[1]);
  const asset = text(chunk.match(/class="tag">(.*?)</)[1]);
  const id = idOf.get(asset);
  let images = [...chunk.split('<div class="marks">')[0].matchAll(/<code>(art\/[^<]+)<\/code>/g)].map(m => m[1]).filter(p => IMG.test(p));
  if (!images.length) {
    const a = art.get(asset);
    images = (a?.canon || []).filter(p => IMG.test(p));
    if (!images.length) images = (a?.drafts || []).filter(p => IMG.test(p)).slice(0, 4);
  }
  images = keepExisting(images, `sheet ${id}`);
  sheets.push({ id, title, group: groupAt(pos), asset, images });
}

const GROUPS = ['crew', 'enemies', 'concepts'];
sheets.sort((a, b) => GROUPS.indexOf(a.group) - GROUPS.indexOf(b.group));

// ---- boards ----
const boards = [];
for (const g of ['ink', 'originals']) {
  const start = html.indexOf(`id="p-${g}"`);
  const end = html.indexOf('</section>', start);
  const panel = html.slice(start, end);
  const parts = panel.split(/(<h4 class="sh">.*?<\/h4>)/);
  let sub = '';
  for (const part of parts) {
    const h = part.match(/^<h4 class="sh">(.*?)<\/h4>$/);
    if (h) { sub = text(h[1]); continue; }
    for (const f of part.matchAll(/<figure>.*?<\/figure>/gs)) {
      const fig = f[0];
      const srcAttr = fig.match(/<img src="([^"]+)"/)[1];
      const id = 'h-' + srcAttr.replace(/^ref\//, '').replace(/\.jpg$/, '');
      const cap = fig.match(/<figcaption>(.*?)<\/figcaption>/s)[1];
      const p = (cap.match(/<code>([^<]+)<\/code>/) || [])[1];
      const title = text(cap.match(/<b>(.*?)<\/b>/)?.[1] || '');
      const caption = text(cap.replace(/<b>.*?<\/b>/, '').replace(/<span class="small path">.*$/s, '')).replace(/^·\s*/, '');
      const images = p ? keepExisting([p], `board ${id}`) : [];
      boards.push({ id, title, caption, group: sub ? `${g}: ${sub}` : g, images: images });
    }
  }
}
const boardsOut = boards.map(b => ({ id: b.id, title: b.title, caption: b.caption, group: b.group, image: b.images[0] || '' }));

// ---- sounds ----
const sstart = html.indexOf('id="p-sounds"');
const spanel = html.slice(sstart, html.indexOf('</section>', sstart));
const sounds = [];
let group = '';
for (const part of spanel.split(/(<h4 class="sh">.*?<\/h4>)/)) {
  const h = part.match(/^<h4 class="sh">(.*?)<\/h4>$/);
  if (h) { group = text(h[1]); continue; }
  for (const c of part.split('<article class="snd-card">').slice(1)) {
    sounds.push({
      id: c.match(/name="m-(s-[^"]+)"/)[1], title: text(c.match(/<h5>(.*?)<\/h5>/)[1]), group,
      plays: text((c.match(/class="sub">(.*?)<\/span>/) || [, ''])[1]).replace(/^plays:\s*/, ''),
      when: text(c.match(/<p class="snd-when">(.*?)<\/p>/s)[1]),
      steps: JSON.parse(unent(c.match(/data-steps='([^']+)'/)[1])),
    });
  }
}

// ---- questions ----
const qsrc = html.match(/const QUESTIONS = (\[\n.*?\n  \]);/s)[1];
const questions = Function(`return ${qsrc}`)().map(([key, title, ask, opts]) => ({ id: 'q-' + key, title, ask, options: opts.length === 1 && opts[0] === 'Answer below' ? [] : opts }));
// q-tester-builds is also in review/questions.json (answered there, and the desk already holds a newer mark under that id): skip ids the desk owns.
const deskQ = new Set(JSON.parse(fs.readFileSync(path.join(ROOT, 'review/questions.json'), 'utf8')).items.map(i => i.id));
for (let i = questions.length - 1; i >= 0; i--) if (deskQ.has(questions[i].id)) { console.warn('skip question (desk owns id):', questions[i].id); questions.splice(i, 1); }

// ---- synth ----
const lines = html.split('\n');
const s0 = lines.findIndex(l => l.startsWith('// Port of unity/Assets/Hardlight/Runtime/Feel/HlSynth.cs'));
const s1 = lines.findIndex((l, i) => i > s0 && l === '})();');
fs.writeFileSync(path.join(ROOT, 'tools/review/synth.js'), lines.slice(s0, s1 + 1).join('\n') + '\n');

const out = {
  _how: 'Generated once by tools/review/import-reference.mjs from the old Hardlight Reference Sheets page; ids are the old mark ids, so old marks carry over. Edit by hand if needed; the desk reads this file.',
  source: 'https://claude.ai/artifact/F8uDKj1rCLpBJydcgUmspU', sheets, boards: boardsOut, sounds, questions,
};
fs.writeFileSync(path.join(ROOT, 'review/reference.json'), JSON.stringify(out, null, 1) + '\n');
for (const m of missing) console.warn('missing:', m);
console.log(`sheets ${sheets.length}, boards ${boardsOut.length}, sounds ${sounds.length}, questions ${questions.length}; missing images ${missing.length}`);
