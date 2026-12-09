// Transcribes submitted Review Desk marks into the repo: review/marks.json (new or changed marks only) and, word for
// word, feedback/human/<date>-review-desk-marks.md. Shared by `npm run review:apply` (a CLI over an export of the
// artifact's db) and the Project Desk's Submit (tools/desk/submit.mjs). Marks are kr0's words: never paraphrased.
import fs from 'node:fs';
import path from 'node:path';
import { ROOT } from '../rag/lib.mjs';
import { collect } from './build.mjs';

export const NEXT = {
  art: { keep: 'art-director: move the starred images to canon (art/README.md section 5), status canon, npm run index:build', fix: 'art-director: new run with the note in the prompt', drop: 'art-director: move drafts to _retired/, status retired' },
  lore: { accept: 'architect: move the entry out of lore/_proposed/, status canon, LORE-D row, npm run index:build', change: 'lore-writer: revise with the note', reject: 'lore-writer: move to lore/_retired/' },
  text: { accept: 'lore-writer: move the lines out of content/text/_proposed/', change: 'lore-writer: revise the named lines', reject: 'lore-writer: retire the file' },
  decision: { accept: 'architect: set the row Accepted (kr0, date) and fold it into the GDD/TDD', change: 'architect: revise the row with the note', reject: 'architect: set the row Rejected' },
  question: { 'see-note': 'architect or the asking agent: kr0 answered in the note (no option picked); record that answer where it belongs; set the question answered in review/questions.json', '*': 'architect or the asking agent: record the answer where it belongs; set the question answered in review/questions.json' },
  sheet: { keep: 'nothing, already canon', fix: 'art-director: new run from the canon sheet with the note', drop: 'art-director: ask kr0 before retiring canon' },
  board: { 'Keep as canon': 'art-director: add to canon per art/README.md section 5', Fix: 'art-director: read the note', Drop: 'art-director: keep as legacy unless the note says delete; ask kr0 before deleting' },
  sound: { keep: 'nothing', fix: 'juicer: change the HlSynth recipe per the note', drop: 'juicer: remove the cue' },
  audio: { keep: 'nothing (a draft or prototype track kr0 likes: art-director may promote it)', fix: 'juicer: retune or regenerate the cue per the note (art-director for drafts and ink prototype audio)', drop: 'juicer: remove the cue from HlAudio/HlMusic and the file; ask kr0 before deleting any file' },
  gallery: { ok: 'nothing', fix: 'art-director: read the note', retire: 'art-director: ask kr0, then move to _retired/' },
  'lore-fact': { accept: 'architect: keep this fact when the entry goes canon (LORE-D row)', change: 'lore-writer: revise this fact with the note', reject: 'lore-writer: remove this fact from the entry' },
  'text-line': { accept: 'lore-writer: move this line out of content/text/_proposed/', change: 'lore-writer: revise this line with the note', reject: 'lore-writer: drop this line' },
  backlog: { archive: 'gdd-keeper: move the row to an Archived part of design/backlog.md (never deleted) with the note as the reason', 'kick off': 'architect: plan a slice for this row with kr0\'s note, claim files on BOARD.md, then the crew (CLAUDE.md, Every session)', '*': 'architect: read kr0\'s note on this backlog row and act on it (gdd-keeper for any design/backlog.md edit)' },
  mesh: { ok: 'nothing', fix: 'art-director: new mesh run with the note (art/README.md: Meshy first, Tripo after a Keep)', retire: 'art-director: ask kr0, then move to _retired/' },
  canon: { ok: 'nothing', fix: 'art-director: new run from the canon sheet with the note', retire: 'art-director: ask kr0 before moving canon to _retired/' },
};

// incoming: id -> mark doc as the desk stores it. items: Map id -> item (collect()). Returns what changed.
export function applyMarks({ root = ROOT, incoming, items = new Map(collect().map(i => [i.id, i])), day = new Date().toISOString().slice(0, 10) }) {
  const file = path.join(root, 'review/marks.json');
  const store = JSON.parse(fs.readFileSync(file, 'utf8'));
  const fresh = [];
  for (const [id, m] of Object.entries(incoming)) {
    const old = store.marks[id];
    if (!m || (!old && !m.mark && !m.note && !(m.keep || []).length && !(m.tags || []).length)) continue;
    if (old && old.at === m.at && old.mark === m.mark && old.note === m.note && (old.tags || []).join() === (m.tags || []).join()) continue;
    const tags = (m.tags || []).map(t => String(t).toLowerCase().replace(/[^a-z0-9-]/g, '')).filter(Boolean);
    store.marks[id] = { mark: m.mark || '', note: m.note || '', keep: m.keep || [], ...(tags.length ? { tags } : {}), ...(m.source ? { source: m.source } : {}), ...(m.parent ? { parent: m.parent } : {}), ...(m.submission ? { submission: m.submission } : {}), rev: m.rev || '', at: m.at || new Date().toISOString(), done: false };
    fresh.push(id);
  }
  fs.writeFileSync(file, JSON.stringify(store, null, 2) + '\n');
  const files = ['review/marks.json'];
  const lines = [];
  if (fresh.length) {
    const fbRel = `feedback/human/${day}-review-desk-marks.md`, fb = path.join(root, fbRel);
    let out = fs.existsSync(fb) ? fs.readFileSync(fb, 'utf8') : `# kr0's marks from the Review Desk, ${day}\n\nTranscribed verbatim by tools/review/apply.mjs. Item ids: review/README.md.\n\n| Item | Title | Mark | Kept images | kr0's words | At |\n| --- | --- | --- | --- | --- | --- |\n`;
    for (const id of fresh) {
      const m = store.marks[id], it = items.get(id);
      const c = s => String(s || '').replace(/\|/g, '\\|').replace(/\n/g, ' ');
      out += `| ${id} | ${c(it?.title || incoming[id]?.title || '(item gone)')} | ${c([m.mark, ...(m.tags || []).map(t => '#' + t)].filter(Boolean).join(' '))} | ${c((m.keep || []).map(k => path.basename(k)).join(', '))} | ${c(m.note)} | ${m.at} |\n`;
    }
    fs.mkdirSync(path.dirname(fb), { recursive: true });
    fs.writeFileSync(fb, out);
    files.push(fbRel);
    lines.push(`${fresh.length} new marks -> review/marks.json, ${fbRel}`);
  }
  const next = {};
  for (const id of fresh) {
    const m = store.marks[id], it = items.get(id);
    const stale = it && m.rev && m.rev !== it.rev ? ' (STALE: item changed since kr0 saw it)' : '';
    const nx = it ? (NEXT[it.kind][m.mark] || NEXT[it.kind]['*'] || 'read the note') : 'item no longer in the queue';
    next[id] = m.mark || m.note ? nx : 'nothing (tags only)';
    lines.push(`- ${id}: ${m.mark || (m.note ? 'note' : 'tags')}${m.note ? ` "${m.note}"` : ''}${(m.tags || []).length ? ' ' + m.tags.map(t => '#' + t).join(' ') : ''}${m.submission ? ` (${m.submission})` : ''}${stale}\n    next: ${next[id]}`);
  }
  if (!fresh.length) lines.push('No new marks.');
  return { fresh, lines, next, files };
}
