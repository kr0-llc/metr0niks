// The Hardlight web server (TDD-D44): serves the web build the way a host will (.br and .gz go out with Content-Encoding)
// and takes what the game sends back, written under a data folder outside the repo:
//   POST /api/event     one usage event (JSON, 4 KB)          -> events/<yyyy-mm-dd>.ndjson
//   POST /api/raid      one raid's telemetry (JSON, 1 MB)     -> raids/<build>/<id>.json
//   POST /api/feedback  text, box, context, logs, JPEG (or PNG from older builds) as base64 -> feedback/<id>/{report.json,shot.jpg|shot.png,logs.txt}
//   node tools/web/serve.mjs [dir] [port]     default unity/Builds/Hardlight-WebGL on 8377; data in HL_WEB_DATA or ~/.local/share/metr0niks-web
// Nothing a client sends chooses a path: ids are made here, the build id is reduced to [A-Za-z0-9.-].
// Hardened for a public tunnel: see tools/web/README.md (Exposure model).
import http from 'node:http'; import fs from 'node:fs'; import path from 'node:path'; import os from 'node:os'; import crypto from 'node:crypto';
import { fileURLToPath, pathToFileURL } from 'node:url';

const types = { '.html': 'text/html', '.js': 'application/javascript', '.wasm': 'application/wasm', '.data': 'application/octet-stream', '.json': 'application/json', '.css': 'text/css', '.png': 'image/png', '.ico': 'image/x-icon', '.txt': 'text/plain', '.jpg': 'image/jpeg', '.svg': 'image/svg+xml', '.ttf': 'font/ttf', '.woff2': 'font/woff2' };
const limits = { '/api/event': 4 << 10, '/api/raid': 1 << 20, '/api/feedback': 6 << 20 };         // request body caps
const recordCaps = { '/api/event': 4 << 10, '/api/raid': 1 << 20, '/api/feedback': 32 << 10 };      // stored record caps (feedback: report.json without the shot)
const defaultRates = { '/api/event': 60, '/api/raid': 20, '/api/feedback': 6 };                      // per client per minute
const MAX_SHOT = 4 << 20, MAX_LOGS = 200 << 10, MAX_STR = 500, MAX_DEPTH = 6, MAX_KEYS = 100, MAX_ARR = 20000, MAX_CLIENTS = 20000;
const safe = (s, n = 40) => String(s ?? '').replace(/[^A-Za-z0-9.-]/g, '_').replace(/^\.+/, '_').slice(0, n) || 'unknown';
const newId = () => new Date().toISOString().replace(/[-:T]/g, '').slice(0, 14) + '-' + crypto.randomBytes(4).toString('hex');
const fail = (status, message) => Object.assign(new Error(message), { status });

// Every string cut to 500 chars, nesting limited, objects and arrays bounded; unknown keys survive. `shot` (the PNG) and `logs` (the session
// log, capped and scrubbed in store) are exempt at the top level.
export function clean(v, depth = 0, top = false) {
  if (typeof v === 'string') return v.length > MAX_STR ? v.slice(0, MAX_STR) : v;
  if (v === null || typeof v === 'number' || typeof v === 'boolean') return v;
  if (typeof v !== 'object' || depth >= MAX_DEPTH) return null;
  if (Array.isArray(v)) return v.slice(0, MAX_ARR).map(x => clean(x, depth + 1));
  const o = {}; let n = 0;
  for (const k of Object.keys(v)) {
    if (++n > MAX_KEYS) break;
    o[k.slice(0, 100)] = top && (k === 'shot' || k === 'logs') && typeof v[k] === 'string' ? v[k] : clean(v[k], depth + 1);
  }
  return o;
}

export function dirSize(dir) {
  let n = 0;
  for (const e of fs.existsSync(dir) ? fs.readdirSync(dir, { withFileTypes: true }) : []) {
    const p = path.join(dir, e.name);
    if (e.isDirectory()) n += dirSize(p); else if (e.isFile()) n += fs.statSync(p).size;
  }
  return n;
}

function body(req, max) {
  return new Promise((ok, bad) => {
    const parts = []; let n = 0;
    req.on('data', c => { n += c.length; if (n > max) { if (n - c.length <= max) bad(fail(413, 'too large')); parts.length = 0; } else parts.push(c); });   // stop buffering, keep draining until the reply is out
    req.on('end', () => { try { ok(JSON.parse(Buffer.concat(parts).toString('utf8'))); } catch { bad(fail(400, 'bad json')); } });
    req.on('error', bad);
  });
}

// The game scrubs its log (FeedbackLogText.Scrub); this is the second net for older builds and the web: home folders, emails, secrets.
// The email pattern starts only at the start of a run (lookbehind): unanchored, a 300 KB run of word characters with no @ backtracked
// quadratically and held the server for about 100 s (it was 92% of npm test, 2026-12-01).
export function scrubLogs(t) {
  return String(t ?? '').replace(/\/home\/[^/\s"']+/g, '~').replace(/\/Users\/[^/\s"']+/g, '~').replace(/[A-Za-z]:[\\/]+Users[\\/]+[^\\/\s"']+/gi, '~')
    .replace(/(?<![A-Za-z0-9._%+-])[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}/g, '<email>').replace(/\bBearer\s+[A-Za-z0-9._~+/=-]+/gi, 'Bearer ***')
    .replace(/\b(api[_-]?key|access[_-]?token|refresh[_-]?token|token|secret|password|passwd|auth)(\s*[=:]\s*)("?)[^\s"&,;]+/gi, '$1$2$3***');
}
// Keeps the head and the newest tail of a log over max characters.
export function fitLogs(t, max = MAX_LOGS) {
  if (t.length <= max) return t;
  const head = t.slice(0, 4000), tail = t.slice(t.length - (max - 4100));
  return head + `\n[... ${Math.round((t.length - head.length - tail.length) / 1024)} KB of log cut ...]\n` + tail;
}

// quota: { used, max } running byte counter of the data folder (create() seeds it once); omitted in direct calls = no cap.
export function store(data, route, j, now = new Date(), quota = null) {
  if (j === null || typeof j !== 'object' || Array.isArray(j)) throw fail(400, 'bad json');
  j = clean(j, 0, true); const id = newId(); j.received = now.toISOString();
  let png = null, logs = null;
  if (route === '/api/feedback') {
    if (typeof j.shot === 'string') {
      if (j.shot.length > Math.ceil(MAX_SHOT * 4 / 3) + 4) throw fail(413, 'screenshot too large');
      const b = Buffer.from(j.shot, 'base64');
      if (b.length > MAX_SHOT) throw fail(413, 'screenshot too large');
      if (b.length > 8 && b.readUInt32BE(0) === 0x89504e47 && b.readUInt32BE(4) === 0x0d0a1a0a) png = { bytes: b, name: 'shot.png' };
      else if (b.length > 3 && b[0] === 0xff && b[1] === 0xd8 && b[2] === 0xff) png = { bytes: b, name: 'shot.jpg' };   // the game sends JPEG since 2026-12-07
    }
    if (typeof j.logs === 'string' && j.logs.trim()) logs = fitLogs(scrubLogs(j.logs));
    delete j.shot; delete j.logs; j.text = String(j.text ?? '').slice(0, 500); j.status = 'new';
    if (logs) j.logs = { file: 'logs.txt', bytes: Buffer.byteLength(logs) };
  }
  const text = route === '/api/feedback' ? JSON.stringify(j, null, 2) : JSON.stringify(j);
  const size = Buffer.byteLength(text) + (png ? png.bytes.length : 0) + (logs ? Buffer.byteLength(logs) : 0) + 1;
  if (Buffer.byteLength(text) > recordCaps[route]) throw fail(413, 'record too large');
  if (quota && quota.used + size > quota.max) throw fail(507, 'storage full');
  if (route === '/api/event') {
    fs.mkdirSync(path.join(data, 'events'), { recursive: true });
    fs.appendFileSync(path.join(data, 'events', now.toISOString().slice(0, 10) + '.ndjson'), text + '\n');
  } else if (route === '/api/raid') {
    const dir = path.join(data, 'raids', safe(j.build)); fs.mkdirSync(dir, { recursive: true });
    fs.writeFileSync(path.join(dir, id + '.json'), text);
  } else {
    const dir = path.join(data, 'feedback', id); fs.mkdirSync(dir, { recursive: true });
    if (png) fs.writeFileSync(path.join(dir, png.name), png.bytes);
    if (logs) fs.writeFileSync(path.join(dir, 'logs.txt'), logs);
    fs.writeFileSync(path.join(dir, 'report.json'), text);
  }
  if (quota) quota.used += size;
  return id;
}

// Unity Services hosts the game calls from the browser (Authentication anonymous sign-in, Multiplayer Services sessions, Lobby, Relay allocation,
// QoS, CMB, and Relay's per-region QoS probes on `*.relay.lgp.unity3d.com`), read from the package sources in unity/Library/PackageCache. Relay's WebSocket host comes from the allocation response and is not fixed, so only the wss: scheme is open.
const UNITY_HOSTS = ['player-auth', 'lobby', 'relay-allocations', 'qos-discovery', 'cmb'].map(h => `https://${h}.services.api.unity.com`).join(' ') + ' https://*.relay.lgp.unity3d.com';   // the one wildcard: Relay's per-region QoS probe hosts (qos.<region>.relay.lgp.unity3d.com)
const CSP = `default-src 'self'; script-src 'self' 'unsafe-inline' 'wasm-unsafe-eval'; style-src 'self' 'unsafe-inline'; img-src 'self' data: blob:; media-src 'self' blob: data:; font-src 'self' data:; connect-src 'self' data: blob: ${UNITY_HOSTS} wss:; worker-src 'self' blob:; object-src 'none'; base-uri 'none'; form-action 'none'; frame-ancestors 'self'`;

// The kr0.space landing page: / on these hosts gets landing.html (next to this file) instead of the game; every other path is the build as usual.
const LANDING_HOSTS = new Set((process.env.HL_WEB_LANDING_HOSTS || 'kr0.space,www.kr0.space').split(',').map(s => s.trim().toLowerCase()).filter(Boolean));
const LANDING = path.join(path.dirname(fileURLToPath(import.meta.url)), 'landing.html');

// opts: { rates: {route: perMinute}, maxBytes, origins: [..], now: () => ms, landing: path }  (defaults from HL_WEB_MAX_BYTES and HL_WEB_ORIGINS)
export function create(root, data, opts = {}) {
  root = path.resolve(root); data = path.resolve(data);
  const rates = { ...defaultRates, ...(opts.rates || {}) };
  const maxBytes = opts.maxBytes ?? (Number(process.env.HL_WEB_MAX_BYTES) || 5 * 1024 ** 3);
  const origins = new Set(opts.origins ?? (process.env.HL_WEB_ORIGINS || '').split(',').map(s => s.trim()).filter(Boolean));
  const clock = opts.now || Date.now; let ver = null;
  const rootInData = root !== data && root.startsWith(data + path.sep);
  const quota = { used: dirSize(data), max: maxBytes };
  const hits = new Map(); let swept = clock();                      // "route|client" -> timestamps within the last minute
  const limited = (route, client) => {
    const t = clock();
    if (t - swept > 60000 || hits.size > MAX_CLIENTS) {            // prune idle clients; hard bound if everything is fresh
      for (const [k, a] of hits) if (!a.length || t - a[a.length - 1] >= 60000) hits.delete(k);
      if (hits.size > MAX_CLIENTS) hits.clear();
      swept = t;
    }
    const k = route + '|' + client; const a = (hits.get(k) || []).filter(x => t - x < 60000);
    if (a.length >= rates[route]) { hits.set(k, a); return true; }
    a.push(t); hits.set(k, a); return false;
  };
  const srv = http.createServer({ maxHeaderSize: 16 << 10 }, async (req, res) => {
    res.setHeader('X-Content-Type-Options', 'nosniff'); res.setHeader('Referrer-Policy', 'no-referrer');
    const url = new URL(req.url, 'http://x');
    const origin = req.headers.origin;
    const host = req.headers['x-forwarded-host'] || req.headers.host;
    const sameOrigin = !origin || (() => { try { return new URL(origin).host === host; } catch { return false; } })();
    const allowed = !!origin && origins.has(origin);
    if (allowed) { res.setHeader('Access-Control-Allow-Origin', origin); res.setHeader('Vary', 'Origin'); }
    if (req.method === 'OPTIONS') {
      if (!allowed) { res.writeHead(405); res.end(); return; }
      res.writeHead(204, { 'Access-Control-Allow-Methods': 'POST, OPTIONS', 'Access-Control-Allow-Headers': 'Content-Type', 'Access-Control-Max-Age': '600' }); res.end(); return;
    }
    if (req.method === 'POST' && limits[url.pathname]) {
      if (!sameOrigin && !allowed) { res.writeHead(403); res.end('origin not allowed'); return; }
      const cf = req.headers['cf-connecting-ip'];
      const client = (typeof cf === 'string' && cf ? cf.slice(0, 64) : req.socket.remoteAddress) || 'unknown';
      if (limited(url.pathname, client)) { res.writeHead(429, { 'Retry-After': '60' }); res.end('slow down'); return; }
      try { const id = store(data, url.pathname, await body(req, limits[url.pathname]), new Date(), quota); res.writeHead(200, { 'Content-Type': 'application/json' }); res.end(JSON.stringify({ ok: true, id })); }
      catch (e) { res.writeHead(e.status || 500, { Connection: 'close' }); res.end(e.status ? e.message : 'error'); res.on('finish', () => req.destroy()); }
      return;
    }
    if (req.method !== 'GET' && req.method !== 'HEAD') { res.writeHead(405); res.end(); return; }
    if (url.pathname === '/healthz') { res.writeHead(200, { 'Content-Type': 'text/plain', 'Cache-Control': 'no-store' }); res.end('ok'); return; }
    if (url.pathname === '/version') {                                // the build id that is live, from the served folder (cached 5 s; the folder may be a symlink that autodeploy swaps)
      const t = clock(); if (!ver || t - ver.at > 5000) { try { const f = path.join(root, 'build-id.txt'); ver = { at: t, v: { buildId: fs.readFileSync(f, 'utf8').trim(), deployedAt: fs.statSync(f).mtime.toISOString() } }; } catch { ver = { at: t, v: null }; } }
      res.writeHead(ver.v ? 200 : 404, { 'Content-Type': 'application/json', 'Cache-Control': 'no-store' }); res.end(JSON.stringify(ver.v || { error: 'no build-id.txt' })); return;
    }
    const landing = opts.landing ?? LANDING;
    if ((url.pathname === '/' || url.pathname === '/index.html') && LANDING_HOSTS.has(String(host || '').split(':')[0].toLowerCase()) && fs.existsSync(landing)) {
      const body = fs.readFileSync(landing);
      res.writeHead(200, { 'Content-Type': 'text/html', 'Cache-Control': 'no-cache', 'Content-Security-Policy': CSP, 'Content-Length': body.length });
      res.end(req.method === 'HEAD' ? undefined : body); return;
    }
    let rel; try { rel = decodeURIComponent(url.pathname); } catch { res.writeHead(400); res.end(); return; }
    if (rel === '/api' || rel.startsWith('/api/')) { res.writeHead(404); res.end('not found'); return; }
    if (rel.endsWith('/')) rel += 'index.html';
    const file = path.join(root, rel);
    const inData = !rootInData && (file === data || file.startsWith(data + path.sep));   // never serve the data folder (when the root is a folder inside it, e.g. deploy/current, the root itself is fine)
    if (inData || !file.startsWith(root + path.sep) || !fs.existsSync(file) || fs.statSync(file).isDirectory()) { res.writeHead(404); res.end('not found'); return; }
    const head = {}; let name = file;
    if (name.endsWith('.br')) { head['Content-Encoding'] = 'br'; name = name.slice(0, -3); }
    else if (name.endsWith('.gz')) { head['Content-Encoding'] = 'gzip'; name = name.slice(0, -3); }
    head['Content-Type'] = types[path.extname(name)] || 'application/octet-stream';
    head['Cache-Control'] = rel.startsWith('/Build/') ? 'public, max-age=31536000, immutable' : 'no-cache';   // hashed names never change
    if (head['Content-Type'] === 'text/html') head['Content-Security-Policy'] = CSP;
    head['Content-Length'] = fs.statSync(file).size;                  // on-disk size of the (possibly .br/.gz) file, which is what goes out; UnityCache warns without it
    res.writeHead(200, head); if (req.method === 'HEAD') res.end(); else fs.createReadStream(file).pipe(res);
  });
  srv.requestTimeout = 30000; srv.headersTimeout = 10000; srv.keepAliveTimeout = 5000; srv.maxHeadersCount = 50;
  srv.quota = quota;
  return srv;
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  const root = path.resolve(process.argv[2] || path.join(path.dirname(fileURLToPath(import.meta.url)), '../../unity/Builds/Hardlight-WebGL'));
  const data = process.env.HL_WEB_DATA || path.join(os.homedir(), '.local/share/metr0niks-web');
  const port = Number(process.argv[3] || 8377);
  create(root, data).listen(port, '127.0.0.1', () => console.log(`Hardlight web build: http://localhost:${port}  (${root}; data ${data})`));
}
