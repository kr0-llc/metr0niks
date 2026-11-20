// ASSET-055 r4: render one scene loop (node capture.mjs <scene> [frames]) -> mp4 + poster. 8 s x 25 fps = 200 frames. Needs playwright (global), ffmpeg, python3 http.server.
import { createRequire } from 'node:module';
import { spawn, spawnSync } from 'node:child_process';
import fs from 'node:fs';
import path from 'node:path';
const require = createRequire('/opt/node22/lib/node_modules/');
const { chromium } = require('playwright');
const scene = process.argv[2], N = Number(process.argv[3] || 200), FPS = 25;
const dir = import.meta.dirname, tmp = process.env.FRAMES || `/tmp/frames-${scene}`;
fs.rmSync(tmp, { recursive: true, force: true }); fs.mkdirSync(tmp, { recursive: true });
const srv = spawn('python3', ['-m', 'http.server', '8766', '--bind', '127.0.0.1'], { cwd: dir, stdio: 'ignore' });
await new Promise(r => setTimeout(r, 800));
const browser = await chromium.launch({ args: ['--use-gl=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
const page = await browser.newPage({ viewport: { width: 1920, height: 1080 } });
page.on('pageerror', e => console.error('pageerror', e.message));
await page.goto(`http://127.0.0.1:8766/loop.html?scene=${scene}`);
await page.waitForFunction('window.READY === true', null, { timeout: 60000 });
for (let i = 0; i < N; i++) {
  const url = await page.evaluate(t => { renderAt(t); return document.getElementById('c').toDataURL('image/jpeg', 0.95); }, i / FPS);
  fs.writeFileSync(path.join(tmp, `f${String(i).padStart(4, '0')}.jpg`), Buffer.from(url.split(',')[1], 'base64'));
}
await browser.close(); srv.kill();
const out = path.join(dir, `ASSET-055-r4-loop-${scene}`);
const crf = process.env.CRF || '27';
const r = spawnSync('ffmpeg', ['-y', '-loglevel', 'error', '-framerate', String(FPS), '-i', path.join(tmp, 'f%04d.jpg'), '-c:v', 'libx264', '-preset', 'slow', '-crf', crf, '-pix_fmt', 'yuv420p', '-movflags', '+faststart', out + '.mp4'], { stdio: 'inherit' });
fs.copyFileSync(path.join(tmp, 'f0000.jpg'), out + '-poster.jpg');
console.log(out + '.mp4', (fs.statSync(out + '.mp4').size / 1e6).toFixed(2) + ' MB');
