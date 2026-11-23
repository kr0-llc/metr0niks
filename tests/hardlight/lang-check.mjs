// GDD-D192: the Spanish table keeps the English table's keys and placeholders, and every Loc.T("key") in Runtime has an English line.
import { readFileSync, readdirSync, statSync } from 'node:fs';
import { join } from 'node:path';

const root = 'unity/Assets/Hardlight';
const load = (n) => JSON.parse(readFileSync(join(root, 'Resources/Text/lang', n + '.json'), 'utf8'));
const strip = (o) => Object.fromEntries(Object.entries(o).filter(([k]) => !k.startsWith('_')));
const en = strip(load('en')), es = strip(load('es'));
let bad = 0;
const fail = (m) => { console.error('FAIL ' + m); bad++; };
const ph = (s) => [...s.matchAll(/\{(\d)\}/g)].map((m) => m[1]).sort().join();
for (const k of Object.keys(en)) {
  if (!(k in es)) { fail(`es.json lacks ${k}`); continue; }
  if (ph(en[k]) !== ph(es[k])) fail(`${k}: placeholders differ`);
  if (es[k].trim() === '') fail(`${k}: empty Spanish line`);
}
for (const k of Object.keys(es)) if (!(k in en)) fail(`es.json has ${k} with no English line`);
const files = (d) => readdirSync(d).flatMap((n) => { const p = join(d, n); return statSync(p).isDirectory() ? files(p) : p.endsWith('.cs') ? [p] : []; });
for (const f of files(join(root, 'Runtime')))
  for (const m of readFileSync(f, 'utf8').matchAll(/Loc\.T\("([^"]+)"(?=[,)])/g)) if (!(m[1] in en)) fail(`${f}: key ${m[1]} is not in en.json`);
if (!bad) console.log(`lang-check ok: ${Object.keys(en).length} keys`);
process.exit(bad ? 1 : 0);
