// The Project Desk's database: three collections (drafts, marks, submissions) as one JSON file on kr0's PC, written
// atomically (temp file + rename). The page talks to it through /api/db, with the same doc/set/update/delete/onSnapshot
// shape the artifact's db had, so the page's marking and Submit code is the same in both. Git stays the source of truth
// for submitted marks (review/marks.json, feedback/human/); `drafts` (kr0's unsent thoughts) never enter git.
import fs from 'node:fs';
import path from 'node:path';

export const COLLECTIONS = ['drafts', 'marks', 'submissions', 'priorities', 'pulse'];
export const ID_RE = /^[A-Za-z0-9._:-]{1,160}$/;
const MAX_DOC = 256e3;

export function createStore(file) {
  let data = Object.fromEntries(COLLECTIONS.map(c => [c, {}]));
  try { const j = JSON.parse(fs.readFileSync(file, 'utf8')); for (const c of COLLECTIONS) data[c] = j[c] || {}; } catch (e) { if (e.code !== 'ENOENT') throw new Error(`desk store ${file} is unreadable: ${e.message}`); }
  const ver = Object.fromEntries(COLLECTIONS.map(c => [c, 1]));
  let timer = null;
  const flush = () => {
    clearTimeout(timer); timer = null;
    fs.mkdirSync(path.dirname(file), { recursive: true });
    const tmp = file + '.tmp';
    fs.writeFileSync(tmp, JSON.stringify(data));
    fs.renameSync(tmp, file);
  };
  const touch = c => { ver[c]++; flush(); };
  const check = (c, id) => { if (!COLLECTIONS.includes(c)) throw Object.assign(new Error('unknown collection'), { status: 404 }); if (id != null && !ID_RE.test(id)) throw Object.assign(new Error('bad id'), { status: 400 }); };
  const clean = doc => {
    if (!doc || typeof doc !== 'object' || Array.isArray(doc)) throw Object.assign(new Error('a doc is a JSON object'), { status: 400 });
    if (JSON.stringify(doc).length > MAX_DOC) throw Object.assign(new Error('doc too large'), { status: 413 });
    return doc;
  };
  return {
    file,
    list(c) { check(c); return { v: ver[c], docs: data[c] }; },
    get(c, id) { check(c, id); return data[c][id]; },
    set(c, id, doc) { check(c, id); data[c][id] = clean(doc); touch(c); },
    update(c, id, patch) { check(c, id); data[c][id] = { ...(data[c][id] || {}), ...clean(patch) }; touch(c); },
    delete(c, id) { check(c, id); delete data[c][id]; touch(c); },
    // Adds docs that are missing (the first run seeds `marks` from review/marks.json); never overwrites.
    seed(c, docs) { check(c); let n = 0; for (const [id, d] of Object.entries(docs || {})) if (!(id in data[c]) && ID_RE.test(id)) { data[c][id] = d; n++; } if (n) touch(c); return n; },
    flush,
  };
}
