// npm test: the RAG returns reference sheets and approved concept art with ids, status and paths,
// and every crew agent is told to work from the RAG context.
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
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
t('drafts are listed but never as canon, and _retired is skipped', () => {
  const a = art.find(x => x.asset_id === 'ASSET-002');
  assert.ok(a.drafts.length);
  assert.ok(a.drafts.every(d => !d.includes('_retired')));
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
