// Greedy mesher for the whole grid (the web twin of CityLab's GreedyMesher, without chunks).
// Returns two face sets, solid and glowing, as flat arrays: positions (m), normals and colours (0..1).
import { RGB, glows } from './raidgen.js';

export function meshGrid(g) {
  const out = { solid: { pos: [], nrm: [], col: [] }, glow: { pos: [], nrm: [], col: [] } };
  const dims = [g.W, g.H, g.D], s = 1 / g.V;
  const get = (p) => g.get(p[0], p[1], p[2]);
  for (let d = 0; d < 3; d++) {
    const u = (d + 1) % 3, v = (d + 2) % 3, du = dims[u], dv = dims[v];
    const mask = new Int32Array(du * dv), p = [0, 0, 0], q = [0, 0, 0];
    for (let sl = 0; sl <= dims[d]; sl++) {
      let n = 0;
      for (let j = 0; j < dv; j++) for (let i = 0; i < du; i++, n++) {
        p[d] = sl; p[u] = i; p[v] = j; q[0] = p[0]; q[1] = p[1]; q[2] = p[2]; q[d]--;
        const a = get(q), b = sl < dims[d] ? get(p) : 0;
        mask[n] = a && !b ? a : b && !a && !(d === 1 && sl === 0) ? -b : 0;
      }
      n = 0;
      for (let j = 0; j < dv; j++) for (let i = 0; i < du;) {
        const m = mask[n];
        if (!m) { i++; n++; continue; }
        let w = 1, h = 1;
        while (i + w < du && mask[n + w] === m) w++;
        outer: while (j + h < dv) { for (let k = 0; k < w; k++) if (mask[n + k + h * du] !== m) break outer; h++; }
        const c = Math.abs(m), set = glows(c) ? out.glow : out.solid, rgb = RGB[c];
        const o = [0, 0, 0]; o[d] = sl; o[u] = i; o[v] = j;
        const e1 = [0, 0, 0], e2 = [0, 0, 0]; e1[u] = w; e2[v] = h;
        const nn = [0, 0, 0]; nn[d] = m > 0 ? 1 : -1;
        const corner = (a1, a2) => [(o[0] + e1[0] * a1 + e2[0] * a2) * s, (o[1] + e1[1] * a1 + e2[1] * a2) * s, (o[2] + e1[2] * a1 + e2[2] * a2) * s];
        const c0 = corner(0, 0), c1 = corner(1, 0), c2 = corner(1, 1), c3 = corner(0, 1);
        const tri = m > 0 ? [c0, c1, c2, c0, c2, c3] : [c0, c2, c1, c0, c3, c2];
        for (const t of tri) {
          set.pos.push(t[0], t[1], t[2]); set.nrm.push(nn[0], nn[1], nn[2]);
          set.col.push(((rgb >> 16) & 255) / 255, ((rgb >> 8) & 255) / 255, (rgb & 255) / 255);
        }
        for (let l = 0; l < h; l++) for (let k = 0; k < w; k++) mask[n + k + l * du] = 0;
        i += w; n += w;
      }
    }
  }
  return out;
}
