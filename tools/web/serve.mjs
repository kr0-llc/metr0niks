// Serves the web build locally the way the host will: .br and .gz files go out with Content-Encoding and their real type.
//   node tools/web/serve.mjs [dir] [port]     default unity/Builds/Hardlight-WebGL on 8377
import http from 'node:http'; import fs from 'node:fs'; import path from 'node:path'; import { fileURLToPath } from 'node:url';
const root = path.resolve(process.argv[2] || path.join(path.dirname(fileURLToPath(import.meta.url)), '../../unity/Builds/Hardlight-WebGL'));
const port = Number(process.argv[3] || 8377);
const types = { '.html': 'text/html', '.js': 'application/javascript', '.wasm': 'application/wasm', '.data': 'application/octet-stream', '.json': 'application/json', '.css': 'text/css', '.png': 'image/png', '.ico': 'image/x-icon', '.txt': 'text/plain' };
http.createServer((req, res) => {
  let rel = decodeURIComponent(new URL(req.url, 'http://x').pathname); if (rel.endsWith('/')) rel += 'index.html';
  const file = path.join(root, rel);
  if (!file.startsWith(root) || !fs.existsSync(file) || fs.statSync(file).isDirectory()) { res.writeHead(404); res.end('not found'); return; }
  const head = {}; let name = file;
  if (name.endsWith('.br')) { head['Content-Encoding'] = 'br'; name = name.slice(0, -3); }
  else if (name.endsWith('.gz')) { head['Content-Encoding'] = 'gzip'; name = name.slice(0, -3); }
  head['Content-Type'] = types[path.extname(name)] || 'application/octet-stream';
  res.writeHead(200, head); fs.createReadStream(file).pipe(res);
}).listen(port, '127.0.0.1', () => console.log(`Hardlight web build: http://localhost:${port}  (${root})`));
