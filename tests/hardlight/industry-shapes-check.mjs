// Slice E (design/plans/2026-11-22-foundry-industry-e.md s6 item 2): the S shapes in Gen/FoundryIndustry.cs (IndustryShapes) are the
// pieces jsons' own voxels. Each shape's cells (from its lower-left corner) must equal the json's voxel cells shifted to their own
// lower-left corner; a json box on half metres takes the cells whose centres it holds. D shapes carry no box.
import { readFileSync } from 'node:fs';
import { join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = join(dirname(fileURLToPath(import.meta.url)), '..', '..');
const cs = readFileSync(join(root, 'unity/Assets/Hardlight/Gen/FoundryIndustry.cs'), 'utf8');
const pieces = {};
for (const pkg of ['pipes', 'conveyor', 'cranes', 'props'])
  Object.assign(pieces, JSON.parse(readFileSync(join(root, `art/hardlight/kit/foundry/blender/${pkg}/${pkg}-pieces.json`), 'utf8')));

const centres = (a, b) => { const o = []; for (let k = Math.floor(a) - 1; k <= Math.ceil(b); k++) if (a <= k + 0.5 && k + 0.5 < b) o.push(k); return o; };
function addBox(s, x0, y0, z0, x1, y1, z1) {
  for (const x of centres(x0, x1)) for (const y of centres(y0, y1)) for (const z of centres(z0, z1)) s.add(`${x},${y},${z}`);
}
function jsonCells(v) {
  const s = new Set(); const vx = v.voxels;
  if (vx && !Array.isArray(vx)) {
    const [ox, oy, oz] = vx.origin;
    for (const [y, rows] of Object.entries(vx.layers))
      rows.forEach((row, zi) => [...row].forEach((ch, xi) => { if (ch === '#') s.add(`${Math.round(ox + xi)},${Number(y) + oy},${Math.round(oz + zi)}`); }));
  } else if (Array.isArray(vx)) for (const b of vx) addBox(s, ...b);
  for (const b of v.voxel_boxes || []) {
    if (Array.isArray(b)) addBox(s, b[0][0], b[0][1], b[0][2], b[1][0], b[1][1], b[1][2]);
    else addBox(s, b.x0, b.y0, b.z0, b.x1, b.y1, b.z1);
  }
  return s;
}
function norm(s) {
  const c = [...s].map(k => k.split(',').map(Number)); if (!c.length) return new Set();
  const mx = Math.min(...c.map(q => q[0])), mz = Math.min(...c.map(q => q[2]));
  return new Set(c.map(([x, y, z]) => `${x - mx},${y},${z - mz}`));
}

let fails = 0, solid = 0, viewOnly = 0;
const re = /\[IndustryKind\.(\w+)\] = Shape\("([^"]+)", (\d+), (\d+)((?:, B\([^)]*\))*)\),/g;
let m;
while ((m = re.exec(cs))) {
  const [, kind, id, w, d, boxes] = m;
  const s = new Set(); let maxX = 0, maxZ = 0;
  for (const b of boxes.matchAll(/B\(([^)]*)\)/g)) {
    const [x0, y0, z0, x1, y1, z1] = b[1].split(',').map(Number);
    addBox(s, x0, y0, z0, x1, y1, z1); maxX = Math.max(maxX, x1); maxZ = Math.max(maxZ, z1);
  }
  const p = pieces[id];
  if (!p) { console.error(`industry-shapes: ${kind}: no piece "${id}" in the pieces jsons`); fails++; continue; }
  if (s.size === 0) { viewOnly++; continue; }
  solid++;
  if (maxX !== Number(w) || maxZ !== Number(d)) { console.error(`industry-shapes: ${kind}: boxes reach ${maxX} x ${maxZ}, the shape says ${w} x ${d}`); fails++; }
  const want = norm(jsonCells(p)), got = norm(s);
  const miss = [...want].filter(k => !got.has(k)), extra = [...got].filter(k => !want.has(k));
  if (miss.length || extra.length) { console.error(`industry-shapes: ${kind} (${id}): ${miss.length} json cells missing (${miss.slice(0, 4)}), ${extra.length} extra (${extra.slice(0, 4)})`); fails++; }
}
if (solid < 15) { console.error(`industry-shapes: only ${solid} S shapes parsed`); fails++; }
if (fails) { console.error(`industry-shapes: ${fails} failures`); process.exit(1); }
console.log(`industry-shapes: ${solid} S shapes equal their pieces jsons, ${viewOnly} D shapes carry no voxel`);
