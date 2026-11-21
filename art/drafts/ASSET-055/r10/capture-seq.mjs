// ASSET-055 r10: node capture-seq.mjs <scene> [review|game|ambient]
//   review  -> ASSET-055-r10-<district>-<mission>-<frame>.mp4 + -poster.jpg (4.5 s)       game -> ASSET-055-r10-<district>-<mission>-<frame>-game.mp4 (2.5 s, what the build does)
//   ambient -> game/<scene>/ambient.mp4 (8 s seamless loop) + poster.jpg
// Everything is read from game/<scene>/sequence.json. Needs playwright (global), ffmpeg, python3 http.server.
import { createRequire } from 'node:module';
import { spawn, spawnSync } from 'node:child_process';
import fs from 'node:fs';
import path from 'node:path';
const require = createRequire('/opt/node22/lib/node_modules/');
const { chromium } = require('playwright');
const scene = process.argv[2], mode = process.argv[3] || 'review', FPS = 25;
const dir = import.meta.dirname, root = path.resolve(dir, '../../../../'), tmp = `${process.env.TMPDIR || '/tmp'}/seq8-${scene}-${mode}`;
fs.rmSync(tmp, { recursive: true, force: true }); fs.mkdirSync(tmp, { recursive: true });
const srv = spawn('python3', ['-m', 'http.server', '8768', '--bind', '127.0.0.1'], { cwd: root, stdio: 'ignore' });
await new Promise(r => setTimeout(r, 800));
const browser = await chromium.launch();
const page = await browser.newPage({ viewport: { width: 1920, height: 1080 } });
page.on('pageerror', e => console.error('pageerror', e.message));
await page.goto(`http://127.0.0.1:8768/art/drafts/ASSET-055/r10/anim.html?scene=${scene}&v=${mode === 'game' ? 'game' : 'review'}`);
await page.waitForFunction('window.READY === true', null, { timeout: 60000 }); await page.evaluate(() => document.fonts.ready);
const N = mode === 'ambient' ? 200 : Math.round((await page.evaluate(() => window.SEQ_END)) * FPS) + 1;
for (let i = 0; i < N; i++) {
  const f = path.join(tmp, `f${String(i).padStart(4, '0')}.jpg`);
  if (mode === 'ambient') { const url = await page.evaluate(t => { renderAmbient(t); return document.getElementById('c').toDataURL('image/jpeg', 0.95); }, i / FPS); fs.writeFileSync(f, Buffer.from(url.split(',')[1], 'base64')); }
  else { await page.evaluate(t => renderAt(t), i / FPS); await page.screenshot({ path: f, type: 'jpeg', quality: 98 }); }
}
await browser.close(); srv.kill();
// File names say district, mission type and frame (kr0 2026-11-21); the scene folders under game/ keep the plate names.
const FILE_NAME = {
  'underpass': 'undercity-uplink-raid-breaker',
  'smelter-row': 'foundry-belt-convoy-breaker',
  'freight-yard': 'foundry-belt-sabotage-breaker',
};
const out = mode === 'ambient' ? path.join(dir, 'game', scene, 'ambient') : path.join(dir, `ASSET-055-r10-${FILE_NAME[scene] || scene}${mode === 'game' ? '-game' : ''}`);
spawnSync('ffmpeg', ['-y', '-loglevel', 'error', '-framerate', String(FPS), '-i', path.join(tmp, 'f%04d.jpg'), '-c:v', 'libx264', '-preset', 'slow', '-crf', process.env.CRF || (mode === 'ambient' ? '24' : '17'), '-pix_fmt', 'yuv420p', '-movflags', '+faststart', out + '.mp4'], { stdio: 'inherit' });
if (mode === 'ambient') fs.copyFileSync(path.join(tmp, 'f0000.jpg'), path.join(dir, 'game', scene, 'poster.jpg'));
else fs.copyFileSync(path.join(tmp, `f${String(N - 1).padStart(4, '0')}.jpg`), out + '-poster.jpg');
console.log(out + '.mp4', (fs.statSync(out + '.mp4').size / 1e6).toFixed(2) + ' MB');
