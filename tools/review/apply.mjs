// npm run review:apply -- <marks.json | out_dir>
// Transcribes marks into the repo from an export of a marks collection (the logic is in marks-lib.mjs). The Review Desk service does this itself on Submit; this CLI is only for an export file.
// Only submitted marks are in `marks`: kr0 stages marks in the page (collection `drafts`) and Submit moves them
// to `marks` (with `submission`, the id of a doc in `submissions`). Never read `drafts`: kr0 has not sent them.
// Input: the docs of the page's db collection `marks`, as read with ArtifactData (action list, collection marks)
// and saved to a file: an array of {id, data} (or {id, ...fields}) or an object keyed by id.
// Writes review/marks.json (new or changed marks only) and appends kr0's words verbatim to
// feedback/human/<date>-review-desk-marks.md, then prints what each mark asks the crew to do.
import fs from 'node:fs';
import path from 'node:path';
import { applyMarks } from './marks-lib.mjs';

const src = process.argv[2];
if (!src) { console.error('usage: npm run review:apply -- <marks-export.json>'); process.exit(2); }
// A directory is what ArtifactData list with out_dir writes: <dir>/marks/<id>.json (or <dir>/<id>.json).
const dirOf = d => fs.existsSync(path.join(d, 'marks')) ? path.join(d, 'marks') : d;
const raw = fs.statSync(src).isDirectory()
  ? fs.readdirSync(dirOf(src)).filter(f => f.endsWith('.json')).map(f => { const o = JSON.parse(fs.readFileSync(path.join(dirOf(src), f), 'utf8')); return { id: path.basename(f, '.json'), data: o.data || o.fields || o }; })
  : JSON.parse(fs.readFileSync(src, 'utf8'));
const docs = Array.isArray(raw) ? raw : Array.isArray(raw.docs) ? raw.docs : Object.entries(raw).map(([id, data]) => ({ id, data }));
const incoming = Object.fromEntries(docs.map(d => [d.id, d.data || d]));

const r = applyMarks({ incoming });
for (const l of r.lines) console.log(l);
