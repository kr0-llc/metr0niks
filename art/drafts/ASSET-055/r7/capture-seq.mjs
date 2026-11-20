// ASSET-055 r7: node capture-seq.mjs <scene> [--fast]  -> ASSET-055-r7-seq-<scene>.mp4 + -poster.jpg (4.5 s, 25 fps, 1920x1080). Needs playwright (global), ffmpeg, python3 http.server.
import { createRequire } from 'node:module';
import { spawn, spawnSync } from 'node:child_process';
import fs from 'node:fs';
import path from 'node:path';
const require = createRequire('/opt/node22/lib/node_modules/');
const { chromium } = require('playwright');
const scene = process.argv[2], FPS = 25, N = 113;
const dir = import.meta.dirname, root = path.resolve(dir, '../../../../'), tmp = `/tmp/seq-${scene}`;
fs.rmSync(tmp, { recursive: true, force: true }); fs.mkdirSync(tmp, { recursive: true });
const srv = spawn('python3', ['-m', 'http.server', '8767', '--bind', '127.0.0.1'], { cwd: root, stdio: 'ignore' });
await new Promise(r => setTimeout(r, 800));
const browser = await chromium.launch();
const page = await browser.newPage({ viewport: { width: 1920, height: 1080 } });
page.on('pageerror', e => console.error('pageerror', e.message));
await page.goto(`http://127.0.0.1:8767/art/drafts/ASSET-055/r7/anim.html?scene=${scene}`);
await page.waitForFunction('window.READY === true', null, { timeout: 60000 }); await page.evaluate(() => document.fonts.ready);
for (let i = 0; i < N; i++) {
  await page.evaluate(t => renderAt(t), i / FPS);
  await page.screenshot({ path: path.join(tmp, `f${String(i).padStart(4, '0')}.jpg`), type: 'jpeg', quality: 92 });
}
await browser.close(); srv.kill();
const out = path.join(dir, `ASSET-055-r7-seq-${scene}`);
spawnSync('ffmpeg', ['-y', '-loglevel', 'error', '-framerate', String(FPS), '-i', path.join(tmp, 'f%04d.jpg'), '-c:v', 'libx264', '-preset', 'slow', '-crf', process.env.CRF || '26', '-pix_fmt', 'yuv420p', '-movflags', '+faststart', out + '.mp4'], { stdio: 'inherit' });
fs.copyFileSync(path.join(tmp, `f${String(N - 1).padStart(4, '0')}.jpg`), out + '-poster.jpg');
console.log(out + '.mp4', (fs.statSync(out + '.mp4').size / 1e6).toFixed(2) + ' MB');
