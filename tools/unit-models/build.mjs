// npm run units:build: turns each authored unit (tools/unit-models/units/<id>.mjs) into the JSON part tree
// that UnitModels.Build reads in Unity, scaled so its bounds along size.axis match the style-guide size.
import fs from 'node:fs';
import path from 'node:path';
import { pathToFileURL, fileURLToPath } from 'node:url';
import { DATA_DIR, unityBounds, AXIS, checkUnit, loadPalette } from './spec.mjs';
import { finish, stringify } from './author.mjs';

const UNITS_DIR = path.join(path.dirname(fileURLToPath(import.meta.url)), 'units');

export async function buildAll() {
  const out = {};
  for (const f of fs.readdirSync(UNITS_DIR).filter(f => f.endsWith('.mjs')).sort()) {
    const make = (await import(pathToFileURL(path.join(UNITS_DIR, f)).href)).default;
    const u = make();
    const raw = finish(u, 1);
    const k = u.size.metres / unityBounds(raw).size[AXIS[u.size.axis]];
    out[u.id] = stringify(finish(u, k));
  }
  return out;
}

if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const palette = loadPalette();
  for (const [id, text] of Object.entries(await buildAll())) {
    const u = JSON.parse(text), errs = checkUnit(u, palette);
    if (errs.length) { console.error(`${id}:\n  ${errs.join('\n  ')}`); process.exitCode = 1; continue; }
    fs.writeFileSync(path.join(DATA_DIR, `${id}.json`), text);
    const b = unityBounds(u), parts = u.pivots.reduce((n, p) => n + p.parts.length, 0);
    console.log(`${id}: ${parts} parts, ${b.size.map(v => v.toFixed(2)).join(' x ')} m`);
  }
}
