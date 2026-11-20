// Records uploaded Review Desk images in review/assets.json.
//   npm run review:assets -- <results.json>
// results.json: a list of {file, url} (file = the uploaded .cache/review/up/<key>.jpg, url = exactly what the
// Artifact upload returned for it). The key is the file's basename, so the build serves that url from now on.
import fs from 'node:fs';
import path from 'node:path';
import { ROOT } from '../rag/lib.mjs';

const f = process.argv[2];
if (!f) { console.error('usage: npm run review:assets -- <results.json>'); process.exit(2); }
const list = JSON.parse(fs.readFileSync(f, 'utf8'));
const p = path.join(ROOT, 'review/assets.json');
const man = JSON.parse(fs.readFileSync(p, 'utf8'));
let n = 0;
for (const { file, url } of list) {
  const key = path.basename(String(file)).replace(/\.(jpg|webm)$/, '');
  if (!/^(rd|aud|vid)-[0-9a-f]{16}$/.test(key) || !/^(https:\/\/|\/)/.test(String(url))) { console.error(`skipped ${file} -> ${url}`); continue; }
  man.assets[key] = url; n++;
}
fs.writeFileSync(p, JSON.stringify(man, null, 2) + '\n');
console.log(`review: ${n} assets recorded (${Object.keys(man.assets).length} in review/assets.json)`);
