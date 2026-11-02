// npm run units:render: a small software ink renderer for the Hardlight unit part trees (ASSET-017).
// Five views in one row at one scale (front, side, back, three-quarter front, three-quarter rear) on cream
// paper, like the 360 reference sheets: z-buffer, two-tone wash, ink lines from silhouette, depth, part and
// normal edges (thick outside, thin seams), soft shadow puddles, red lamp glow, paper grain. PNG via zlib.
// No packages. Usage: node tools/unit-models/render.mjs [id ...] [--out dir]
import fs from 'node:fs';
import path from 'node:path';
import zlib from 'node:zlib';
import { fileURLToPath } from 'node:url';
import { ROOT, listUnits, loadUnit, loadPalette, unitTriangles, unityBounds, primScale } from './spec.mjs';

export const W = 2400, H = 1020, VIEWS = 5, SS = 3;
const PW = W / VIEWS;
const PAPER = hex('f4ecdc'), INK = hex('1d1a24'), PUDDLE = hex('8c87a6');

function hex(h) { return [0, 2, 4].map(i => parseInt(h.slice(i, i + 2), 16) / 255); }

// ---------- noise ----------
function hash(x, y, s = 0) { let h = (x * 374761393 + y * 668265263 + s * 982451653) | 0; h = Math.imul(h ^ (h >>> 13), 1274126177); return ((h ^ (h >>> 16)) >>> 0) / 4294967296; }
function vnoise(x, y, s = 0) {
  const xi = Math.floor(x), yi = Math.floor(y), xf = x - xi, yf = y - yi;
  const u = xf * xf * (3 - 2 * xf), v = yf * yf * (3 - 2 * yf);
  const a = hash(xi, yi, s), b = hash(xi + 1, yi, s), c = hash(xi, yi + 1, s), d = hash(xi + 1, yi + 1, s);
  return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
}
function fbm(x, y, s = 0) { return 0.5 * vnoise(x, y, s) + 0.3 * vnoise(x * 2.1, y * 2.1, s + 1) + 0.2 * vnoise(x * 4.3, y * 4.3, s + 2); }

// ---------- cameras ----------
/** yaw: where the camera stands, degrees around the unit (0 = in front, on +Z; 90 = on the unit's right, +X). */
export function camera(yaw, elev) {
  const a = yaw * Math.PI / 180, e = elev * Math.PI / 180;
  const d = [Math.sin(a) * Math.cos(e), Math.sin(e), Math.cos(a) * Math.cos(e)];
  const f = d.map(v => -v);
  const right = norm([f[2], 0, -f[0]]); // Unity: Cross(up, forward)
  const up = [f[1] * right[2] - f[2] * right[1], f[2] * right[0] - f[0] * right[2], f[0] * right[1] - f[1] * right[0]]; // Cross(forward, right)
  return { f, right, up };
}
function norm(v) { const l = Math.hypot(...v) || 1; return v.map(x => x / l); }
const dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];

/** The five sheet views. The side view looks at the unit's right flank unless preview.side is "left". */
export function views(unit) {
  const side = unit.preview && unit.preview.side === 'left' ? -90 : 90, up = unit.root === 'hover' ? 14 : 0;
  return [camera(0, 7 + up), camera(side, 7 + up), camera(180, 7 + up), camera(-42, 15 + up), camera(-138, 15 + up)];
}

// ---------- one view into a supersampled panel ----------
function rasterize(tris, cam, s, ox, oy, w, h, palette) {
  const N = w * h, depth = new Float32Array(N).fill(Infinity), part = new Int32Array(N).fill(-1);
  const nx = new Float32Array(N), ny = new Float32Array(N), nz = new Float32Array(N), stripe = new Float32Array(N);
  for (const t of tris) {
    const P = t.p.map(p => [ox + s * dot(p, cam.right), oy - s * dot(p, cam.up), dot(p, cam.f)]);
    const Nn = t.n.map(n => [dot(n, cam.right), dot(n, cam.up), -dot(n, cam.f)]);
    const sc = primScale(t.pp.part), per = t.pp.part.stripe || 0.42 * (t.stripeScale || 1);
    const S = t.l.map(l => (l[0] * sc[0] + l[1] * sc[1] * 0.9 + l[2] * sc[2]) / per);
    const minX = Math.max(0, Math.floor(Math.min(P[0][0], P[1][0], P[2][0]))), maxX = Math.min(w - 1, Math.ceil(Math.max(P[0][0], P[1][0], P[2][0])));
    const minY = Math.max(0, Math.floor(Math.min(P[0][1], P[1][1], P[2][1]))), maxY = Math.min(h - 1, Math.ceil(Math.max(P[0][1], P[1][1], P[2][1])));
    const area = (P[1][0] - P[0][0]) * (P[2][1] - P[0][1]) - (P[2][0] - P[0][0]) * (P[1][1] - P[0][1]);
    if (Math.abs(area) < 1e-9) continue;
    for (let y = minY; y <= maxY; y++) for (let x = minX; x <= maxX; x++) {
      const px = x + 0.5, py = y + 0.5;
      const w0 = ((P[1][0] - px) * (P[2][1] - py) - (P[2][0] - px) * (P[1][1] - py)) / area;
      const w1 = ((P[2][0] - px) * (P[0][1] - py) - (P[0][0] - px) * (P[2][1] - py)) / area;
      const w2 = 1 - w0 - w1;
      if (w0 < -1e-6 || w1 < -1e-6 || w2 < -1e-6) continue;
      const z = w0 * P[0][2] + w1 * P[1][2] + w2 * P[2][2], i = y * w + x;
      if (z >= depth[i]) continue;
      depth[i] = z; part[i] = t.pp.index;
      let a = w0 * Nn[0][0] + w1 * Nn[1][0] + w2 * Nn[2][0], b = w0 * Nn[0][1] + w1 * Nn[1][1] + w2 * Nn[2][1], c = w0 * Nn[0][2] + w1 * Nn[1][2] + w2 * Nn[2][2];
      const l = Math.hypot(a, b, c) || 1;
      nx[i] = a / l; ny[i] = b / l; nz[i] = c / l;
      stripe[i] = w0 * S[0] + w1 * S[1] + w2 * S[2];
    }
  }
  return { depth, part, nx, ny, nz, stripe };
}

/** Shade and ink one view. Returns premultiplied RGBA at supersampled size, plus a glow mask. */
function shadeView(buf, parts, w, h, s, seed, palette) {
  const { depth, part, nx, ny, nz, stripe } = buf, N = w * h;
  const rgb = new Float32Array(N * 3), alpha = new Float32Array(N), glow = new Float32Array(N * 3);
  const L = norm([-0.5, 0.72, 0.55]);
  const colours = parts.map(pp => hex(palette[pp.part.paint]));
  for (let i = 0; i < N; i++) {
    const p = part[i]; if (p < 0) continue;
    const x = i % w, y = (i / w) | 0, pp = parts[p];
    let c = colours[p];
    if (pp.part.paint === 'Hazard') c = (((stripe[i] % 1) + 1) % 1) < 0.5 ? c : hex(palette.InkBlack);
    const d = nx[i] * L[0] + ny[i] * L[1] + nz[i] * L[2];
    let out;
    if (pp.part.glow) {
      const core = Math.pow(Math.max(0, nz[i]), 3);
      const g = pp.part.paint === 'Lamp' ? hex('fff6d8') : [Math.min(1, c[0] * 1.25 + 0.05), c[1] * 0.55 + 0.05, c[2] * 0.6 + 0.08];
      out = g.map((v, k) => v + (1 - v) * 0.5 * core);
      for (let k = 0; k < 3; k++) glow[i * 3 + k] = g[k];
    } else {
      const wash = 1 + 0.09 * (fbm(x / (34 * SS), y / (34 * SS), seed) - 0.5);
      if (d > 0.08) { const lift = 0.9 + 0.09 * d + (d > 0.86 ? 0.04 : 0); out = c.map(v => v * lift * wash); }
      else { const sh = [0.66, 0.64, 0.78]; out = c.map((v, k) => (v * sh[k] + 0.03) * wash); }
    }
    rgb[i * 3] = out[0]; rgb[i * 3 + 1] = out[1]; rgb[i * 3 + 2] = out[2]; alpha[i] = 1;
  }
  // ink: find edges, then stamp wobbly discs (thick outside, medium on occlusion contours, thin on seams)
  const ink = new Float32Array(N);
  const RO = 2.5 * SS, RC = 1.55 * SS, RI = 0.85 * SS, dThr = 0.14 * Math.max(1, 70 / s);
  const stamp = (cx, cy, r) => {
    const wob = r * (0.78 + 0.45 * vnoise(cx / (22 * SS), cy / (22 * SS), seed + 7));
    const jx = cx + (vnoise(cx / (40 * SS), cy / (40 * SS), seed + 3) - 0.5) * 1.2 * SS, jy = cy + (vnoise(cx / (40 * SS), cy / (40 * SS), seed + 5) - 0.5) * 1.2 * SS;
    const R = Math.ceil(wob + 1);
    for (let yy = Math.max(0, Math.floor(jy - R)); yy <= Math.min(h - 1, Math.ceil(jy + R)); yy++)
      for (let xx = Math.max(0, Math.floor(jx - R)); xx <= Math.min(w - 1, Math.ceil(jx + R)); xx++) {
        const a = Math.min(1, Math.max(0, wob - Math.hypot(xx + 0.5 - jx, yy + 0.5 - jy) + 0.5));
        const k = yy * w + xx; if (a > ink[k]) ink[k] = a;
      }
  };
  const kind = (i, j) => { // 0 none, 1 seam, 2 contour, 3 silhouette
    const a = part[i], b = part[j];
    if (a < 0 && b < 0) return 0;
    if (a < 0 || b < 0) return 3;
    const dz = Math.abs(depth[i] - depth[j]);
    if (dz > dThr * 3) return 2;
    if (a !== b) return dz > dThr ? 2 : 1;
    const cs = nx[i] * nx[j] + ny[i] * ny[j] + nz[i] * nz[j];
    if (cs < 0.72) return 1;
    if (parts[a].part.paint === 'Hazard') return 0;
    return 0;
  };
  for (let y = 0; y < h - 1; y++) for (let x = 0; x < w - 1; x++) {
    const i = y * w + x;
    for (const j of [i + 1, i + w]) {
      const k = kind(i, j); if (!k) continue;
      // put the stamp on the nearer (covered) side
      const at = part[i] < 0 ? j : part[j] < 0 ? i : depth[i] < depth[j] ? i : j;
      if ((x + y) % 2 && k === 1) continue; // thin lines need fewer stamps
      stamp(at % w + 0.5, ((at / w) | 0) + 0.5, k === 3 ? RO : k === 2 ? RC : RI);
    }
  }
  for (let i = 0; i < N; i++) {
    const a = ink[i]; if (!a) continue;
    for (let k = 0; k < 3; k++) rgb[i * 3 + k] = rgb[i * 3 + k] * alpha[i] * (1 - a) + INK[k] * a;
    alpha[i] = alpha[i] + (1 - alpha[i]) * a;
    if (alpha[i] > 0) for (let k = 0; k < 3; k++) rgb[i * 3 + k] /= alpha[i];
  }
  return { rgb, alpha, glow };
}

function boxBlur(src, w, h, r, ch) {
  const tmp = new Float32Array(src.length), out = new Float32Array(src.length);
  for (let y = 0; y < h; y++) for (let k = 0; k < ch; k++) {
    let acc = 0; for (let x = -r; x <= r; x++) acc += src[(y * w + Math.min(w - 1, Math.max(0, x))) * ch + k];
    for (let x = 0; x < w; x++) {
      tmp[(y * w + x) * ch + k] = acc / (2 * r + 1);
      acc += src[(y * w + Math.min(w - 1, x + r + 1)) * ch + k] - src[(y * w + Math.max(0, x - r)) * ch + k];
    }
  }
  for (let x = 0; x < w; x++) for (let k = 0; k < ch; k++) {
    let acc = 0; for (let y = -r; y <= r; y++) acc += tmp[(Math.min(h - 1, Math.max(0, y)) * w + x) * ch + k];
    for (let y = 0; y < h; y++) {
      out[(y * w + x) * ch + k] = acc / (2 * r + 1);
      acc += tmp[(Math.min(h - 1, y + r + 1) * w + x) * ch + k] - tmp[(Math.max(0, y - r) * w + x) * ch + k];
    }
  }
  return out;
}

/** Render one unit to an RGB Float32Array of W x H. */
export function renderUnit(unit, palette = loadPalette()) {
  const tris = unitTriangles(unit), parts = [...new Set(tris.map(t => t.pp))].sort((a, b) => a.index - b.index);
  const b = unityBounds(unit), cams = views(unit);
  const hover = unit.root === 'hover';
  const groundY = hover ? b.min[1] - 0.75 * b.size[1] : 0;
  const ground = [0, groundY, 0];
  // one scale for all five views: fit the widest and the tallest
  let maxW = 0, maxUp = 0;
  for (const cam of cams) {
    let lo = Infinity, hi = -Infinity, up = -Infinity;
    for (const t of tris) for (const p of t.p) { const sx = dot(p, cam.right); lo = Math.min(lo, sx); hi = Math.max(hi, sx); up = Math.max(up, dot(p, cam.up) - dot(ground, cam.up)); }
    maxW = Math.max(maxW, hi - lo); maxUp = Math.max(maxUp, up);
  }
  const GROUND = 0.78 * H, s = Math.min(PW * 0.9 / maxW, (GROUND - 0.1 * H) / maxUp);
  const img = new Float32Array(W * H * 3);
  // paper
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
    const g = 1.012 - 0.03 * fbm(x / 90, y / 90, 11) - 0.03 * (hash(x, y, 5) - 0.5) - 0.012 * vnoise(x / 3, y / 7, 13);
    for (let k = 0; k < 3; k++) img[(y * W + x) * 3 + k] = PAPER[k] * g;
  }
  // the puddle follows the feet (the lowest quarter), not a long rifle
  const fb = { min: [Infinity, 0, Infinity], max: [-Infinity, 0, -Infinity] };
  for (const t of tris) for (const p of t.p) if (hover || p[1] < b.min[1] + 0.25 * b.size[1]) for (const i of [0, 2]) { fb.min[i] = Math.min(fb.min[i], p[i]); fb.max[i] = Math.max(fb.max[i], p[i]); }
  const glowAll = new Float32Array(W * H * 3);
  cams.forEach((cam, v) => {
    // centre each view on its own footprint
    let lo = Infinity, hi = -Infinity;
    for (const t of tris) for (const p of t.p) { const sx = dot(p, cam.right); lo = Math.min(lo, sx); hi = Math.max(hi, sx); }
    const cx = PW * v + PW / 2 - s * (lo + hi) / 2;
    const gy = GROUND + s * dot(ground, cam.up);
    // shadow puddle: a soft wash ellipse on the ground under the footprint
    const foot = [(fb.min[0] + fb.max[0]) / 2, groundY, (fb.min[2] + fb.max[2]) / 2];
    let fx = cx + s * dot(foot, cam.right); const pcy = gy - s * dot(foot, cam.up);
    const ext = [fb.max[0] - fb.min[0], fb.max[2] - fb.min[2]], sinE = Math.hypot(cam.up[0], cam.up[2]);
    let rx = (hover ? 0.75 : 1) * s * 0.62 * (Math.abs(cam.right[0]) * ext[0] + Math.abs(cam.right[2]) * ext[1]) + 16;
    rx = Math.min(rx, PW * 0.42);
    fx = Math.min(PW * (v + 1) - rx * 1.16, Math.max(PW * v + rx * 1.16, fx));   // the wash fades out inside its panel
    const ry = (hover ? 0.6 : 1) * Math.max(rx * 0.12, s * 0.55 * (Math.abs(cam.f[0]) * ext[0] + Math.abs(cam.f[2]) * ext[1]) * sinE) + 6;
    for (let y = Math.floor(pcy - ry * 1.6); y <= Math.ceil(pcy + ry * 1.6); y++) for (let x = Math.floor(fx - rx * 1.4); x <= Math.ceil(fx + rx * 1.4); x++) {
      if (x < PW * v + 4 || x >= PW * (v + 1) - 4 || y < 0 || y >= H) continue;
      const e = Math.hypot((x - fx) / rx, (y - pcy) / ry) + 0.22 * (fbm(x / 26, y / 18, 21 + v) - 0.5);
      const a = (hover ? 0.3 : 0.4) * Math.min(1, Math.max(0, (1 - e) / 0.18)) * (0.85 + 0.3 * fbm(x / 14, y / 14, 31));
      if (a <= 0) continue;
      for (let k = 0; k < 3; k++) { const i = (y * W + x) * 3 + k; img[i] = img[i] * (1 - a) + img[i] * PUDDLE[k] * a; }
    }
    // the unit at SS x resolution in this panel
    const pw = PW * SS, ph = H * SS;
    const buf = rasterize(tris, cam, s * SS, (cx - PW * v) * SS, gy * SS, pw, ph, palette);
    const sh = shadeView(buf, parts, pw, ph, s, 101 + v * 17, palette);
    for (let y = 0; y < H; y++) for (let x = 0; x < PW; x++) {
      let r = 0, g = 0, bl = 0, a = 0, gr = 0, gg = 0, gb = 0;
      for (let sy = 0; sy < SS; sy++) for (let sx = 0; sx < SS; sx++) {
        const i = (y * SS + sy) * pw + x * SS + sx, al = sh.alpha[i];
        r += sh.rgb[i * 3] * al; g += sh.rgb[i * 3 + 1] * al; bl += sh.rgb[i * 3 + 2] * al; a += al;
        gr += sh.glow[i * 3]; gg += sh.glow[i * 3 + 1]; gb += sh.glow[i * 3 + 2];
      }
      const n = SS * SS, o = (y * W + PW * v + x) * 3;
      a /= n;
      if (a > 0) {
        const grain = 1 - 0.5 * (1 - img[o] / PAPER[0]) * 0.5; // a little paper grain through the wash
        img[o] = img[o] * (1 - a) + (r / n) * grain; img[o + 1] = img[o + 1] * (1 - a) + (g / n) * grain; img[o + 2] = img[o + 2] * (1 - a) + (bl / n) * grain;
      }
      glowAll[o] = gr / n; glowAll[o + 1] = gg / n; glowAll[o + 2] = gb / n;
    }
  });
  // lamp glow: a soft halo added on top (screen blend)
  let halo = boxBlur(glowAll, W, H, 7, 3); halo = boxBlur(halo, W, H, 7, 3);
  for (let i = 0; i < W * H * 3; i++) { const g = Math.min(1, halo[i] * 2.2); img[i] = 1 - (1 - img[i]) * (1 - g * 0.6); }
  return img;
}

// ---------- PNG ----------
const CRC = (() => { const t = new Uint32Array(256); for (let n = 0; n < 256; n++) { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; t[n] = c >>> 0; } return t; })();
function crc32(buf) { let c = 0xffffffff; for (const b of buf) c = CRC[(c ^ b) & 0xff] ^ (c >>> 8); return (c ^ 0xffffffff) >>> 0; }
function chunk(type, data) {
  const len = Buffer.alloc(4); len.writeUInt32BE(data.length);
  const td = Buffer.concat([Buffer.from(type, 'ascii'), data]), crc = Buffer.alloc(4); crc.writeUInt32BE(crc32(td));
  return Buffer.concat([len, td, crc]);
}
export function encodePNG(rgb, w, h) {
  const raw = Buffer.alloc((w * 3 + 1) * h);
  for (let y = 0; y < h; y++) {
    raw[y * (w * 3 + 1)] = 0;
    for (let x = 0; x < w * 3; x++) raw[y * (w * 3 + 1) + 1 + x] = Math.max(0, Math.min(255, Math.round(rgb[y * w * 3 + x] * 255)));
  }
  const ihdr = Buffer.alloc(13); ihdr.writeUInt32BE(w, 0); ihdr.writeUInt32BE(h, 4); ihdr[8] = 8; ihdr[9] = 2; ihdr[10] = 0; ihdr[11] = 0; ihdr[12] = 0;
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', ihdr), chunk('IDAT', zlib.deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))]);
}

if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const args = process.argv.slice(2), oi = args.indexOf('--out');
  const out = oi >= 0 ? path.resolve(args[oi + 1]) : path.join(ROOT, 'art/hardlight-units');
  const ids = args.filter((a, i) => !a.startsWith('--') && (oi < 0 || i !== oi + 1));
  fs.mkdirSync(out, { recursive: true });
  const palette = loadPalette();
  for (const id of ids.length ? ids : listUnits()) {
    const t0 = Date.now(), file = path.join(out, `${id}-turn.png`);
    fs.writeFileSync(file, encodePNG(renderUnit(loadUnit(id), palette), W, H));
    console.log(`${path.relative(ROOT, file)} (${((Date.now() - t0) / 1000).toFixed(1)} s)`);
  }
}
