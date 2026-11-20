// npm run desk:test: the Project Desk checks that need more than node (Pillow, git), beside the dependency-free
// tests/tools/desk-check.mjs that npm test runs. M1: thumbnails, the pull loop on two local clones.
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { createThumbs } from './media.mjs';
import { startPullLoop } from './server.mjs';

let n = 0;
const ok = (c, m) => { assert.ok(c, m); n++; };
const tmp = fs.mkdtempSync(path.join(os.tmpdir(), 'desk-live-'));

// Thumbnails (Python Pillow): 320, 640 and 1280 wide, cached, alpha kept as WebP.
const th = createThumbs(path.join(tmp, 'thumbs'));
const fmt = await th.ready;
if (fmt === 'none') console.log('desk:test: Pillow missing, thumbnails skipped (the server serves originals)');
else {
  const src = path.join(tmp, 'big.png');
  execFileSync('python3', ['-I', '-c', `from PIL import Image\nImage.new('RGBA', (3000, 2000), (255, 79, 154, 128)).save(${JSON.stringify(src)})`]);
  const stat = fs.statSync(src);
  for (const w of [320, 640, 1280]) {
    const t = await th.get(src, stat, w);
    const size = execFileSync('python3', ['-I', '-c', `from PIL import Image\nim = Image.open(${JSON.stringify(t.file)}); print(im.size[0], im.mode)`]).toString().trim();
    ok(size.startsWith(`${w} `), `thumbnail ${w}: ${size}`);
    if (fmt === 'webp') ok(/RGBA/.test(size), `thumbnail ${w} keeps alpha`);
  }
  const t0 = Date.now(); await th.get(src, stat, 640); ok(Date.now() - t0 < 50, 'cached thumbnail');
  const many = await Promise.all(Array.from({ length: 8 }, () => th.get(src, stat, 320)));
  ok(new Set(many.map(m => m.file)).size === 1, 'concurrent requests share one job');
  const broken = path.join(tmp, 'broken.png'); fs.writeFileSync(broken, 'not a png');
  await assert.rejects(th.get(broken, fs.statSync(broken), 320)); n++;
}
th.close();

// Pull loop: an origin, the desk clone, and a second clone that pushes.
const git = (cwd, ...a) => execFileSync('git', a, { cwd, stdio: ['ignore', 'pipe', 'pipe'] }).toString().trim();
const origin = path.join(tmp, 'origin.git'), desk = path.join(tmp, 'desk'), other = path.join(tmp, 'other');
git(tmp, 'init', '-q', '--bare', '-b', 'main', origin);
git(tmp, 'clone', '-q', origin, other);
for (const [k, v] of [['user.email', 'desk@test'], ['user.name', 'desk test']]) git(other, 'config', k, v);
fs.writeFileSync(path.join(other, 'BOARD.md'), 'one\n'); git(other, 'add', '.'); git(other, 'commit', '-q', '-m', 'one'); git(other, 'push', '-q', 'origin', 'HEAD:main');
git(tmp, 'clone', '-q', origin, desk);
fs.writeFileSync(path.join(other, 'BOARD.md'), 'two\n'); git(other, 'commit', '-q', '-am', 'two'); git(other, 'push', '-q', 'origin', 'HEAD:main');
let changed = 0;
const stop = startPullLoop(desk, () => changed++, 200);
for (let i = 0; i < 50 && !changed; i++) await new Promise(r => setTimeout(r, 100));
stop();
ok(changed === 1 && fs.readFileSync(path.join(desk, 'BOARD.md'), 'utf8') === 'two\n', 'pull loop fast-forwards and reports the change');
ok(stop.state.ok === true && stop.state.head && stop.state.failures === 0, 'pull state ok');
// A pull that fails (origin gone) is recorded for /healthz and the page banner, and never prompts.
fs.rmSync(origin, { recursive: true, force: true });
let flips = 0;
const stop2 = startPullLoop(desk, () => {}, 200, () => flips++);
for (let i = 0; i < 50 && !stop2.state.failures; i++) await new Promise(r => setTimeout(r, 100));
stop2();
ok(stop2.state.ok === false && stop2.state.error && flips === 1, `failed pull recorded: ${stop2.state.error}`);

fs.rmSync(tmp, { recursive: true, force: true });
console.log(`desk:test: ok (${n} checks${fmt === 'none' ? ', no Pillow' : ', thumbnails ' + fmt})`);
