// Slice G (design/plans/2026-11-23-foundry-war-works-g.md s7 item 2): the canon S shapes in Gen/FoundryWorks.cs (WorksShapes, Shape(...)
// rows) are the pieces jsons' own voxels (works-pieces.json, props-pieces.json), as in industry-shapes-check.mjs. Placeholder(...) rows are
// the r2 asks (no canon voxel boxes yet): each must not name a json piece that already carries voxel boxes, so a landed r2 piece is noticed.
import { readFileSync } from 'node:fs';
import { join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = join(dirname(fileURLToPath(import.meta.url)), '..', '..');
const cs = readFileSync(join(root, 'unity/Assets/Hardlight/Gen/FoundryWorks.cs'), 'utf8');
const pieces = {};
for (const pkg of ['works', 'props'])
  Object.assign(pieces, JSON.parse(readFileSync(join(root, `art/hardlight/kit/foundry/blender/${pkg}/${pkg}-pieces.json`), 'utf8')));

const centres = (a, b) => { const o = []; for (let k = Math.floor(a) - 1; k <= Math.ceil(b); k++) if (a <= k + 0.5 && k + 0.5 < b) o.push(k); return o; };
function addBox(s, x0, y0, z0, x1, y1, z1) {
  for (const x of centres(x0, x1)) for (const y of centres(y0, y1)) for (const z of centres(z0, z1)) s.add(`${x},${y},${z}`);
}
function jsonCells(v) {
  const s = new Set();
  for (const b of v.voxel_boxes || []) {
    if (Array.isArray(b)) addBox(s, b[0], b[1], b[2], b[3], b[4], b[5]);
    else addBox(s, b.x0, b.y0, b.z0, b.x1, b.y1, b.z1);
  }
  return s;
}
function norm(s) {
  const c = [...s].map(k => k.split(',').map(Number)); if (!c.length) return new Set();
  const mx = Math.min(...c.map(q => q[0])), mz = Math.min(...c.map(q => q[2]));
  return new Set(c.map(([x, y, z]) => `${x - mx},${y},${z - mz}`));
}

let fails = 0, solid = 0, placeholders = 0;
const re = /\[WorksKind\.(\w+)\] = (Shape|Placeholder)\("([^"]+)", (\d+), (\d+)((?:, B\([^)]*\))*)\),/g;
let m;
while ((m = re.exec(cs))) {
  const [, kind, how, id, w, d, boxes] = m;
  const s = new Set(); let maxX = 0, maxZ = 0;
  for (const b of boxes.matchAll(/B\(([^)]*)\)/g)) {
    const [x0, y0, z0, x1, y1, z1] = b[1].split(',').map(Number);
    addBox(s, x0, y0, z0, x1, y1, z1); maxX = Math.max(maxX, x1); maxZ = Math.max(maxZ, z1);
  }
  if (how === 'Placeholder') {
    placeholders++;
    const p = pieces[id];
    if (p && (p.voxel_boxes || []).length) { console.error(`works-shapes: ${kind}: "${id}" has canon voxel boxes now: make it a Shape row`); fails++; }
    continue;
  }
  const p = pieces[id];
  if (!p) { console.error(`works-shapes: ${kind}: no piece "${id}" in the pieces jsons`); fails++; continue; }
  solid++;
  if (s.size && (maxX !== Number(w) || maxZ !== Number(d))) { console.error(`works-shapes: ${kind}: boxes reach ${maxX} x ${maxZ}, the shape says ${w} x ${d}`); fails++; }
  const want = norm(jsonCells(p)), got = norm(s);
  const miss = [...want].filter(k => !got.has(k)), extra = [...got].filter(k => !want.has(k));
  if (miss.length || extra.length) { console.error(`works-shapes: ${kind} (${id}): ${miss.length} json cells missing (${miss.slice(0, 4)}), ${extra.length} extra (${extra.slice(0, 4)})`); fails++; }
}
if (solid < 6) { console.error(`works-shapes: only ${solid} canon shapes parsed`); fails++; }
if (fails) { console.error(`works-shapes: ${fails} failures`); process.exit(1); }
console.log(`works-shapes: ${solid} canon shapes equal their pieces jsons, ${placeholders} placeholders wait on the r2 asks`);
