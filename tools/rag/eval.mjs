// npm run rag:eval: scores the RAG against tools/rag/eval/golden.json. Deterministic and local.
//   hit@1, recall@5, MRR@10 and nDCG@10, overall and per tag, plus every query that missed.
//   --check   exits 1 when a metric drops below tools/rag/eval/baseline.json (npm test runs this)
//   --write   records the current scores as the new baseline (after a real improvement)
//   --json    machine-readable output
//   --verbose shows the top 5 for every query
import fs from 'node:fs';
import path from 'node:path';
import { ROOT, buildChunks, buildIndex, search } from './lib.mjs';

const DIR = path.join(ROOT, 'tools/rag/eval');
export const matches = (chunkId, want) => chunkId === want || ['#', '~', ':'].some(s => chunkId.startsWith(want + s));

// One ranked list per query: a hit counts once per expected id (the first chunk that matches it).
export function scoreQuery(ranked, expect) {
  const found = new Map();
  ranked.forEach((c, i) => { for (const w of expect) if (!found.has(w) && matches(c.chunk_id, w)) found.set(w, i); });
  const ranks = [...found.values()].sort((a, b) => a - b);
  const dcg = ranks.filter(r => r < 10).reduce((s, r) => s + 1 / Math.log2(r + 2), 0);
  const idcg = expect.slice(0, 10).reduce((s, _, i) => s + 1 / Math.log2(i + 2), 0);
  return {
    hit1: ranks[0] === 0 ? 1 : 0,
    recall5: ranks.filter(r => r < 5).length / expect.length,
    mrr: ranks.length && ranks[0] < 10 ? 1 / (ranks[0] + 1) : 0,
    ndcg: idcg ? dcg / idcg : 0,
    ranks: Object.fromEntries(expect.map(w => [w, found.has(w) ? found.get(w) + 1 : null])),
  };
}

export function evaluate(index = buildIndex(buildChunks()), golden = JSON.parse(fs.readFileSync(path.join(DIR, 'golden.json'), 'utf8'))) {
  const rows = golden.queries.map(g => {
    const hits = search(index, g.q, { k: 20 });
    return { ...g, ...scoreQuery(hits.map(h => h.chunk), g.expect), top: hits.slice(0, 5).map(h => h.chunk.chunk_id) };
  });
  const avg = list => Object.fromEntries(['hit1', 'recall5', 'mrr', 'ndcg'].map(m => [m, +(list.reduce((s, r) => s + r[m], 0) / Math.max(1, list.length)).toFixed(3)]));
  const tags = [...new Set(rows.flatMap(r => r.tags || []))].sort();
  return { n: rows.length, overall: avg(rows), byTag: Object.fromEntries(tags.map(t => [t, avg(rows.filter(r => (r.tags || []).includes(t)))])), rows };
}

if (process.argv[1]?.endsWith('eval.mjs')) {
  const args = process.argv.slice(2);
  const r = evaluate();
  const basePath = path.join(DIR, 'baseline.json');
  if (args.includes('--json')) { console.log(JSON.stringify(r, null, 2)); process.exit(0); }
  const fmt = m => `hit@1 ${m.hit1.toFixed(2)}  recall@5 ${m.recall5.toFixed(2)}  MRR ${m.mrr.toFixed(2)}  nDCG@10 ${m.ndcg.toFixed(2)}`;
  if (!args.includes('--check')) {
    console.log(`RAG eval, ${r.n} queries\n  overall   ${fmt(r.overall)}`);
    for (const [t, m] of Object.entries(r.byTag)) console.log(`  ${t.padEnd(10)}${fmt(m)}`);
    const missed = r.rows.filter(x => x.recall5 < 1);
    if (missed.length) console.log(`\nNot all expected in the top 5 (${missed.length}):`);
    for (const x of missed) console.log(`- "${x.q}": ${Object.entries(x.ranks).map(([w, k]) => `${w} @${k ?? '-'}`).join(', ')}\n    top: ${x.top.join(', ')}`);
    if (args.includes('--verbose')) for (const x of r.rows) console.log(`\n"${x.q}"\n  ${x.top.join('\n  ')}`);
  }
  if (args.includes('--write')) { fs.writeFileSync(basePath, JSON.stringify({ recorded: new Date().toISOString().slice(0, 10), n: r.n, overall: r.overall }, null, 2) + '\n'); console.log('wrote tools/rag/eval/baseline.json'); }
  if (args.includes('--check')) {
    const base = JSON.parse(fs.readFileSync(basePath, 'utf8'));
    const drops = Object.entries(base.overall).filter(([m, v]) => r.overall[m] + 0.02 < v).map(([m, v]) => `${m} ${r.overall[m]} < baseline ${v}`);
    if (drops.length) { console.error(`rag:eval below baseline: ${drops.join('; ')}. Run npm run rag:eval to see the misses.`); process.exit(1); }
    console.log(`rag:eval: ${fmt(r.overall)} (baseline ${base.recorded}, ${r.n} queries)`);
  }
}
