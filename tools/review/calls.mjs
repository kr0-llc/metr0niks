// The slim Review Desk (kr0 2026-12-07): one artifact page for the two things kr0 decides, player feedback and decisions.
//   npm run desk:calls -- build            -> .cache/review/calls.html
//   npm run desk:calls -- paths            -> image files the page embeds that a sparse checkout lacks (the routine adds them) (publish it to review/desk.json `url`, omit capabilities)
//   npm run desk:calls -- apply <export>    -> turns kr0's calls into repo records, prints what to set done in the page's db
// The page keeps kr0's calls in its db collection `calls` (doc id = item id). `apply` reads an ArtifactData export of that
// collection (a dir of <id>.json, or a JSON array/object), takes the docs with status `new`, and writes:
//   decisions and questions -> review/marks.json + feedback/human/<date>-review-desk-marks.md (marks-lib, word for word)
//   feedback reports        -> feedback/human/web/<date>-calls-<hhmm>.json and .md (status new, by owner thread), and
//                              feedback/human/web/fixed.json for reports kr0 called "Already fixed"
// Then Claude commits, pushes, and sets each processed doc {status: 'done', done_at, result} with ArtifactData.
import fs from 'node:fs';
import path from 'node:path';
import { execFileSync } from 'node:child_process';
import { ROOT } from '../rag/lib.mjs';
import { feedbackIndex } from '../desk/feedback.mjs';
import { backlogIndex } from '../desk/backlog.mjs';
import { collectCalls, backlogItems } from './build.mjs';
import { applyMarks } from './marks-lib.mjs';

const OUT = path.join(ROOT, '.cache/review/calls.html');
const TEMPLATE = path.join(ROOT, 'tools/review/calls.html');
export const FEEDBACK_CHOICES = ['Fix now', 'Later', "Won't fix", 'Already fixed'];
export const DECISION_CHOICES = ['Accept', 'Change', 'Reject'];
// Backlog tab (kr0 2026-12-09: "include buttons for backlog items for me to decide on them"): each design/backlog.md row takes
// Kick off or Archive (the marks pipeline, kind backlog), and each parked report can come back as Fix now, Won't fix or Already fixed.
export const BACKLOG_CHOICES = ['Kick off', 'Archive'];
export const PARKED_CHOICES = ['Fix now', "Won't fix", 'Already fixed'];
const TIER = { 'Fix now': 'now', Later: 'later', "Won't fix": 'none' };

function thumb(rel, w = 1280) {
  const src = path.join(ROOT, rel);
  if (!fs.existsSync(src)) return null;
  try {
    const b64 = execFileSync('python3', ['-I', '-c', `import sys,io,base64
from PIL import Image
im=Image.open(sys.argv[1]).convert('RGB'); im.thumbnail((${w},${w}))
b=io.BytesIO(); im.save(b,'JPEG',quality=85); sys.stdout.write(base64.b64encode(b.getvalue()).decode())`, src], { encoding: 'utf8', maxBuffer: 32e6 });
    return 'data:image/jpeg;base64,' + b64;
  } catch (e) {   // no Pillow (a cloud run): the file as it is, when small enough
    const b = fs.readFileSync(src); if (b.length > 1.5e6) return null;
    return `data:image/${/\.jpe?g$/i.test(src) ? 'jpeg' : 'png'};base64,` + b.toString('base64');
  }
}

export function buildData() {
  const fb = feedbackIndex(ROOT);
  const parkedHere = r => r.parked && r.parked.state === 'backlog';
  const feedback = fb.reports.filter(r => !r.fixed && !parkedHere(r)).map(r => ({
    id: `fb-${r.id}`, report: r.id, kind: 'feedback', text: r.text, game: r.game, scene: r.scene, level: r.level, type: r.kind && r.kind !== 'n/a' ? r.kind : '',
    received: r.received, owner: r.owner ? r.owner.title : '', shot: r.shot ? thumb(r.shot) : null,   // full size: the card shows it small, a click shows it whole path: r.report,
    verify: r.parked && r.parked.state === 'verify' ? (r.parked.note || 'A fix landed; check it in a build') : '',
  }));
  // Backlog (kr0 2026-12-09: "those parked ones should be in the backlog and i should be able to see them in this artifact"):
  // design/backlog.md's ranked list and sections, with each parked report under the row it names (or under Unsorted).
  const bl = backlogIndex(ROOT);
  const revs = new Map(backlogItems().map(i => [i.id, i.rev]));
  const parked = fb.reports.filter(parkedHere).map(r => ({ id: `fb-${r.id}`, report: r.id, text: r.text, game: r.game, received: r.received, backlog: r.parked.backlog, note: r.parked.note, shot: r.shot ? thumb(r.shot, 640) : null }));
  const backlog = { updated: bl.updated, goal: bl.goal, ranked: bl.ranked.map(x => ({ id: x.id, rev: revs.get(x.id) || '', rank: x.rank, item: x.item, section: x.section, why: x.why, status: x.status })),
    sections: bl.sections.map(x => ({ title: x.title, status: x.status, items: x.items.map(i => ({ id: i.id, rev: revs.get(i.id) || '', item: i.item, rule: i.rule })) })), parked };
  const items = collectCalls();
  const decisions = items.map(i => ({
    id: i.id, kind: i.kind, title: i.title, ask: i.ask || '', detail: i.detail || '', considered: i.options_considered || '', note: i.note_in_row || '',
    options: i.kind === 'decision' ? DECISION_CHOICES : (i.options || []), from: i.from || '', source: i.source || '', rev: i.rev || '',
    images: (i.images || []).slice(0, 4).map(p => thumb(p, 900)).filter(Boolean),
  }));
  const commit = execFileSync('git', ['-C', ROOT, 'rev-parse', '--short', 'HEAD'], { encoding: 'utf8' }).trim();
  const desk = JSON.parse(fs.readFileSync(path.join(ROOT, 'review/desk.json'), 'utf8'));
  const routine = desk.routine && /^trig_/.test(desk.routine.trigger_id || '') ? { trigger_id: desk.routine.trigger_id } : null;
  return { built: new Date().toISOString().slice(0, 16).replace('T', ' ') + 'Z', commit, routine, feedback, decisions, backlog };
}

function build() {
  const data = buildData();
  const json = JSON.stringify(data).replace(/</g, '\\u003c');
  const html = fs.readFileSync(TEMPLATE, 'utf8').replace('/*DATA*/null', json);
  fs.mkdirSync(path.dirname(OUT), { recursive: true });
  fs.writeFileSync(OUT, html);
  console.log(`calls: ${data.feedback.length} open reports, ${data.backlog.parked.length} parked in the backlog, ${data.decisions.length} decisions and questions, ${(html.length / 1e6).toFixed(1)} MB -> ${path.relative(ROOT, OUT)}`);
}

function readExport(src) {
  const st = fs.statSync(src);
  let docs;
  if (st.isDirectory()) {
    const d = fs.existsSync(path.join(src, 'calls')) ? path.join(src, 'calls') : src;
    docs = fs.readdirSync(d).filter(f => f.endsWith('.json')).map(f => { const o = JSON.parse(fs.readFileSync(path.join(d, f), 'utf8')); return { id: o.id || path.basename(f, '.json'), data: o.data || o.fields || o }; });
  } else {
    const raw = JSON.parse(fs.readFileSync(src, 'utf8'));
    const arr = Array.isArray(raw) ? raw : Array.isArray(raw.docs) ? raw.docs : Object.entries(raw).map(([id, data]) => ({ id, data }));
    docs = arr.map(d => ({ id: d.id, data: d.data || d.fields || d }));
  }
  return docs.filter(d => d.data && d.data.status === 'new' && (d.data.choice || d.data.note));
}

export function applyCalls(docs, { day = new Date().toISOString().slice(0, 10), hm = new Date().toISOString().slice(11, 16).replace(':', '') } = {}) {
  const out = { files: [], lines: [], done: {} };
  // Decisions and questions: the marks pipeline, word for word.
  const dq = docs.filter(d => !d.id.startsWith('fb-'));
  if (dq.length) {
    const incoming = Object.fromEntries(dq.map(d => [d.id, { mark: (d.data.choice || '').toLowerCase() === 'answer in note' ? 'see-note' : ([...DECISION_CHOICES, ...BACKLOG_CHOICES].includes(d.data.choice) ? d.data.choice.toLowerCase() : d.data.choice || ''), note: d.data.note || '', rev: d.data.rev || '', at: d.data.at || new Date().toISOString(), title: d.data.title || '' }]));
    const r = applyMarks({ incoming, day, items: new Map([...collectCalls(), ...backlogItems()].map(i => [i.id, i])) });
    out.files.push(...r.files); out.lines.push(...r.lines);
    for (const d of dq) out.done[d.id] = `Recorded in review/marks.json; next: ${r.next[d.id] || 'already recorded'}`;
  }
  // Feedback: one calls file by owner thread, and fixed.json for "Already fixed".
  const fb = docs.filter(d => d.id.startsWith('fb-'));
  if (fb.length) {
    const idx = feedbackIndex(ROOT), byId = new Map(idx.reports.map(r => [r.id, r]));
    const dir = path.join(ROOT, 'feedback/human/web');
    const fixedFile = path.join(dir, 'fixed.json'), fixed = fs.existsSync(fixedFile) ? JSON.parse(fs.readFileSync(fixedFile, 'utf8')) : {};
    const parkedFile = path.join(dir, 'parked.json'), parked = fs.existsSync(parkedFile) ? JSON.parse(fs.readFileSync(parkedFile, 'utf8')) : {}, parked0 = JSON.stringify(parked);
    const items = [];
    for (const d of fb) {
      const id = d.id.slice(3), r = byId.get(id), c = d.data.choice || '';
      if (c === 'Later') { parked[id.slice(-8)] = { state: 'backlog', backlog: '', note: `kr0 on the Review Desk: later${d.data.note ? ' (' + d.data.note + ')' : ''}`, at: (d.data.at || new Date().toISOString()).slice(0, 10) }; out.done[d.id] = 'Parked in the backlog (feedback/human/web/parked.json); it shows on the Backlog tab'; continue; }
      // A parked report kr0 calls from the Backlog tab leaves the backlog: Fix now and Won't fix go to the owner like any call.
      const unpark = (c === 'Fix now' || c === "Won't fix") && parked[id.slice(-8)] && parked[id.slice(-8)].state === 'backlog';
      if (unpark) delete parked[id.slice(-8)];
      if (c === 'Already fixed') { fixed[id] = { at: d.data.at || new Date().toISOString(), commit: '', note: `kr0 on the Review Desk: already fixed${d.data.note ? ' (' + d.data.note + ')' : ''}` }; delete parked[id.slice(-8)]; out.done[d.id] = 'Marked fixed (feedback/human/web/fixed.json)'; continue; }
      items.push({ id, call: c || 'Note', tier: TIER[c] || 'note', note: d.data.note || '', text: r ? r.text : (d.data.text || ''), game: r ? r.game : '', scene: r ? r.scene : '', owner: r && r.owner ? r.owner : null, report: `feedback/human/web/${id}/report.md` });
    }
    if (JSON.stringify(parked) !== parked0) { fs.writeFileSync(parkedFile, JSON.stringify(parked, null, 2) + '\n'); out.files.push('feedback/human/web/parked.json'); }
    if (Object.keys(fixed).length) { fs.writeFileSync(fixedFile, JSON.stringify(fixed, null, 2) + '\n'); out.files.push('feedback/human/web/fixed.json'); }
    if (items.length) {
      const base = `${day}-calls-${hm}`;
      const key = i => i.owner && i.owner.thread ? i.owner.thread : '';
      const byOwner = [...new Set(items.map(key))].map(k => { const rows = items.filter(i => key(i) === k); return { thread: k, title: k ? rows[0].owner.title : 'No owner thread (coordinator picks)', items: rows.map(i => ({ report: i.id, call: i.call, note: i.note, text: i.text })) }; });
      const c = s => String(s || '').replace(/\|/g, '\\|').replace(/\n/g, ' ');
      const md = [`# kr0's feedback calls, ${day} ${hm.slice(0, 2)}:${hm.slice(2)} UTC`, '', `${items.length} player reports called on the Review Desk. kr0's notes are word for word. The coordinator passes each owner its rows, then sets "status": "received" in the .json and pushes.`, '',
        ...byOwner.flatMap(o => [`## ${o.title}${o.thread ? ' (`' + o.thread + '`)' : ''}`, '', '| Call | Report | Player text | kr0\'s note |', '| --- | --- | --- | --- |', ...o.items.map(i => `| ${i.call} | ${i.report.slice(-8)} | ${c(i.text).slice(0, 240)} | ${c(i.note)} |`), ''])].join('\n');
      fs.writeFileSync(path.join(dir, base + '.json'), JSON.stringify({ at: new Date().toISOString(), status: 'new', by_owner: byOwner, items }, null, 2) + '\n');
      fs.writeFileSync(path.join(dir, base + '.md'), md);
      out.files.push(`feedback/human/web/${base}.json`, `feedback/human/web/${base}.md`);
      for (const i of items) out.done[`fb-${i.id}`] = `Sent to ${i.owner ? i.owner.title : 'the coordinator'} (${base}.md)`;
      out.lines.push(`${items.length} feedback calls -> feedback/human/web/${base}.md`);
    }
  }
  return out;
}

// A shallow clone hides the fix commits that cite a report's short id, so every old report would show as open
// (2026-12-09: a cloud thread published 98 "open" reports, 1 was). Refuse to build unless history reaches the oldest report.
function historyCheck() {
  const git = a => execFileSync('git', ['-C', ROOT, ...a], { encoding: 'utf8' }).trim();
  if (git(['rev-parse', '--is-shallow-repository']) !== 'true') return;
  const web = path.join(ROOT, 'feedback/human/web');
  const oldest = fs.readdirSync(web).filter(f => /^\d{14}-/.test(f)).sort()[0];
  if (!oldest) return;
  const want = `${oldest.slice(0, 4)}-${oldest.slice(4, 6)}-${oldest.slice(6, 8)}`;
  const have = git(['log', '--reverse', '--format=%cs']).split('\n')[0];
  if (have > want) { console.error(`calls build: shallow clone starts ${have}, reports start ${want}; fixed reports would show as open. Run: git fetch --shallow-since=${want} origin main`); process.exit(1); }
}

const [cmd, arg] = process.argv.slice(2);
if (import.meta.url === `file://${process.argv[1]}`) {
  if (cmd === 'build') { historyCheck(); build(); }
  else if (cmd === 'paths') {   // files the page embeds that a sparse checkout lacks: `git sparse-checkout add --skip-checks $(node tools/review/calls.mjs paths)`
    const imgs = collectCalls().flatMap(i => (i.images || []).slice(0, 4));
    console.log([...new Set(imgs)].filter(p => !fs.existsSync(path.join(ROOT, p))).join('\n'));
  }
  else if (cmd === 'apply' && arg) {
    const docs = readExport(arg);
    if (!docs.length) { console.log('No new calls.'); process.exit(0); }
    const r = applyCalls(docs);
    for (const l of r.lines) console.log(l);
    console.log('\nFiles: ' + [...new Set(r.files)].join(' '));
    console.log('\nSet done in the page (ArtifactData batch update, collection calls):');
    console.log(JSON.stringify(r.done, null, 2));
  } else { console.error('usage: npm run desk:calls -- build | apply <export dir or file>'); process.exit(2); }
}
