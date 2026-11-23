// Draws the player's feedback box onto a copy of the screenshot, so a triage agent sees what was pointed at.
// No dependencies: decodes and encodes 8-bit RGB/RGBA/grey non-interlaced PNG (what Unity's EncodeToPNG writes) with node:zlib.
import zlib from 'node:zlib';

const SIG = Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]);
const CRC = new Int32Array(256).map((_, n) => { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; return c; });
const crc32 = b => { let c = -1; for (const x of b) c = CRC[(c ^ x) & 255] ^ (c >>> 8); return (c ^ -1) >>> 0; };
const CHANNELS = { 0: 1, 2: 3, 4: 2, 6: 4 };

export function decode(buf) {
  if (!buf.subarray(0, 8).equals(SIG)) throw new Error('not a PNG');
  let p = 8, w, h, depth, type, interlace; const idat = [];
  while (p < buf.length) {
    const len = buf.readUInt32BE(p), t = buf.toString('latin1', p + 4, p + 8), d = buf.subarray(p + 8, p + 8 + len);
    if (t === 'IHDR') { w = d.readUInt32BE(0); h = d.readUInt32BE(4); depth = d[8]; type = d[9]; interlace = d[12]; }
    else if (t === 'IDAT') idat.push(d); else if (t === 'IEND') break;
    p += 12 + len;
  }
  const ch = CHANNELS[type];
  if (depth !== 8 || !ch || interlace) throw new Error(`unsupported PNG (depth ${depth}, type ${type}, interlace ${interlace})`);
  const raw = zlib.inflateSync(Buffer.concat(idat)), stride = w * ch, px = Buffer.alloc(stride * h);
  for (let y = 0; y < h; y++) {
    const f = raw[y * (stride + 1)], src = raw.subarray(y * (stride + 1) + 1, (y + 1) * (stride + 1)), row = y * stride;
    for (let x = 0; x < stride; x++) {
      const a = x >= ch ? px[row + x - ch] : 0, b = y ? px[row - stride + x] : 0, c = x >= ch && y ? px[row - stride + x - ch] : 0;
      let v = src[x];
      if (f === 1) v += a; else if (f === 2) v += b; else if (f === 3) v += (a + b) >> 1;
      else if (f === 4) { const q = a + b - c, pa = Math.abs(q - a), pb = Math.abs(q - b), pc = Math.abs(q - c); v += pa <= pb && pa <= pc ? a : pb <= pc ? b : c; }
      else if (f !== 0) throw new Error('bad filter ' + f);
      px[row + x] = v & 255;
    }
  }
  return { w, h, ch, type, px };
}
export function encode({ w, h, ch, type, px }) {
  const stride = w * ch, raw = Buffer.alloc((stride + 1) * h);
  for (let y = 0; y < h; y++) px.copy(raw, y * (stride + 1) + 1, y * stride, (y + 1) * stride);
  const chunk = (t, d) => { const l = Buffer.alloc(4); l.writeUInt32BE(d.length); const td = Buffer.concat([Buffer.from(t, 'latin1'), d]); const c = Buffer.alloc(4); c.writeUInt32BE(crc32(td)); return Buffer.concat([l, td, c]); };
  const ihdr = Buffer.alloc(13); ihdr.writeUInt32BE(w, 0); ihdr.writeUInt32BE(h, 4); ihdr[8] = 8; ihdr[9] = type;
  return Buffer.concat([SIG, chunk('IHDR', ihdr), chunk('IDAT', zlib.deflateSync(raw, { level: 6 })), chunk('IEND', Buffer.alloc(0))]);
}
// box: {x,y,w,h} as 0..1 of the image, origin top left. Pink (#ff4f9a) outline, about 0.4% of the width thick (min 3 px), inside a 1 px dark edge.
export function drawBox(png, box, rgb = [0xff, 0x4f, 0x9a]) {
  const { w, h, ch, px } = png, cl = (v, m) => Math.max(0, Math.min(m - 1, Math.round(v)));
  const x0 = cl(box.x * w, w), y0 = cl(box.y * h, h), x1 = cl((box.x + box.w) * w, w), y1 = cl((box.y + box.h) * h, h);
  const t = Math.max(3, Math.round(w * 0.004));
  const set = (x, y, c) => { if (x < 0 || y < 0 || x >= w || y >= h) return; const i = (y * w + x) * ch;
    if (ch >= 3) { px[i] = c[0]; px[i + 1] = c[1]; px[i + 2] = c[2]; } else px[i] = Math.round((c[0] + c[1] + c[2]) / 3); if (ch === 4 || ch === 2) px[i + ch - 1] = 255; };
  const ring = (d, c) => { for (let x = x0 - d; x <= x1 + d; x++) { set(x, y0 - d, c); set(x, y1 + d, c); } for (let y = y0 - d; y <= y1 + d; y++) { set(x0 - d, y, c); set(x1 + d, y, c); } };
  for (let d = 0; d < t; d++) ring(d, rgb);
  ring(t, [20, 20, 20]); ring(-1, [20, 20, 20]);
  return png;
}
export const validBox = b => b && typeof b === 'object' && ['x', 'y', 'w', 'h'].every(k => Number.isFinite(b[k])) && b.w > 0 && b.h > 0;
export function boxedPng(buf, box) { return encode(drawBox(decode(buf), box)); }
