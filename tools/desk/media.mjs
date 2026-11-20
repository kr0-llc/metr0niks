// /media/<path>: files from the repo, read only, under an allowlist of folders (plan section 8), and cached thumbnails.
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import { spawn } from 'node:child_process';
import { pipeline } from 'node:stream';

// Top-level folders the desk may read, plus two files. Never .git, .env*, .mcp.json, .claude/ (no segment may start with a dot).
export const ALLOW_DIRS = ['art', 'lore', 'design', 'decisions', 'content', 'feedback', 'research', 'review', 'tuning-runs', 'level-concepts'];
export const ALLOW_FILES = ['BOARD.md', 'INDEX.md'];
// The game's own audio (Listen tab, Krew radio) lives in Unity; only this folder of unity/ is readable.
export const ALLOW_PREFIXES = ['unity/Assets/Hardlight/Resources/HlAudio/'];

const allowedRel = rel => {
  const segs = rel.split('/');
  if (segs.some(s => !s || s === '.' || s === '..' || s.startsWith('.'))) return false;
  if (segs.length === 1) return ALLOW_FILES.includes(rel);
  return ALLOW_DIRS.includes(segs[0]) || ALLOW_PREFIXES.some(p => rel.startsWith(p));
};

// Files never served even inside an allowed folder: the desk's own config (scheduled-task ids).
export const DENY_FILES = ['review/desk.json'];

// raw: the request path after /media/ exactly as sent (still percent-encoded). Returns { file, rel, stat, type } or { status }.
// Only file types in TYPES are served (anything else under an allowed folder, such as *.key, *.pem or *.log, is 403).
export function resolveMedia(root, raw) {
  let rel;
  try { rel = decodeURIComponent(raw); } catch (e) { return { status: 400 }; }
  if (!rel || rel.includes('\0') || rel.includes('\\') || rel.startsWith('/')) return { status: 403 };
  if (!allowedRel(rel) || !typeOf(rel) || DENY_FILES.includes(rel)) return { status: 403 };
  let realRoot, real;
  try { realRoot = fs.realpathSync(root); real = fs.realpathSync(path.join(realRoot, rel)); } catch (e) { return { status: 404 }; }
  // After symlinks: still inside the repo, still on the allowlist, still a served type.
  const back = path.relative(realRoot, real);
  if (!back || back.startsWith('..') || path.isAbsolute(back)) return { status: 403 };
  const backRel = back.split(path.sep).join('/');
  if (!allowedRel(backRel) || !typeOf(backRel) || DENY_FILES.includes(backRel)) return { status: 403 };
  let stat;
  try { stat = fs.statSync(real); } catch (e) { return { status: 404 }; }
  if (!stat.isFile()) return { status: 404 };
  return { file: real, rel, stat, type: typeOf(backRel) };
}

export const TYPES = {
  png: 'image/png', jpg: 'image/jpeg', jpeg: 'image/jpeg', webp: 'image/webp', gif: 'image/gif', svg: 'image/svg+xml', avif: 'image/avif',
  glb: 'model/gltf-binary', gltf: 'model/gltf+json', bin: 'application/octet-stream',
  mp3: 'audio/mpeg', ogg: 'audio/ogg', wav: 'audio/wav', webm: 'video/webm', mp4: 'video/mp4', m4a: 'audio/mp4', opus: 'audio/ogg',
  md: 'text/plain; charset=utf-8', txt: 'text/plain; charset=utf-8', yaml: 'text/plain; charset=utf-8', yml: 'text/plain; charset=utf-8',
  json: 'application/json; charset=utf-8', jsonl: 'text/plain; charset=utf-8', csv: 'text/plain; charset=utf-8',
  html: 'text/html; charset=utf-8', pdf: 'application/pdf',
};
// null for a type the desk does not serve
export const typeOf = f => TYPES[path.posix.extname(f).slice(1).toLowerCase()] || null;

// Per-type hardening: repo HTML renders sandboxed with no scripts, SVG (shown in <img>) gets nothing active, PDF downloads.
export function typeHeaders(type) {
  if (/^image\/svg/.test(type)) return { 'Content-Security-Policy': "default-src 'none'; style-src 'unsafe-inline'; img-src data:; sandbox" };
  if (/^text\/html/.test(type)) return { 'Content-Security-Policy': "sandbox; default-src 'none'; style-src 'unsafe-inline'; img-src 'self' data:; media-src 'self'; font-src data:" };
  if (type === 'application/pdf') return { 'Content-Security-Policy': 'sandbox', 'Content-Disposition': 'attachment' };
  return {};
}

// Sends a file with ETag, Last-Modified, conditional 304 and a single Range (audio and video seek). The read stream is
// piped with stream.pipeline, so a client that goes away (seek, closed lightbox, navigation) closes the file too.
export function sendFile(req, res, file, stat, type, extra = {}) {
  const etag = `W/"${stat.size.toString(16)}-${Math.floor(stat.mtimeMs).toString(16)}"`;
  const lm = new Date(Math.floor(stat.mtimeMs / 1000) * 1000).toUTCString();
  const head = { 'Content-Type': type, ETag: etag, 'Last-Modified': lm, 'Accept-Ranges': 'bytes', 'Cache-Control': 'private, max-age=60', ...extra, ...typeHeaders(type) };
  const inm = req.headers['if-none-match'], ims = req.headers['if-modified-since'];
  if (inm ? inm.split(/\s*,\s*/).includes(etag) : ims && Date.parse(ims) >= Date.parse(lm)) { res.writeHead(304, head); return res.end(); }
  let start = 0, end = stat.size - 1, status = 200;
  const range = req.headers.range;
  if (range && (!req.headers['if-range'] || req.headers['if-range'] === etag)) {
    const m = /^bytes=(\d*)-(\d*)$/.exec(String(range).trim());
    if (!m || (!m[1] && !m[2])) { res.writeHead(416, { 'Content-Range': `bytes */${stat.size}` }); return res.end(); }
    if (m[1]) { start = +m[1]; end = m[2] ? Math.min(+m[2], stat.size - 1) : stat.size - 1; }
    else { start = Math.max(0, stat.size - +m[2]); }
    if (start > end || start >= stat.size) { res.writeHead(416, { 'Content-Range': `bytes */${stat.size}` }); return res.end(); }
    status = 206; head['Content-Range'] = `bytes ${start}-${end}/${stat.size}`;
  }
  head['Content-Length'] = end - start + 1;
  res.writeHead(status, head);
  if (req.method === 'HEAD' || stat.size === 0) return res.end();
  pipeline(fs.createReadStream(file, { start, end }), res, () => {});
}

// ---------- thumbnails: Python Pillow (as tools/review/build.mjs does), cached in .cache/desk/thumbs ----------
// Long-lived workers read one job per line; WebP when Pillow has it (keeps alpha), else JPEG. No Pillow: the caller
// serves the original. A job that runs past jobMs kills its worker; a dead worker respawns with backoff; the queue is
// bounded (get() rejects with code EQUEUEFULL, the server answers 503).
export const THUMB_WIDTHS = [320, 640, 1280];
const PY = `import sys, os, json
try:
  from PIL import Image, features
  Image.MAX_IMAGE_PIXELS = 120_000_000
  webp = features.check('webp')
except Exception as e:
  print('nopil ' + str(e).replace(chr(10), ' '), flush=True); sys.exit(0)
print('ready ' + ('webp' if webp else 'jpeg'), flush=True)
for line in sys.stdin:
  try:
    s, d, w = json.loads(line)
    im = Image.open(s)
    if im.format == 'JPEG': im.draft('RGB', (w, w * 2))
    im.load()
    alpha = webp and (im.mode in ('RGBA', 'LA', 'PA') or (im.mode == 'P' and 'transparency' in im.info))
    im = im.convert('RGBA' if alpha else 'RGB')
    im.thumbnail((w, w * 2), Image.LANCZOS)
    t = d + '.tmp'
    if webp: im.save(t, 'WEBP', quality=82, method=4)
    else: im.save(t, 'JPEG', quality=84, optimize=True, progressive=True)
    os.replace(t, d)
    print('ok', flush=True)
  except Exception as e:
    print('err ' + str(e).replace(chr(10), ' '), flush=True)
`;

export function createThumbs(cacheDir, { workers = 2, python = process.platform === 'win32' ? 'python' : 'python3', jobMs = 30e3, maxQueue = 200, log = () => {} } = {}) {
  fs.mkdirSync(cacheDir, { recursive: true });
  let fmt = null;           // 'webp' | 'jpeg' once a worker is ready; 'none' when Pillow (or Python) is missing
  let closed = false, resolveReady;
  const pool = [], queue = [], inflight = new Map();
  const stats = { done: 0, failed: 0, timeouts: 0, respawns: 0, rejected: 0 };
  const ready = new Promise(r => { resolveReady = r; });
  const setFmt = f => { if (!fmt || fmt === 'none') fmt = f; resolveReady(fmt); };
  let starting = workers;
  if (!workers) setFmt('none');
  function spawnWorker(slot, attempt = 0) {
    if (closed) return;
    const w = { p: null, busy: null, timer: null, buf: '', ok: false, dead: false, slot };
    pool[slot] = w;
    const gone = why => {
      if (w.dead) return; w.dead = true; clearTimeout(w.timer);
      if (w.busy) { stats.failed++; w.busy.reject(new Error('thumbnail worker ' + why)); w.busy = null; }
      if (!w.ok && fmt === null) { if (--starting <= 0) setFmt('none'); return; }   // never came up: no Pillow, no respawn
      if (closed || fmt === 'none') return;
      const wait = Math.min(30e3, 1000 * 2 ** attempt);
      log(`desk: thumbnail worker ${why}; respawn in ${wait / 1000} s`);
      stats.respawns++;
      setTimeout(() => spawnWorker(slot, w.ok ? 0 : attempt + 1), wait).unref?.();
    };
    try { w.p = spawn(python, ['-I', '-c', PY], { stdio: ['pipe', 'pipe', 'ignore'] }); } catch (e) { return gone('could not start'); }
    w.p.on('error', () => gone('could not start')); w.p.on('exit', () => gone('exited'));
    w.p.stdin.on('error', () => {});
    w.p.stdout.on('data', d => {
      w.buf += d;
      let i;
      while ((i = w.buf.indexOf('\n')) >= 0) {
        const line = w.buf.slice(0, i); w.buf = w.buf.slice(i + 1);
        if (!w.ok) { if (line.startsWith('ready')) { w.ok = true; setFmt(line.split(' ')[1]); pump(); } continue; }
        const job = w.busy; w.busy = null; clearTimeout(w.timer);
        if (job) { if (line === 'ok') { stats.done++; job.resolve(); } else { stats.failed++; job.reject(new Error(line.slice(4) || 'thumbnail failed')); } }
        pump();
      }
    });
  }
  for (let i = 0; i < workers; i++) spawnWorker(i);
  function pump() {
    for (const w of pool) {
      if (!w || !w.ok || w.busy || w.dead || !queue.length) continue;
      const job = queue.shift(); w.busy = job;
      w.timer = setTimeout(() => { stats.timeouts++; try { w.p.kill('SIGKILL'); } catch (e) {} }, jobMs);
      w.p.stdin.write(JSON.stringify([job.src, job.out, job.w]) + '\n');
    }
  }
  // Resolves to { file, type } of the cached thumbnail, or null when Pillow is missing (serve the original).
  async function get(src, stat, w) {
    await ready;
    if (fmt === 'none') return null;
    const f = fmt;
    const key = crypto.createHash('sha1').update(`${src}|${stat.size}|${stat.mtimeMs}|${w}`).digest('hex');
    const out = path.join(cacheDir, `${key}-${w}.${f === 'webp' ? 'webp' : 'jpg'}`);
    const type = f === 'webp' ? 'image/webp' : 'image/jpeg';
    if (fs.existsSync(out)) return { file: out, type };
    if (!inflight.has(out)) {
      if (queue.length >= maxQueue) { stats.rejected++; const e = new Error('thumbnail queue full'); e.code = 'EQUEUEFULL'; throw e; }
      inflight.set(out, new Promise((resolve, reject) => { queue.push({ src, out, w, resolve, reject }); pump(); }).finally(() => inflight.delete(out)));
    }
    await inflight.get(out);
    return { file: out, type };
  }
  const close = () => { closed = true; for (const w of pool) if (w) { clearTimeout(w.timer); try { w.p.kill(); } catch (e) {} } for (const j of queue.splice(0)) j.reject(new Error('closed')); };
  return { get, ready, close, format: () => fmt, stats: () => ({ ...stats, queued: queue.length, live: pool.filter(w => w && w.ok && !w.dead).length }) };
}
