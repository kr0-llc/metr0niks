// The Hardlight web server (TDD-D44): serves the web build the way a host will (.br and .gz go out with Content-Encoding)
// and takes what the game sends back, written under a data folder outside the repo:
//   POST /api/event     one usage event (JSON, 4 KB)          -> events/<yyyy-mm-dd>.ndjson
//   POST /api/raid      one raid's telemetry (JSON, 1 MB)     -> raids/<build>/<id>.json
//   POST /api/feedback  text, box, context, PNG as base64 (6 MB) -> feedback/<id>/{report.json,shot.png}
//   node tools/web/serve.mjs [dir] [port]     default unity/Builds/Hardlight-WebGL on 8377; data in HL_WEB_DATA or ~/.local/share/metr0niks-web
// Nothing a client sends chooses a path: ids are made here, the build id is reduced to [A-Za-z0-9.-].
import http from 'node:http'; import fs from 'node:fs'; import path from 'node:path'; import os from 'node:os'; import crypto from 'node:crypto';
import { fileURLToPath, pathToFileURL } from 'node:url';

const types = { '.html': 'text/html', '.js': 'application/javascript', '.wasm': 'application/wasm', '.data': 'application/octet-stream', '.json': 'application/json', '.css': 'text/css', '.png': 'image/png', '.ico': 'image/x-icon', '.txt': 'text/plain' };
const limits = { '/api/event': 4 << 10, '/api/raid': 1 << 20, '/api/feedback': 6 << 20 };
const safe = (s, n = 40) => String(s ?? '').replace(/[^A-Za-z0-9.-]/g, '_').replace(/^\.+/, '_').slice(0, n) || 'unknown';
const newId = () => new Date().toISOString().replace(/[-:T]/g, '').slice(0, 14) + '-' + crypto.randomBytes(4).toString('hex');

function body(req, max) {
  return new Promise((ok, bad) => {
    const parts = []; let n = 0;
    req.on('data', c => { n += c.length; if (n > max) { bad(Object.assign(new Error('too large'), { status: 413 })); req.destroy(); } else parts.push(c); });
    req.on('end', () => { try { ok(JSON.parse(Buffer.concat(parts).toString('utf8'))); } catch { bad(Object.assign(new Error('bad json'), { status: 400 })); } });
    req.on('error', bad);
  });
}

export function store(data, route, j, now = new Date()) {
  if (j === null || typeof j !== 'object' || Array.isArray(j)) throw Object.assign(new Error('bad json'), { status: 400 });
  const id = newId(); j.received = now.toISOString();
  if (route === '/api/event') {
    fs.mkdirSync(path.join(data, 'events'), { recursive: true });
    fs.appendFileSync(path.join(data, 'events', now.toISOString().slice(0, 10) + '.ndjson'), JSON.stringify(j) + '\n');
  } else if (route === '/api/raid') {
    const dir = path.join(data, 'raids', safe(j.build)); fs.mkdirSync(dir, { recursive: true });
    fs.writeFileSync(path.join(dir, id + '.json'), JSON.stringify(j));
  } else {
    const dir = path.join(data, 'feedback', id); fs.mkdirSync(dir, { recursive: true });
    const png = typeof j.shot === 'string' ? Buffer.from(j.shot, 'base64') : null; delete j.shot;
    if (png && png.length > 8 && png.readUInt32BE(0) === 0x89504e47) fs.writeFileSync(path.join(dir, 'shot.png'), png);
    j.text = String(j.text ?? '').slice(0, 500); j.status = 'new';
    fs.writeFileSync(path.join(dir, 'report.json'), JSON.stringify(j, null, 2));
  }
  return id;
}

export function create(root, data) {
  return http.createServer(async (req, res) => {
    const url = new URL(req.url, 'http://x');
    if (req.method === 'POST' && limits[url.pathname]) {
      try { const id = store(data, url.pathname, await body(req, limits[url.pathname])); res.writeHead(200, { 'Content-Type': 'application/json' }); res.end(JSON.stringify({ ok: true, id })); }
      catch (e) { res.writeHead(e.status || 500); res.end(e.status ? e.message : 'error'); }
      return;
    }
    if (req.method !== 'GET' && req.method !== 'HEAD') { res.writeHead(405); res.end(); return; }
    let rel; try { rel = decodeURIComponent(url.pathname); } catch { res.writeHead(400); res.end(); return; }
    if (rel.endsWith('/')) rel += 'index.html';
    const file = path.join(root, rel);
    if (!file.startsWith(root + path.sep) || !fs.existsSync(file) || fs.statSync(file).isDirectory()) { res.writeHead(404); res.end('not found'); return; }
    const head = {}; let name = file;
    if (name.endsWith('.br')) { head['Content-Encoding'] = 'br'; name = name.slice(0, -3); }
    else if (name.endsWith('.gz')) { head['Content-Encoding'] = 'gzip'; name = name.slice(0, -3); }
    head['Content-Type'] = types[path.extname(name)] || 'application/octet-stream';
    head['Cache-Control'] = rel.startsWith('/Build/') ? 'public, max-age=31536000, immutable' : 'no-cache';   // hashed names never change
    res.writeHead(200, head); if (req.method === 'HEAD') res.end(); else fs.createReadStream(file).pipe(res);
  });
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  const root = path.resolve(process.argv[2] || path.join(path.dirname(fileURLToPath(import.meta.url)), '../../unity/Builds/Hardlight-WebGL'));
  const data = process.env.HL_WEB_DATA || path.join(os.homedir(), '.local/share/metr0niks-web');
  const port = Number(process.argv[3] || 8377);
  create(root, data).listen(port, '127.0.0.1', () => console.log(`Hardlight web build: http://localhost:${port}  (${root}; data ${data})`));
}
