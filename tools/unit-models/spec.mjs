// Hardlight unit models: the JS twin of unity/Assets/HardlightUnits (ASSET-017).
// Reads the same JSON part trees the C# builder reads, applies Unity's transform rules (left-handed, +Y up,
// +Z forward, Quaternion.Euler = Y * X * Z, Unity primitive meshes), and gives back triangles and bounds.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

export const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
export const DATA_DIR = path.join(ROOT, 'unity/Assets/HardlightUnits/Resources/HardlightUnits');
export const SHAPES = ['box', 'ball', 'cyl', 'cone', 'capsule'];
export const GOV_ONLY = ['GovRed', 'GovRedDeep', 'GovAmber'];
export const CREW_ONLY = ['Pink', 'Cyan'];

/** UnitId enum member -> JSON file id: TimO -> tim-o, PoliceWalker -> police-walker (same rule as UnitModels.FileId). */
export const fileId = name => name.replace(/(?!^)([A-Z])/g, '-$1').toLowerCase();

export function loadPalette() {
  const p = JSON.parse(fs.readFileSync(path.join(DATA_DIR, 'palette.json'), 'utf8'));
  return Object.fromEntries(p.colors.map(c => [c.key, c.hex]));
}

export function listUnits() {
  return fs.readdirSync(DATA_DIR).filter(f => f.endsWith('.json') && f !== 'palette.json').map(f => f.replace(/\.json$/, '')).sort();
}

export function loadUnit(id) { return JSON.parse(fs.readFileSync(path.join(DATA_DIR, `${id}.json`), 'utf8')); }

// ---------- maths (Unity conventions) ----------
const D2R = Math.PI / 180;
export const mul = (a, b) => { // 3x4 affine, row-major [m00 m01 m02 tx, ...]
  const r = new Array(12);
  for (let i = 0; i < 3; i++) {
    for (let j = 0; j < 3; j++) r[i * 4 + j] = a[i * 4] * b[j] + a[i * 4 + 1] * b[4 + j] + a[i * 4 + 2] * b[8 + j];
    r[i * 4 + 3] = a[i * 4] * b[3] + a[i * 4 + 1] * b[7] + a[i * 4 + 2] * b[11] + a[i * 4 + 3];
  }
  return r;
};
export const IDENT = [1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0];
/** Unity Quaternion.Euler(x, y, z) as a matrix: R = Ry * Rx * Rz. */
export function euler(e = [0, 0, 0]) {
  const [x, y, z] = e.map(v => v * D2R);
  const cx = Math.cos(x), sx = Math.sin(x), cy = Math.cos(y), sy = Math.sin(y), cz = Math.cos(z), sz = Math.sin(z);
  const Rx = [1, 0, 0, 0, 0, cx, -sx, 0, 0, sx, cx, 0];
  const Ry = [cy, 0, sy, 0, 0, 1, 0, 0, -sy, 0, cy, 0];
  const Rz = [cz, -sz, 0, 0, sz, cz, 0, 0, 0, 0, 1, 0];
  return mul(Ry, mul(Rx, Rz));
}
export const trs = (pos = [0, 0, 0], e, scale = [1, 1, 1]) => {
  const r = euler(e);
  return [r[0] * scale[0], r[1] * scale[1], r[2] * scale[2], pos[0],
    r[4] * scale[0], r[5] * scale[1], r[6] * scale[2], pos[1],
    r[8] * scale[0], r[9] * scale[1], r[10] * scale[2], pos[2]];
};
export const apply = (m, p) => [m[0] * p[0] + m[1] * p[1] + m[2] * p[2] + m[3], m[4] * p[0] + m[5] * p[1] + m[6] * p[2] + m[7], m[8] * p[0] + m[9] * p[1] + m[10] * p[2] + m[11]];

/** Unity primitive scale for a part's full extents: cube and sphere are 1 across, cylinder and capsule are 2 tall. */
export function primScale(part) {
  const [x, y, z] = part.size;
  return (part.shape === 'cyl' || part.shape === 'capsule') ? [x, y / 2, z] : [x, y, z];
}
/** Local mesh half extents before the scale (Unity mesh bounds). */
const LOCAL_HALF = { box: [0.5, 0.5, 0.5], ball: [0.5, 0.5, 0.5], cyl: [0.5, 1, 0.5], capsule: [0.5, 1, 0.5], cone: [0.5, 0.5, 0.5] };

/** Pivot world matrices by name. Pivots are a flat list; each names its parent ("Root" if left out). */
export function pivotMatrices(unit) {
  const out = { Root: IDENT };
  const byName = Object.fromEntries(unit.pivots.map(p => [p.name, p]));
  const resolve = name => {
    if (out[name]) return out[name];
    const p = byName[name];
    if (!p) throw new Error(`${unit.id}: unknown pivot ${name}`);
    return (out[name] = mul(resolve(p.parent || 'Root'), trs(p.pos, p.euler)));
  };
  for (const p of unit.pivots) resolve(p.name);
  return out;
}

/** Every part with its world matrix (pivot * part TRS), its pivot name and an index. */
export function placedParts(unit) {
  const piv = pivotMatrices(unit), res = [];
  for (const p of unit.pivots) for (const part of p.parts || []) {
    res.push({ part, pivot: p.name, m: mul(piv[p.name], trs(part.pos, part.euler, primScale(part))), index: res.length });
  }
  return res;
}

/** Bounds the way Unity's Renderer.bounds sees them: the AABB of each mesh's transformed local box corners. */
export function unityBounds(unit) {
  const min = [Infinity, Infinity, Infinity], max = [-Infinity, -Infinity, -Infinity];
  for (const { part, m } of placedParts(unit)) {
    const h = LOCAL_HALF[part.shape];
    for (const sx of [-1, 1]) for (const sy of [-1, 1]) for (const sz of [-1, 1]) {
      const w = apply(m, [sx * h[0], sy * h[1], sz * h[2]]);
      for (let i = 0; i < 3; i++) { min[i] = Math.min(min[i], w[i]); max[i] = Math.max(max[i], w[i]); }
    }
  }
  return { min, max, size: max.map((v, i) => v - min[i]) };
}
export const AXIS = { x: 0, y: 1, z: 2 };

// ---------- meshes (unit-space triangles with normals) ----------
function ringPts(n) { const a = []; for (let i = 0; i <= n; i++) { const t = (i / n) * Math.PI * 2; a.push([Math.cos(t), Math.sin(t)]); } return a; }

/** Local mesh in Unity primitive space: list of triangles [[p0,p1,p2],[n0,n1,n2]]. */
export function localMesh(shape) {
  const tris = [];
  const quad = (a, b, c, d, na, nb, nc, nd) => { tris.push([[a, b, c], [na, nb, nc]], [[a, c, d], [na, nc, nd]]); };
  if (shape === 'box') {
    const F = [[[1, 0, 0], [0, 1, 0], [0, 0, 1]], [[-1, 0, 0], [0, 1, 0], [0, 0, -1]], [[0, 1, 0], [0, 0, 1], [1, 0, 0]],
      [[0, -1, 0], [0, 0, -1], [1, 0, 0]], [[0, 0, 1], [-1, 0, 0], [0, 1, 0]], [[0, 0, -1], [1, 0, 0], [0, 1, 0]]];
    for (const [n, u, v] of F) {
      const c = (su, sv) => [0, 1, 2].map(i => 0.5 * n[i] + 0.5 * su * u[i] + 0.5 * sv * v[i]);
      quad(c(-1, -1), c(1, -1), c(1, 1), c(-1, 1), n, n, n, n);
    }
  } else if (shape === 'ball' || shape === 'capsule') {
    const seg = 28, rings = 18, cap = shape === 'capsule';
    // rows from top to bottom; a capsule repeats the equator so the straight band joins the two hemispheres
    const rows = [];
    for (let j = 0; j <= rings; j++) {
      if (cap && j === rings / 2) { rows.push([j, 0.5], [j, -0.5]); continue; }
      rows.push([j, cap ? (j < rings / 2 ? 0.5 : -0.5) : 0]);
    }
    const pt = (i, [j, off]) => {
      const th = (j / rings) * Math.PI, ph = (i / seg) * Math.PI * 2;
      const n = [Math.sin(th) * Math.cos(ph), Math.cos(th), Math.sin(th) * Math.sin(ph)];
      return [[n[0] * 0.5, n[1] * 0.5 + off, n[2] * 0.5], n];
    };
    for (let r = 0; r < rows.length - 1; r++) for (let i = 0; i < seg; i++) {
      const [a, na] = pt(i, rows[r]), [b, nb] = pt(i + 1, rows[r]), [c, nc] = pt(i + 1, rows[r + 1]), [d, nd] = pt(i, rows[r + 1]);
      quad(a, d, c, b, na, nd, nc, nb);
    }
  } else if (shape === 'cyl' || shape === 'cone') {
    const seg = shape === 'cyl' ? 28 : 20, R = ringPts(seg);
    const top = shape === 'cyl' ? 1 : 0.5, bot = shape === 'cyl' ? -1 : -0.5;
    for (let i = 0; i < seg; i++) {
      const [c0, s0] = R[i], [c1, s1] = R[i + 1];
      const b0 = [c0 * 0.5, bot, s0 * 0.5], b1 = [c1 * 0.5, bot, s1 * 0.5];
      if (shape === 'cyl') {
        const t0 = [c0 * 0.5, top, s0 * 0.5], t1 = [c1 * 0.5, top, s1 * 0.5];
        quad(b0, t0, t1, b1, [c0, 0, s0], [c0, 0, s0], [c1, 0, s1], [c1, 0, s1]);
        tris.push([[[0, top, 0], t1, t0], [[0, 1, 0], [0, 1, 0], [0, 1, 0]]]);
      } else {
        const k = 0.5 / 1, n0 = norm([c0, k, s0]), n1 = norm([c1, k, s1]), nm = norm([(c0 + c1) / 2, k, (s0 + s1) / 2]);
        tris.push([[b0, [0, top, 0], b1], [n0, nm, n1]]);
      }
      tris.push([[[0, bot, 0], b0, b1], [[0, -1, 0], [0, -1, 0], [0, -1, 0]]]);
    }
  } else throw new Error(`unknown shape ${shape}`);
  return tris;
}
export const norm = v => { const l = Math.hypot(...v) || 1; return v.map(x => x / l); };
const MESHES = Object.fromEntries(SHAPES.map(s => [s, localMesh(s)]));

/** Normal matrix (inverse transpose of the 3x3) for a world matrix. */
function normalMat(m) {
  const a = m[0], b = m[1], c = m[2], d = m[4], e = m[5], f = m[6], g = m[8], h = m[9], i = m[10];
  const A = e * i - f * h, B = -(d * i - f * g), C = d * h - e * g;
  const D = -(b * i - c * h), E = a * i - c * g, F = -(a * h - b * g);
  const G = b * f - c * e, H = -(a * f - c * d), I = a * e - b * d;
  return [A, B, C, D, E, F, G, H, I]; // cofactor matrix = det * inverse transpose; normalised later
}

/** Every triangle of a unit in unit space: {p:[3][3], n:[3][3], part, index}. */
export function unitTriangles(unit) {
  const out = [];
  for (const pp of placedParts(unit)) {
    const nm = normalMat(pp.m);
    for (const [ps, ns] of MESHES[pp.part.shape]) {
      out.push({
        p: ps.map(p => apply(pp.m, p)),
        n: ns.map(n => norm([nm[0] * n[0] + nm[1] * n[1] + nm[2] * n[2], nm[3] * n[0] + nm[4] * n[1] + nm[5] * n[2], nm[6] * n[0] + nm[7] * n[1] + nm[8] * n[2]])),
        l: ps, // local positions, for hazard stripes
        pp,
      });
    }
  }
  return out;
}

// ---------- schema ----------
/** Returns a list of problems with a unit (empty when it is valid). */
export function checkUnit(u, palette) {
  const e = [], v3 = (x, what) => { if (!Array.isArray(x) || x.length !== 3 || x.some(n => typeof n !== 'number' || !Number.isFinite(n))) e.push(`${what} must be [x,y,z]`); };
  if (typeof u.id !== 'string' || !/^[a-z0-9-]+$/.test(u.id)) e.push('id');
  if (!['gov', 'crew'].includes(u.side)) e.push(`side ${u.side}`);
  if (!u.size || typeof u.size.metres !== 'number' || !['x', 'y', 'z'].includes(u.size.axis)) e.push('size {metres, axis}');
  if (!['feet', 'hover'].includes(u.root)) e.push(`root ${u.root}`);
  if (!Array.isArray(u.pivots) || !u.pivots.length) return [...e, 'pivots'];
  const names = new Set(['Root']);
  for (const p of u.pivots) {
    if (typeof p.name !== 'string' || !p.name) e.push('pivot without a name');
    if (names.has(p.name)) e.push(`duplicate pivot ${p.name}`);
    if (p.parent && !names.has(p.parent)) e.push(`pivot ${p.name}: parent ${p.parent} must come first`);
    names.add(p.name);
    v3(p.pos, `pivot ${p.name} pos`); if (p.euler !== undefined) v3(p.euler, `pivot ${p.name} euler`);
    for (const [i, part] of (p.parts || []).entries()) {
      const w = `${p.name} part ${i}`;
      if (!SHAPES.includes(part.shape)) e.push(`${w}: shape ${part.shape}`);
      v3(part.pos, `${w} pos`); v3(part.size, `${w} size`); if (part.euler !== undefined) v3(part.euler, `${w} euler`);
      if (Array.isArray(part.size) && part.size.some(s => !(s > 0))) e.push(`${w}: size must be positive`);
      if (!(part.paint in palette)) e.push(`${w}: paint ${part.paint} not in palette.json`);
      if (part.glow !== undefined && typeof part.glow !== 'boolean') e.push(`${w}: glow must be true or false`);
      if (part.slot !== undefined && part.slot !== 'trim') e.push(`${w}: slot ${part.slot}`);
    }
  }
  const r = u.rig || {};
  for (const [k, val] of Object.entries(r)) for (const n of [].concat(val)) if (n && !names.has(n)) e.push(`rig.${k} names missing pivot ${n}`);
  return e;
}

/** Pivot names a unit's rig must have (the plan's list). */
export function requiredRig(u) {
  const need = { pivots: ['Mark', 'Eye'], legs: 0 };
  if (u.root === 'feet') need.pivots.push('Hips');
  if (u.id === 'police-walker') Object.assign(need, { legs: 4, gait: 2, muzzles: 1, turret: true, tell: true });
  if (u.id === 'riot-drone') { need.pivots.push('Body'); need.muzzles = 1; }
  if (u.id === 'tim-o') { need.pivots.push('TorsoYaw', 'TorsoPitch'); need.legs = 2; }
  return need;
}
