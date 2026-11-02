// npm test: the RAG returns reference sheets and approved concept art with ids, status and paths,
// and every crew agent is told to work from the RAG context.
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import os from 'node:os';
import { ROOT, loadArt, buildChunks, buildIndex, search, formatHit } from '../../tools/rag/lib.mjs';

let n = 0;
const t = (name, fn) => { try { fn(); n++; } catch (e) { e.message = `${name}: ${e.message}`; throw e; } };
const art = loadArt();
const index = buildIndex(buildChunks());
const find = (q, opts = {}) => search(index, q, { k: 5, kinds: ['art'], ...opts }).map(h => h.chunk);

t('every spec is in the art catalogue', () => {
  const specs = fs.readdirSync(path.join(ROOT, 'art/specs')).filter(f => /^ASSET-\d+/.test(f));
  assert.equal(art.length, specs.length);
});
t('canon paths in specs exist on disk', () => {
  for (const a of art) for (const c of a.canon) assert.ok(fs.existsSync(path.join(ROOT, c)), `${a.asset_id}: ${c}`);
});
t('canon specs are canon chunks, the rest are proposed', () => {
  for (const c of index.chunks.filter(c => c.asset_id)) assert.equal(c.status, c.art_status === 'canon' ? 'canon' : 'proposed', c.asset_id);
});
t('a unit query returns its canon reference sheet and page', () => {
  const c = find('police walker reference')[0];
  assert.equal(c.asset_id, 'ASSET-006');
  assert.ok(c.canon.some(p => p.startsWith('art/characters/police-walker/canon/')));
  assert.equal(c.reference, 'art/characters/police-walker/reference.html');
});
t('a level query returns approved concept art', () => {
  const c = find('hospital ambulance ward tower')[0];
  assert.equal(c.asset_id, 'ASSET-020');
  assert.equal(c.status, 'canon');
  assert.ok(c.canon[0].startsWith('art/levels/megacity/canon/'));
});
t('canon-only art search returns only approved art', () => {
  const hits = find('megacity concept station tower', { k: 20, canonOnly: true });
  assert.ok(hits.length >= 3);
  for (const c of hits) assert.equal(c.status, 'canon', c.chunk_id);
});
t('_retired drafts and canon paths are skipped; drafts sort by run number', () => {
  const tmp = fs.mkdtempSync(path.join(os.tmpdir(), 'rag-art-'));
  const w = (p, c = 'x') => { fs.mkdirSync(path.dirname(path.join(tmp, p)), { recursive: true }); fs.writeFileSync(path.join(tmp, p), c); };
  w('art/specs/ASSET-900-x.md', '---\nid: ASSET-900\nname: X\nstatus: canon\ncanon: [art/levels/x/canon/a.jpg, art/levels/x/_retired/old.jpg]\n---\n## Look\n\n- x\n');
  for (const f of ['r2/a.jpg', 'r10/a.jpg', '_retired/b.jpg']) w(`art/drafts/ASSET-900/${f}`);
  w('art/levels/x/canon/a.jpg'); w('art/levels/x/reference.html');
  const [a] = loadArt(tmp);
  assert.deepEqual(a.canon, ['art/levels/x/canon/a.jpg']);
  assert.deepEqual(a.drafts, ['art/drafts/ASSET-900/r2/a.jpg', 'art/drafts/ASSET-900/r10/a.jpg']);
  assert.equal(a.reference, 'art/levels/x/reference.html');
  fs.rmSync(tmp, { recursive: true, force: true });
});
t('printed hits show canon paths and the reference page', () => {
  const h = search(index, 'Bulwark shield reference', { k: 1, kinds: ['art'] })[0];
  const s = formatHit(h, 0);
  assert.match(s, /\[art canon ASSET-009\]/); assert.match(s, /canon: art\/characters\/bulwark\//); assert.match(s, /reference page:/);
});

// Wiring: the crew runbook feeds the RAG to every agent.
const read = p => fs.readFileSync(path.join(ROOT, p), 'utf8').replace(/\r\n/g, '\n');
t('crew skill builds a RAG context for every launch', () => {
  const s = read('.claude/skills/metr0niks-crew/SKILL.md');
  assert.match(s, /RAG context/); assert.match(s, /npm run lore:ask/); assert.match(s, /npm run art:find/);
});
for (const f of fs.readdirSync(path.join(ROOT, '.claude/agents')).filter(f => f.endsWith('.md'))) {
  t(`${f} works from the RAG context`, () => assert.match(read(`.claude/agents/${f}`), /RAG context/));
}
t('art:find is an npm script', () => assert.ok(JSON.parse(read('package.json')).scripts['art:find']));
console.log(`rag-art-check: ${n} checks pass`);
