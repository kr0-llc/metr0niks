// The dashboard's map drawing, shared by the page (served at /minimaps/view.mjs) and the tests. No imports, no DOM except the
// canvas context you pass. World units are metres, x east, z NORTH; the canvas has z UP like the game's Netsight map (the old
// heat view drew z down, which mirrored the district). The minimap files are written by unity/Assets/Hardlight/Web/Editor/MinimapExport.cs.
const ALPHA = 'ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/';

/** The view for a district w x d metres in a box: { w, d, s: pixels per metre, width, height }. */
export function fitView(w, d, maxW = 960, maxH = 680) {
  const s = Math.min(maxW / w, maxH / d);
  return { w, d, s, width: Math.ceil(w * s), height: Math.ceil(d * s) };
}
/** World (x, z) in metres to canvas pixels: x runs right, z runs UP (z = d is the top edge, y = 0). */
export const toCanvas = (x, z, v) => [x * v.s, (v.d - z) * v.s];
/** Canvas pixels back to world metres. */
export const toWorld = (px, py, v) => [px / v.s, v.d - py / v.s];
/** A heat cell [col,row,value] (cell metres, row counted from z = 0 northwards) as a canvas rect { x, y, w, h }. */
export function cellRect(c, r, cell, v) { const [x, y] = toCanvas(c * cell, (r + 1) * cell, v); return { x, y, w: cell * v.s, h: cell * v.s }; }

/** The minimap file picked for the raids on screen. names: the files in minimaps/. Returns { file, note }. */
export function pickMinimap(raids, names) {
  const keys = new Set(raids.map(r => `${r.kind || 'uplink'}|${r.level ?? 1}|${r.districtSeed ?? 4}`));
  if (!keys.size) return { file: null, note: 'no raids selected, no map' };
  const file = k => { const [kind, level, seed] = k.split('|'); return `${kind}-L${level}-S${seed}.json`; };
  if (keys.size === 1) {
    const k = [...keys][0], f = file(k);
    if (names.includes(f)) return { file: f, note: '' };
    const [kind, , seed] = k.split('|');
    if (kind === 'uplink') { const alt = names.filter(n => n.startsWith(`uplink-L`) && n.endsWith(`-S${seed}.json`)).sort()[0]; if (alt) return { file: alt, note: '' }; }   // the Undercity does not change with the level
    return { file: null, note: `no minimap for ${f} (run MinimapExport)` };
  }
  const kinds = new Set([...keys].map(k => k.split('|')[0])), seeds = new Set([...keys].map(k => k.split('|')[2]));
  if (kinds.size === 1 && seeds.size === 1 && kinds.has('uplink')) return pickMinimap([{ kind: 'uplink', level: 1, districtSeed: +[...seeds][0] }], names);
  return { file: null, note: 'raids of different kinds, levels or seeds: pick one level to see its map' };
}

/** Decodes the rows of a minimap file: { cw, cd, h(cx,cz): metres, g(cx,cz): ground colour index } with cz counted from z = 0. */
export function decodeMap(m) {
  const cw = m.h[0].length, cd = m.h.length;
  return { cw, cd, h: (cx, cz) => ALPHA.indexOf(m.h[cz][cx]), g: (cx, cz) => ALPHA.indexOf(m.g[cz][cx]), t: (cx, cz) => m.t ? ALPHA.indexOf(m.t[cz][cx]) : 0 };
}
const hex = n => '#' + (n >>> 0).toString(16).padStart(6, '0');
const mix = (a, b, t) => a.map((v, i) => Math.round(v + (b[i] - v) * t));
const rgbOf = n => [(n >> 16) & 255, (n >> 8) & 255, n & 255];
/** A cell's colour: roads (street ground, nothing standing) dark, other ground dimmed paint, buildings lighter with height. */
// Top voxels that are floor, not a building: Street, Pave, Deck, Rail, PadPaint, Lane, Podium (a raised plaza is not a tower).
const FLOOR_TOP = new Set([1, 2, 13, 14, 21, 24, 25]);
export function cellColour(hm, g, palette, t = 0) {
  if (hm > 0 && FLOOR_TOP.has(t)) return mix([46, 48, 64], [74, 76, 98], Math.min(1, hm / 24));
  if (hm <= 0) return g === 1 || g === 0 ? [20, 20, 28] : mix(rgbOf(palette[g] ?? 0), [14, 14, 20], 0.62);
  return mix([62, 66, 92], [206, 210, 236], Math.min(1, hm / 40));
}

/** Draws the minimap base layer on ctx at view v (the caller sized the canvas to v.width x v.height). */
export function drawMap(ctx, m, v) {
  ctx.fillStyle = '#0a0a0e'; ctx.fillRect(0, 0, v.width, v.height);
  const dm = decodeMap(m), cs = m.cell * v.s;
  for (let cz = 0; cz < dm.cd; cz++) for (let cx = 0; cx < dm.cw; cx++) {
    const [r, g, b] = cellColour(dm.h(cx, cz), dm.g(cx, cz), m.palette, dm.t(cx, cz));
    ctx.fillStyle = `rgb(${r},${g},${b})`; const [px, py] = toCanvas(cx * m.cell, (cz + 1) * m.cell, v); ctx.fillRect(px, py, Math.ceil(cs) + .5, Math.ceil(cs) + .5);
  }
  const line = (pts, col, wd, dash) => { if (!pts || pts.length < 2) return; ctx.beginPath(); pts.forEach((p, i) => { const [x, y] = toCanvas(p[0], p[1], v); i ? ctx.lineTo(x, y) : ctx.moveTo(x, y); }); ctx.strokeStyle = col; ctx.lineWidth = wd; ctx.setLineDash(dash || []); ctx.stroke(); ctx.setLineDash([]); };
  line(m.route, 'rgba(68,224,255,.8)', Math.max(1, v.s * 1.2), [6, 4]);
  line(m.convoy, 'rgba(255,200,112,.8)', Math.max(1, v.s * 1.2), [6, 4]);
  for (const s of m.sites || []) { const [x, y] = toCanvas(s.x, s.z + s.d, v); ctx.strokeStyle = '#ffc870'; ctx.lineWidth = 1.5; ctx.strokeRect(x, y, s.w * v.s, s.d * v.s); }
  if (m.extract) { const [x, y] = toCanvas(m.extract.x, m.extract.z, v); ctx.beginPath(); ctx.arc(x, y, m.extract.r * v.s, 0, 7); ctx.strokeStyle = '#ff4f9a'; ctx.lineWidth = 2; ctx.stroke(); ctx.fillStyle = '#ff4f9a'; ctx.fillRect(x - 3, y - 3, 6, 6); }
  if (m.spawn) { const [x, y] = toCanvas(m.spawn[0], m.spawn[1], v); ctx.beginPath(); ctx.arc(x, y, 5, 0, 7); ctx.fillStyle = '#5fe07a'; ctx.fill(); }
}
/** Draws one heat layer ({cells, cell, max, points, paths}) on top, same transform. alpha scales the cells. */
export function drawHeat(ctx, h, v, alpha = 1) {
  for (const [c, r, val] of h.cells) {
    const t = Math.sqrt(val / h.max), q = cellRect(c, r, h.cell, v);
    ctx.fillStyle = `rgba(255,${Math.round(220 - 170 * t)},${Math.round(60 + 90 * t)},${(0.18 + 0.75 * t) * alpha})`; ctx.fillRect(q.x, q.y, q.w, q.h);
  }
  ctx.strokeStyle = 'rgba(255,255,255,.55)'; ctx.lineWidth = 1;
  for (const p of h.paths || []) { ctx.beginPath(); p.forEach((q, i) => { const [x, y] = toCanvas(q[0], q[1], v); i ? ctx.lineTo(x, y) : ctx.moveTo(x, y); }); ctx.stroke(); }
  ctx.fillStyle = '#fff';
  for (const [x, z] of h.points) { const [px, py] = toCanvas(x, z, v); ctx.beginPath(); ctx.arc(px, py, 2.5, 0, 7); ctx.fill(); }
}
