// tools/web/serve.mjs: static files with encodings, the three POST routes, size caps, no path from the client.
import fs from 'node:fs'; import os from 'node:os'; import path from 'node:path'; import assert from 'node:assert/strict';
import { create } from '../../tools/web/serve.mjs';
const tmp = fs.mkdtempSync(path.join(os.tmpdir(), 'hlweb-')); const root = path.join(tmp, 'site'), data = path.join(tmp, 'data');
fs.mkdirSync(path.join(root, 'Build'), { recursive: true }); fs.writeFileSync(path.join(root, 'index.html'), '<p>hi'); fs.writeFileSync(path.join(root, 'Build', 'a.wasm.br'), 'x');
fs.writeFileSync(path.join(tmp, 'secret.txt'), 'no');
const srv = create(root, data); await new Promise(r => srv.listen(0, '127.0.0.1', r)); const base = 'http://127.0.0.1:' + srv.address().port;
const post = (p, b) => fetch(base + p, { method: 'POST', body: typeof b === 'string' ? b : JSON.stringify(b) });
let n = 0; const ok = (c, m) => { assert.ok(c, m); n++; };
let r = await fetch(base + '/'); ok(r.status === 200 && (await r.text()) === '<p>hi', 'index');
r = await fetch(base + '/Build/a.wasm.br'); ok(r.headers.get('content-encoding') === 'br' && r.headers.get('content-type') === 'application/wasm' && /immutable/.test(r.headers.get('cache-control')), 'br headers');
r = await fetch(base + '/..%2Fsecret.txt'); ok(r.status === 404, 'no escape from the build folder');
r = await post('/api/event', { name: 'raid_start', uid: 'g1' }); ok(r.status === 200, 'event');
ok(fs.readFileSync(path.join(data, 'events', fs.readdirSync(path.join(data, 'events'))[0]), 'utf8').includes('raid_start'), 'event stored');
r = await post('/api/raid', { build: '../../x', level: 1, samples: [] }); ok(r.status === 200, 'raid');
const dirs = fs.readdirSync(path.join(data, 'raids')); ok(dirs.length === 1 && !dirs[0].includes('/') && !dirs[0].startsWith('.'), 'build id cannot leave raids/');
const png = Buffer.concat([Buffer.from([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a]), Buffer.alloc(8)]);
const lab = { mode: 'tuning', preset: 'p "1"', rulesHash: 'abc', changed: [{ key: 'GunDmg', value: 7, default: 4, live: true }], spawned: { total: 2, units: { Drone: 2 } }, possessing: null };
r = await post('/api/feedback', { text: 'x'.repeat(900), surface: 'lab', lab, box: [0.1, 0.1, 0.5, 0.5], shot: png.toString('base64') }); const id = (await r.json()).id;
const rep = JSON.parse(fs.readFileSync(path.join(data, 'feedback', id, 'report.json'), 'utf8'));
ok(rep.text.length === 500 && rep.status === 'new' && rep.shot === undefined && fs.existsSync(path.join(data, 'feedback', id, 'shot.png')), 'feedback stored, text cut, png split out');
ok(rep.surface === 'lab', 'feedback keeps the surface id');
ok(rep.lab && rep.lab.mode === 'tuning' && rep.lab.preset === 'p "1"' && rep.lab.changed[0].key === 'GunDmg' && rep.lab.spawned.units.Drone === 2 && rep.lab.possessing === null, 'feedback keeps the lab object whole');
r = await post('/api/feedback', { text: 'a', shot: Buffer.from('not a png at all').toString('base64') }); const id2 = (await r.json()).id;
ok(!fs.existsSync(path.join(data, 'feedback', id2, 'shot.png')), 'a non-PNG is dropped');
r = await post('/api/event', 'x'.repeat(5000)).catch(() => ({ status: 413 })); ok(r.status === 413, 'size cap');
r = await post('/api/event', '[1]'); ok(r.status === 400, 'not an object');
r = await post('/api/other', {}); ok(r.status === 405, 'unknown route');
// hardening
r = await fetch(base + '/'); ok(r.headers.get('x-content-type-options') === 'nosniff' && r.headers.get('referrer-policy') === 'no-referrer', 'security headers');
const csp = r.headers.get('content-security-policy'); ok(/default-src 'self'/.test(csp) && /wasm-unsafe-eval/.test(csp) && !/\*/.test(csp.replace('https://*.relay.lgp.unity3d.com', '')), 'html carries a CSP without wildcards beyond the Relay QoS host');
const dir = n => (csp.match(new RegExp('(?:^|; )' + n + ' ([^;]*)')) || [])[1] || '';
ok(dir('connect-src').includes('https://player-auth.services.api.unity.com') && dir('connect-src').includes('https://relay-allocations.services.api.unity.com') && dir('connect-src').includes('https://lobby.services.api.unity.com') && dir('connect-src').includes('https://*.relay.lgp.unity3d.com') && !/\*/.test(csp.split('; ').filter(d => !d.startsWith('connect-src ')).join('; ')) && (csp.match(/\*/g) || []).length === 1 && /(^| )wss:/.test(dir('connect-src')), 'connect-src allows the named Unity Services hosts and wss:');
ok(!/https?:|wss?:/.test(dir('script-src') + dir('default-src') + dir('frame-ancestors') + dir('worker-src') + dir('img-src')) && dir('object-src') === "'none'", 'scripts, frames, workers, images and objects stay same-origin');
r = await fetch(base + '/Build/a.wasm.br'); ok(r.headers.get('content-length') === '1', 'Content-Length is the on-disk size (GET)');
r = await fetch(base + '/Build/a.wasm.br', { method: 'HEAD' }); ok(r.status === 200 && r.headers.get('content-length') === '1', 'Content-Length on HEAD');
r = await fetch(base + '/Build/a.wasm.br'); ok(!r.headers.get('content-security-policy') && r.headers.get('x-content-type-options') === 'nosniff', 'CSP on html only, nosniff on all');
r = await fetch(base + '/healthz'); ok(r.status === 200 && (await r.text()) === 'ok', 'healthz');
r = await fetch(base + '/api/event'); ok(r.status === 404, 'GET /api never served');
r = await fetch(base + '/api/feedback/x'); ok(r.status === 404, 'GET /api/* never served');
r = await fetch(base + '/missing'); ok(r.headers.get('x-content-type-options') === 'nosniff', 'headers on errors too');
r = await post('/api/event', { a: 1 }); ok(!r.headers.get('access-control-allow-origin'), 'no CORS headers by default');
r = await fetch(base + '/api/event', { method: 'OPTIONS', headers: { Origin: 'https://evil.example' } }); ok(r.status === 405 && !r.headers.get('access-control-allow-origin'), 'OPTIONS refused for unlisted origin');
r = await fetch(base + '/api/event', { method: 'POST', headers: { Origin: 'https://evil.example' }, body: '{}' }); ok(r.status === 403, 'cross-origin POST refused');
r = await fetch(base + '/api/event', { method: 'POST', headers: { Origin: base }, body: '{"a":1}' }); ok(r.status === 200, 'same-origin POST with Origin ok');
// a data folder inside the served root is never served
const root2 = path.join(tmp, 'site2'), data2 = path.join(root2, 'data'); fs.mkdirSync(data2, { recursive: true }); fs.writeFileSync(path.join(data2, 'report.json'), 'secret'); fs.writeFileSync(path.join(root2, 'index.html'), 'x');
const s2 = create(root2, data2); await new Promise(r => s2.listen(0, '127.0.0.1', r)); r = await fetch('http://127.0.0.1:' + s2.address().port + '/data/report.json'); ok(r.status === 404, 'data folder inside the root is not served'); s2.close();
// sanitising: strings, depth, keys, unknown keys kept
r = await post('/api/event', { name: 'n', long: 'y'.repeat(400), deep: { a: { b: { c: { d: { e: { f: { g: 'x' } } } } } } }, extra: 7 }); 
const evs = fs.readFileSync(path.join(data, 'events', fs.readdirSync(path.join(data, 'events'))[0]), 'utf8').trim().split('\n').map(JSON.parse); const last = evs[evs.length - 1];
ok(last.extra === 7 && JSON.stringify(last.deep).includes('null') && !JSON.stringify(last).includes('"g"'), 'depth limited, unknown keys kept');
r = await post('/api/raid', { build: 'b', note: 'z'.repeat(100000) }); ok(r.status === 200, 'raid with huge string accepted but cut');
const rf = path.join(data, 'raids', 'b', fs.readdirSync(path.join(data, 'raids', 'b'))[0]); ok(JSON.parse(fs.readFileSync(rf, 'utf8')).note.length === 500, 'string field cut to 500');
r = await post('/api/event', { name: 'k'.repeat(3000) }); ok(r.status === 200, 'long field cut to fit event cap');
const many = {}; for (let i = 0; i < 90; i++) many['k' + i] = 'v'.repeat(500); r = await post('/api/feedback', many); ok(r.status === 413, 'whole record over route cap refused');
// screenshots: 4 MB cap after decode, signature required
const sig = Buffer.from([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a]);
r = await post('/api/feedback', { text: 'big', shot: Buffer.concat([sig, Buffer.alloc((4 << 20) + 10)]).toString('base64') }); ok(r.status === 413, 'screenshot over 4 MB refused');
r = await post('/api/feedback', { text: 'ok', shot: Buffer.concat([sig, Buffer.alloc(3 << 20)]).toString('base64') }); const bid = (await r.json()).id; ok(r.status === 200 && fs.statSync(path.join(data, 'feedback', bid, 'shot.png')).size > 3e6, 'screenshot under 4 MB kept');
// rate limits (own server, tiny limits, a fake clock) with the client key from CF-Connecting-IP
let clock = 1e6; const s3 = create(root, path.join(tmp, 'data3'), { rates: { '/api/event': 3, '/api/raid': 2, '/api/feedback': 1 }, now: () => clock });
await new Promise(r => s3.listen(0, '127.0.0.1', r)); const b3 = 'http://127.0.0.1:' + s3.address().port;
const p3 = (route, ip) => fetch(b3 + route, { method: 'POST', headers: ip ? { 'CF-Connecting-IP': ip } : {}, body: '{}' });
const codes = []; for (let i = 0; i < 5; i++) codes.push((await p3('/api/event', '1.1.1.1')).status); ok(codes.join() === '200,200,200,429,429', 'event limit then 429');
ok((await p3('/api/event', '2.2.2.2')).status === 200, 'another client (CF-Connecting-IP) has its own budget');
ok((await p3('/api/raid', '1.1.1.1')).status === 200 && (await p3('/api/raid', '1.1.1.1')).status === 200 && (await p3('/api/raid', '1.1.1.1')).status === 429, 'raid limit is per route');
ok((await p3('/api/feedback', '1.1.1.1')).status === 200 && (await p3('/api/feedback', '1.1.1.1')).status === 429, 'feedback limit');
ok((await p3('/api/event')).status === 200, 'no header falls back to the socket address');
clock += 61000; ok((await p3('/api/event', '1.1.1.1')).status === 200, 'budget returns after a minute');
for (let i = 0; i < 4; i++) await p3('/api/event', 'ip' + i); clock += 61000; await p3('/api/event', 'late');
ok(s3.quota.used > 0, 'quota counts writes'); s3.close();
// storage cap: counter seeded from the folder, writes refused with 507
const d4 = path.join(tmp, 'data4'); fs.mkdirSync(d4); fs.writeFileSync(path.join(d4, 'old.bin'), Buffer.alloc(1000));
const s4 = create(root, d4, { maxBytes: 1200 }); await new Promise(r => s4.listen(0, '127.0.0.1', r)); const b4 = 'http://127.0.0.1:' + s4.address().port;
ok(s4.quota.used === 1000, 'counter seeded by one walk');
let r4 = await fetch(b4 + '/api/event', { method: 'POST', body: JSON.stringify({ a: 'x'.repeat(100) }) }); ok(r4.status === 200, 'under the cap');
r4 = await fetch(b4 + '/api/event', { method: 'POST', body: JSON.stringify({ a: 'x'.repeat(200) }) }); ok(r4.status === 507, 'over the cap: 507'); s4.close();
// http server limits
ok(srv.requestTimeout > 0 && srv.headersTimeout > 0 && srv.maxHeadersCount > 0 && srv.maxHeadersCount <= 100, 'timeouts and header limits set');
// CORS allow list
const s5 = create(root, path.join(tmp, 'data5'), { origins: ['https://lab.example'] }); await new Promise(r => s5.listen(0, '127.0.0.1', r)); const b5 = 'http://127.0.0.1:' + s5.address().port;
r = await fetch(b5 + '/api/event', { method: 'OPTIONS', headers: { Origin: 'https://lab.example' } }); ok(r.status === 204 && r.headers.get('access-control-allow-origin') === 'https://lab.example', 'listed origin: preflight ok');
r = await fetch(b5 + '/api/event', { method: 'POST', headers: { Origin: 'https://lab.example' }, body: '{}' }); ok(r.status === 200 && r.headers.get('access-control-allow-origin') === 'https://lab.example', 'listed origin: POST ok with CORS header');
r = await fetch(b5 + '/api/event', { method: 'POST', body: '{}' }); ok(r.status === 200 && !r.headers.get('access-control-allow-origin'), 'no Origin (desktop): works, no CORS');
r = await fetch(b5 + '/'); ok(!r.headers.get('access-control-allow-origin'), 'GET never CORS'); s5.close();
// /version from build-id.txt, and a symlinked root (autodeploy serves .../deploy/current) still serves and still cannot escape
r = await fetch(base + '/version'); ok(r.status === 404, '/version without build-id.txt: 404');
const rel1 = path.join(tmp, 'rel1'); fs.mkdirSync(path.join(rel1, 'Build'), { recursive: true }); fs.writeFileSync(path.join(rel1, 'index.html'), '<p>one'); fs.writeFileSync(path.join(rel1, 'Build', 'h.wasm.br'), 'y'); fs.writeFileSync(path.join(rel1, 'build-id.txt'), '2026-11-18.abc1234\n');
const link = path.join(tmp, 'current'); fs.symlinkSync(rel1, link);
let clk = 1000; const s6 = create(link, path.join(tmp, 'data6'), { now: () => clk }); await new Promise(r => s6.listen(0, '127.0.0.1', r)); const b6 = 'http://127.0.0.1:' + s6.address().port;
r = await fetch(b6 + '/version'); let v = await r.json(); ok(r.status === 200 && v.buildId === '2026-11-18.abc1234' && !Number.isNaN(Date.parse(v.deployedAt)), '/version reports the build id');
ok(r.headers.get('x-content-type-options') === 'nosniff' && r.headers.get('referrer-policy') === 'no-referrer' && r.headers.get('cache-control') === 'no-store' && r.headers.get('content-type') === 'application/json', '/version has the security headers');
r = await fetch(b6 + '/'); ok(r.status === 200 && (await r.text()) === '<p>one', 'symlinked root serves index.html');
r = await fetch(b6 + '/Build/h.wasm.br'); ok(r.status === 200 && r.headers.get('content-encoding') === 'br', 'symlinked root serves Build files');
r = await fetch(b6 + '/..%2Fsecret.txt'); ok(r.status === 404, 'symlinked root: no escape');
r = await fetch(b6 + '/..%2Frel1%2Findex.html'); ok(r.status === 404, 'symlinked root: no walk out and back in');
const rel2 = path.join(tmp, 'rel2'); fs.mkdirSync(rel2); fs.writeFileSync(path.join(rel2, 'index.html'), '<p>two'); fs.writeFileSync(path.join(rel2, 'build-id.txt'), 'NEW');
fs.symlinkSync(rel2, link + '.t'); fs.renameSync(link + '.t', link);
r = await fetch(b6 + '/version'); v = await r.json(); ok(v.buildId === '2026-11-18.abc1234', '/version is cached for a few seconds');
clk += 6000; r = await fetch(b6 + '/version'); v = await r.json(); ok(v.buildId === 'NEW', '/version follows the swapped link after the cache expires');
r = await fetch(b6 + '/'); ok((await r.text()) === '<p>two', 'swapped link serves the new release'); s6.close();
// the served folder may live inside the data folder (~/.local/share/metr0niks-web/deploy/current): it serves, the data beside it does not
const d7 = path.join(tmp, 'data7'); fs.mkdirSync(path.join(d7, 'deploy', 'rel'), { recursive: true }); fs.mkdirSync(path.join(d7, 'feedback'), { recursive: true });
fs.writeFileSync(path.join(d7, 'deploy', 'rel', 'index.html'), '<p>in'); fs.writeFileSync(path.join(d7, 'deploy', 'state.json'), '{}'); fs.writeFileSync(path.join(d7, 'feedback', 'x.json'), '{}');
fs.symlinkSync(path.join(d7, 'deploy', 'rel'), path.join(d7, 'deploy', 'current'));
const s7 = create(path.join(d7, 'deploy', 'current'), d7); await new Promise(r => s7.listen(0, '127.0.0.1', r)); const b7 = 'http://127.0.0.1:' + s7.address().port;
r = await fetch(b7 + '/'); ok(r.status === 200 && (await r.text()) === '<p>in', 'root inside the data folder still serves');
r = await fetch(b7 + '/..%2Fstate.json'); ok(r.status === 404, 'data beside the served folder is not served');
r = await fetch(b7 + '/..%2F..%2Ffeedback%2Fx.json'); ok(r.status === 404, 'feedback data is not served');
const s8 = create(d7, d7); await new Promise(r => s8.listen(0, '127.0.0.1', r));
r = await fetch('http://127.0.0.1:' + s8.address().port + '/feedback/x.json'); ok(r.status === 404, 'root equal to the data folder serves nothing'); s7.close(); s8.close();
// kr0.space landing: / on the apex host is landing.html, the play host and other paths are the build
const http = await import('node:http');
const getHost = (p, h) => new Promise((res, rej) => http.get(base + p, { headers: { Host: h } }, r => { let b = ''; r.on('data', c => b += c); r.on('end', () => res({ status: r.statusCode, csp: r.headers['content-security-policy'], b })); }).on('error', rej));
let lr = await getHost('/', 'kr0.space'); ok(lr.status === 200 && /play\.kr0\.space/.test(lr.b) && /itch\.io/.test(lr.b) && /<title>Metr0niks<\/title>/.test(lr.b) && /default-src 'self'/.test(lr.csp), 'apex / is the landing page with the CSP');
lr = await getHost('/', 'www.kr0.space:443'); ok(/play\.kr0\.space/.test(lr.b), 'www with a port is the landing page too');
lr = await getHost('/', 'play.kr0.space'); ok(lr.b === '<p>hi', 'play host gets the game');
lr = await getHost('/Build/a.wasm.br', 'kr0.space'); ok(lr.status === 200 && lr.b === 'x', 'apex still serves build files (fonts, art)');
srv.close(); fs.rmSync(tmp, { recursive: true, force: true }); console.log(`web-server-check: ${n} checks pass`);
