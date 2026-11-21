// ASSET-055 r12: node --experimental-websocket capture-seq.mjs <scene> <game|review> [drop] [out-name] [still t]
// Drives the installed Google Chrome headless over the DevTools protocol (no Playwright needed), PNG frames, ffmpeg libx264 CRF 17, yuv420p, faststart.
// Writes ASSET-055-r12-<out-name>(-game).mp4 and -poster.jpg (the last frame). With "still t" it writes one PNG of time t to $TMPDIR instead.
import { spawn, spawnSync } from 'node:child_process';
import fs from 'node:fs';
import path from 'node:path';
const [scene = 'underpass', mode = 'game', opt = 'tilt', name0, still] = process.argv.slice(2);
const name = name0 || { 'underpass': 'undercity-uplink-raid-breaker', 'smelter-row': 'foundry-belt-convoy-breaker', 'freight-yard': 'foundry-belt-sabotage-breaker' }[scene];
const FPS = 25, PORT = 9333 + Math.floor(Math.random() * 400), HTTP = 8790 + Math.floor(Math.random() * 100);
const dir = import.meta.dirname, root = path.resolve(dir, '../../../../'), tmp = `${process.env.TMPDIR || '/tmp'}/seq12-${scene}-${mode}-${opt}`;
fs.rmSync(tmp, { recursive: true, force: true }); fs.mkdirSync(tmp, { recursive: true });
const srv = spawn('python3', ['-m', 'http.server', String(HTTP), '--bind', '127.0.0.1'], { cwd: root, stdio: 'ignore' });
const prof = fs.mkdtempSync('/tmp/c9-');   // Chrome's singleton socket path must be short
const chrome = spawn('google-chrome', ['--headless=new', `--remote-debugging-port=${PORT}`, '--hide-scrollbars', '--no-first-run', '--no-default-browser-check', `--user-data-dir=${prof}`, '--force-device-scale-factor=1', '--window-size=1920,1080', 'about:blank'], { stdio: 'ignore', env: { ...process.env, TMPDIR: '/tmp' } });
const sleep = ms => new Promise(r => setTimeout(r, ms));
let targets; for (let i = 0; i < 50; i++) { try { targets = await (await fetch(`http://127.0.0.1:${PORT}/json/list`)).json(); if (targets.length) break; } catch { } await sleep(200); }
const page = targets.find(t => t.type === 'page');
const ws = new WebSocket(page.webSocketDebuggerUrl); await new Promise(r => ws.onopen = r);
let id = 0; const pend = new Map();
ws.onmessage = m => { const d = JSON.parse(m.data); if (d.id && pend.has(d.id)) { pend.get(d.id)(d); pend.delete(d.id); } };
const cdp = (method, params = {}) => new Promise(r => { const i = ++id; pend.set(i, r); ws.send(JSON.stringify({ id: i, method, params })); });
const ev = async expr => { const r = await cdp('Runtime.evaluate', { expression: expr, awaitPromise: true, returnByValue: true }); if (r.result?.exceptionDetails) throw new Error(JSON.stringify(r.result.exceptionDetails)); return r.result?.result?.value; };
await cdp('Emulation.setDeviceMetricsOverride', { width: 1920, height: 1080, deviceScaleFactor: 1, mobile: false });
await cdp('Page.enable');
await cdp('Page.navigate', { url: `http://127.0.0.1:${HTTP}/art/drafts/ASSET-055/r12/anim.html?scene=${scene}&v=${mode}&opt=${opt}` });
for (let i = 0; i < 300; i++) { const ok = await ev('window.READY === true || (window.ERR || false)'); if (ok === true) break; if (ok) throw new Error(ok); await sleep(100); }
const shot = async f => { const r = await cdp('Page.captureScreenshot', { format: 'png', clip: { x: 0, y: 0, width: 1920, height: 1080, scale: 1 } }); fs.writeFileSync(f, Buffer.from(r.result.data, 'base64')); };
const finish = () => { ws.close(); chrome.kill(); srv.kill(); setTimeout(() => fs.rmSync(prof, { recursive: true, force: true }), 500); };
if (still !== undefined) {
  const f = path.join(process.env.TMPDIR || '/tmp', `r12-${opt}-${mode}-${still}.png`);
  const [t, flags] = still.split(':');
  await ev(`renderAt(${+t}, ${flags === 'plate' ? '{plateOnly:true,noUi:true}' : '{}'})`); await sleep(50); await shot(f); finish(); console.log(f); process.exit(0);
}
const N = Math.round((await ev('window.SEQ_END')) * FPS) + 1;
for (let i = 0; i < N; i++) { await ev(`renderAt(${i / FPS})`); await shot(path.join(tmp, `f${String(i).padStart(4, '0')}.png`)); }
finish();
const out = path.join(dir, `ASSET-055-r12-${name}${mode === 'game' ? '-game' : ''}`);
spawnSync('ffmpeg', ['-y', '-loglevel', 'error', '-framerate', String(FPS), '-i', path.join(tmp, 'f%04d.png'), '-c:v', 'libx264', '-preset', 'slow', '-crf', process.env.CRF || '17', '-tune', 'animation', '-pix_fmt', 'yuv420p', '-movflags', '+faststart', out + '.mp4'], { stdio: 'inherit' });
spawnSync('ffmpeg', ['-y', '-loglevel', 'error', '-i', path.join(tmp, `f${String(N - 1).padStart(4, '0')}.png`), '-q:v', '2', out + '-poster.jpg'], { stdio: 'inherit' });
console.log(out + '.mp4', (fs.statSync(out + '.mp4').size / 1e6).toFixed(2) + ' MB', N, 'frames');
