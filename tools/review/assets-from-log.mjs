// Pulls Review Desk asset uploads out of a Claude Code session transcript (.jsonl) into a {file, url} list,
// for `npm run review:assets`. Upload results look like: "<path>/rd-<key>.jpg" or "<path>/aud-<key>.webm" (...) → "/_blob/<id>".
//   node tools/review/assets-from-log.mjs <session.jsonl> > results.json
import fs from 'node:fs';
const txt = fs.readFileSync(process.argv[2], 'utf8').replace(/\\"/g, '"').replace(/\\u2192/g, '→');
const out = new Map();
for (const m of txt.matchAll(/"([^"\s]*\/((?:rd|aud|vid)-[0-9a-f]{16})\.(?:jpg|webm))" \([^)]*\) → "(\/_blob\/[0-9a-f]{32})"/g)) out.set(m[2], { file: m[1], url: m[3] });
process.stdout.write(JSON.stringify([...out.values()], null, 1));
console.error(`found ${out.size} uploads`);
