// npm run lore:ask -- "query words" [--k 8] [--canon] [--kind lore,rule]
// Ranks chunks from lore/, the GDD/TDD, design docs, content/text and the art catalogue
// (art/specs, art/characters, art/levels) with BM25. npm run art:find -- "query" is the art-only view:
// each art hit names its ASSET id, status (canon = approved by kr0), canon paths, reference page, drafts.
// Canon lore and rules rank above proposed lore and concepts; retired entries never appear.
import { buildChunks, buildIndex, search, formatHit } from './lib.mjs';
const args = process.argv.slice(2);
let k = 8, canonOnly = false, kinds = null, only = null; const words = [];
for (let i = 0; i < args.length; i++) {
  if (args[i] === '--k') k = Number(args[++i]);
  else if (args[i] === '--canon') canonOnly = true;
  else if (args[i] === '--kind') kinds = args[++i].split(',');
  else if (args[i] === '--only') only = args[++i].split(',');
  else if (args[i] === '--json') continue;
  else words.push(args[i]);
}
if (only) kinds = kinds ? kinds.filter(x => only.includes(x)) : only;
if (!words.length || !Number.isFinite(k) || k < 1) { console.error('usage: npm run lore:ask -- "query" [--k 8] [--canon] [--kind lore,rule,prototype,concept,proposal,content,lore-doc,style,art] [--json]'); process.exit(2); }
const hits = search(buildIndex(buildChunks()), words.join(' '), { k, canonOnly, kinds });
if (args.includes('--json')) console.log(JSON.stringify(hits.map(h => ({ score: +h.score.toFixed(3), ...h.chunk })), null, 2));
else console.log(hits.length ? hits.map(formatHit).join('\n') : 'no matches');
