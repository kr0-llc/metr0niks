// tools/web/png-box.mjs and feedback-pull's boxed shot: decode/encode round trip, the box lands where the fractions say, odd input refused.
import fs from 'node:fs'; import os from 'node:os'; import path from 'node:path';
import { decode, encode, drawBox, boxedPng, validBox } from '../../tools/web/png-box.mjs';
import { pull, boxExisting } from '../../tools/web/feedback-pull.mjs';
let n = 0; const ok = (c, m) => { if (!c) { console.error('png-box-check FAIL: ' + m); process.exit(1); } n++; };
const w = 200, h = 100, px = Buffer.alloc(w * h * 4);
for (let i = 0; i < w * h; i++) { px[i * 4] = i % 251; px[i * 4 + 1] = (i * 7) % 253; px[i * 4 + 2] = 40; px[i * 4 + 3] = 255; }
const png = encode({ w, h, ch: 4, type: 6, px: Buffer.from(px) });
const back = decode(png); ok(back.w === w && back.h === h && back.px.equals(px), 'round trip');
const at = (img, x, y) => [...img.px.subarray((y * img.w + x) * 4, (y * img.w + x) * 4 + 3)];
const boxed = decode(boxedPng(png, { x: 0.25, y: 0.2, w: 0.5, h: 0.6 }));
ok(at(boxed, 50, 50).join() === '255,79,154', 'left edge pink at x 0.25');
ok(at(boxed, 150, 20).join() === '255,79,154', 'top right corner pink');
ok(at(boxed, 100, 50).join() === at(back, 100, 50).join(), 'inside untouched');
ok(at(boxed, 10, 10).join() === at(back, 10, 10).join(), 'outside untouched');
ok(validBox({ x: 0, y: 0, w: 1, h: 1 }) && !validBox({ x: 0, y: 0, w: 0, h: 1 }) && !validBox(null) && !validBox({ x: 'a', y: 0, w: 1, h: 1 }), 'validBox');
let threw = false; try { decode(Buffer.from('nope')); } catch { threw = true; } ok(threw, 'not a PNG refused');
ok(decode(boxedPng(png, { x: 0.9, y: 0.9, w: 0.5, h: 0.5 })).w === w, 'box past the edge is clamped');
// pull writes shot-boxed.png and links it; backfill boxes an old report once
const tmp = fs.mkdtempSync(path.join(os.tmpdir(), 'pngbox-')), data = path.join(tmp, 'data'), out = path.join(tmp, 'out');
for (const [id, box] of [['f1', { x: 0.1, y: 0.1, w: 0.2, h: 0.2 }], ['f2', null]]) {
  fs.mkdirSync(path.join(data, 'feedback', id), { recursive: true });
  fs.writeFileSync(path.join(data, 'feedback', id, 'report.json'), JSON.stringify({ status: 'new', text: 't', box }));
  fs.writeFileSync(path.join(data, 'feedback', id, 'shot.png'), png);
}
pull(data, out);
ok(fs.existsSync(path.join(out, 'f1', 'shot-boxed.png')) && fs.readFileSync(path.join(out, 'f1', 'report.md'), 'utf8').includes('(shot-boxed.png)'), 'pull writes and links the boxed shot');
ok(!fs.existsSync(path.join(out, 'f2', 'shot-boxed.png')) && fs.readFileSync(path.join(out, 'f2', 'report.md'), 'utf8').includes('![screenshot](shot.png)'), 'no box, no boxed shot');
ok(!('boxed' in JSON.parse(fs.readFileSync(path.join(data, 'feedback', 'f1', 'report.json'), 'utf8'))), 'source record not polluted');
fs.rmSync(path.join(out, 'f1', 'shot-boxed.png'));
fs.writeFileSync(path.join(out, 'f1', 'report.md'), fs.readFileSync(path.join(out, 'f1', 'report.md'), 'utf8').replace(/!\[screenshot with[^\n]*\n\nClean: \[shot.png\]\(shot.png\)/, '![screenshot](shot.png)'));
ok(boxExisting(out).join() === 'f1' && fs.existsSync(path.join(out, 'f1', 'shot-boxed.png')), 'backfill');
ok(boxExisting(out).length === 0, 'backfill once');
fs.rmSync(tmp, { recursive: true, force: true });
console.log(`png-box-check: ${n} checks pass`);
