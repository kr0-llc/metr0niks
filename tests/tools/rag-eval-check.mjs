// npm test: the RAG eval metrics are right, the golden set points at real chunks, and retrieval
// stays at or above tools/rag/eval/baseline.json.
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { ROOT, buildChunks, buildIndex, search, tokenize, queryTerms } from '../../tools/rag/lib.mjs';
import { scoreQuery, matches, evaluate } from '../../tools/rag/eval.mjs';

let n = 0;
const t = (name, fn) => { try { fn(); n++; } catch (e) { e.message = `${name}: ${e.message}`; throw e; } };
const ids = list => list.map(chunk_id => ({ chunk_id }));

t('an id matches its own sections and splits, not a longer id', () => {
  assert.ok(matches('char.dz33#voice', 'char.dz33')); assert.ok(matches('art:ASSET-041~1', 'art:ASSET-041'));
  assert.ok(!matches('char.dz333#voice', 'char.dz33'));
});
t('metrics: first-rank hit scores 1 everywhere', () => {
  const s = scoreQuery(ids(['a#x', 'b']), ['a']);
  assert.deepEqual([s.hit1, s.recall5, s.mrr, +s.ndcg.toFixed(3)], [1, 1, 1, 1]);
});
t('metrics: a hit at rank 3 and a miss', () => {
  const s = scoreQuery(ids(['x', 'y', 'a', 'z']), ['a', 'b']);
  assert.equal(s.hit1, 0); assert.equal(s.recall5, 0.5); assert.equal(+s.mrr.toFixed(3), 0.333); assert.equal(s.ranks.b, null);
});
t('stemmer and synonyms', () => {
  assert.deepEqual(tokenize('walkers healing'), ['walker', 'heal']);
  assert.equal(queryTerms('boss').get('warden'), 0.5);
  assert.equal(queryTerms('boss', { expand: false }).has('warden'), false);
});
const chunks = buildChunks();
t('every golden expectation names a chunk that exists', () => {
  const g = JSON.parse(fs.readFileSync(path.join(ROOT, 'tools/rag/eval/golden.json'), 'utf8'));
  for (const q of g.queries) for (const w of q.expect) assert.ok(chunks.some(c => matches(c.chunk_id, w)), `"${q.q}" expects ${w}, which is not in the corpus`);
});
t('the generated lore index is not in the corpus', () => assert.ok(!chunks.some(c => c.path === 'lore/INDEX.md')));
t('one file returns at most two chunks', () => {
  const hits = search(buildIndex(chunks), 'Tim-o reference sheet turnaround', { k: 20 });
  const per = {}; for (const h of hits) per[h.chunk.path] = (per[h.chunk.path] || 0) + 1;
  assert.ok(Object.values(per).every(v => v <= 2), JSON.stringify(per));
});
t('retrieval is at or above the baseline', () => {
  const base = JSON.parse(fs.readFileSync(path.join(ROOT, 'tools/rag/eval/baseline.json'), 'utf8'));
  const r = evaluate();
  for (const [m, v] of Object.entries(base.overall)) assert.ok(r.overall[m] + 0.02 >= v, `${m} ${r.overall[m]} < ${v}`);
});
console.log(`rag-eval-check: ${n} checks pass`);
