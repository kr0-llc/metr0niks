// tools/desk (Project Desk): path guard, Cloudflare Access JWT check, Tailscale logins, the lore agent endpoint, URL-mode desk data, and the server end to end.
// Dependency-free (node:crypto keys, node:http); thumbnails are off here (no Pillow needed), so ?w= serves the original.
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import http from 'node:http';
import crypto from 'node:crypto';
import assert from 'node:assert/strict';
import { ROOT } from '../../tools/rag/lib.mjs';
import { resolveMedia, createThumbs, typeHeaders } from '../../tools/desk/media.mjs';
import { createAccessVerifier, teamOrigin } from '../../tools/desk/access.mjs';
import { createDesk, hostAllowed, checkExposure, watchTree, tailscaleFromEnv } from '../../tools/desk/server.mjs';
import { createAsk } from '../../tools/desk/ask.mjs';
import { buildData, collect } from '../../tools/review/build.mjs';

let n = 0;
const ok = (c, m) => { assert.ok(c, m); n++; };

// ---------- path guard ----------
const tmp = fs.mkdtempSync(path.join(os.tmpdir(), 'desk-'));
const repo = path.join(tmp, 'repo');
const w = (p, s = 'x') => { fs.mkdirSync(path.dirname(path.join(repo, p)), { recursive: true }); fs.writeFileSync(path.join(repo, p), s); };
w('art/a.png'); w('art/sub/b.jpg'); w('BOARD.md'); w('package.json'); w('.env', 'SECRET=1'); w('.env.local', 'S=1'); w('.mcp.json', '{}'); w('.claude/settings.json', '{}');
w('.git/config', '[core]'); w('art/.hidden.png'); w('unity/Assets/Hardlight/Resources/HlAudio/Music/m.mp3'); w('unity/Assets/Other/x.cs');
fs.writeFileSync(path.join(tmp, 'secret.txt'), 'outside');
fs.symlinkSync(path.join(tmp), path.join(repo, 'art/esc'));                         // a folder link out of the repo
fs.symlinkSync(path.join(repo, '.git/config'), path.join(repo, 'art/gitcfg.png'));  // a file link into .git
fs.symlinkSync(path.join(repo, 'package.json'), path.join(repo, 'art/pkg.png'));    // a file link to a non-allowed file
fs.symlinkSync(path.join(repo, 'art/a.png'), path.join(repo, 'review-link.png'));   // top-level link (not allowlisted itself)
const st = p => resolveMedia(repo, p).status || 200;
ok(st('art/a.png') === 200 && st('art/sub/b.jpg') === 200 && st('BOARD.md') === 200, 'allowlisted files are served');
ok(st('unity/Assets/Hardlight/Resources/HlAudio/Music/m.mp3') === 200, 'the game audio folder is served');
ok(st('unity/Assets/Other/x.cs') === 403, 'the rest of unity/ is not');
ok(st('../secret.txt') === 403, '../ is refused');
ok(st('%2e%2e/secret.txt') === 403 && st('art/%2e%2e/%2e%2e/secret.txt') === 403 && st('art%2f..%2f..%2fsecret.txt') === 403, 'encoded ../ is refused');
ok(st('art/..%5c..%5csecret.txt') === 403, 'backslashes are refused');
ok(st('%2Fetc%2Fpasswd') === 403 && st('/etc/passwd') === 403, 'absolute paths are refused');
ok(st('.git/config') === 403 && st('art/../.git/config') === 403 && st('.env') === 403 && st('.env.local') === 403, '.git and .env are refused');
ok(st('.mcp.json') === 403 && st('.claude/settings.json') === 403 && st('art/.hidden.png') === 403, 'dotfiles and .claude are refused');
ok(st('package.json') === 403, 'files outside the allowlist are refused');
ok(st('art/esc/secret.txt') === 403, 'a symlinked folder that leaves the repo is refused');
ok(st('art/gitcfg.png') === 403 && st('art/pkg.png') === 403, 'a symlink to .git or a non-allowlisted file is refused after realpath');
ok(st('art/missing.png') === 404, 'missing files are 404');
w('art/dir.png/x.png'); w('art/key.pem', 'KEY'); w('art/noext'); w('feedback/token.log', 't'); w('review/desk.json', '{}');
ok(st('art/dir.png') === 404, 'a folder is not a file');
ok(st('art/key.pem') === 403 && st('art/noext') === 403 && st('feedback/token.log') === 403, 'only served file types (F7)');
ok(st('review/desk.json') === 403, 'review/desk.json is never served');
fs.symlinkSync(path.join(repo, 'art/key.pem'), path.join(repo, 'art/key-link.png'));
ok(st('art/key-link.png') === 403, 'a .png link to a .pem is refused after realpath');
ok(/default-src 'none'/.test(typeHeaders('image/svg+xml')['Content-Security-Policy']) && !/allow-scripts/.test(typeHeaders('image/svg+xml')['Content-Security-Policy']), 'SVG: nothing active (F6)');
ok(/^sandbox;/.test(typeHeaders('text/html; charset=utf-8')['Content-Security-Policy']) && !/allow-scripts/.test(typeHeaders('text/html; charset=utf-8')['Content-Security-Policy']), 'HTML: sandbox, no scripts');
ok(typeHeaders('application/pdf')['Content-Disposition'] === 'attachment' && typeHeaders('application/pdf')['Content-Security-Policy'] === 'sandbox', 'PDF: sandbox and download');
ok(st('art/%E0%A4%A') === 400, 'bad percent-encoding is 400');
ok(st('art/a.png%00.txt') === 403, 'NUL is refused');

// ---------- Cloudflare Access JWT ----------
const { publicKey, privateKey } = crypto.generateKeyPairSync('rsa', { modulusLength: 2048 });
const other = crypto.generateKeyPairSync('rsa', { modulusLength: 2048 });
const jwk = { ...publicKey.export({ format: 'jwk' }), kid: 'k1', alg: 'RS256', use: 'sig' };
const TEAM = 'kr0test', AUD = 'aud-123', ISS = teamOrigin(TEAM), EMAIL = 'kr0@example.com';
ok(ISS === 'https://kr0test.cloudflareaccess.com' && teamOrigin('https://x.example.com/') === 'https://x.example.com', 'team origin');
const now = 1_800_000_000_000;
const sign = (claims, { key = privateKey, kid = 'k1', alg = 'RS256' } = {}) => {
  const h = Buffer.from(JSON.stringify({ alg, kid, typ: 'JWT' })).toString('base64url');
  const c = Buffer.from(JSON.stringify(claims)).toString('base64url');
  return `${h}.${c}.${crypto.sign('RSA-SHA256', Buffer.from(h + '.' + c), key).toString('base64url')}`;
};
const good = { aud: [AUD], iss: ISS, email: EMAIL, exp: now / 1000 + 600, iat: now / 1000 - 10 };
let fetches = 0;
const verify = createAccessVerifier({ team: TEAM, aud: AUD, emails: EMAIL, now: () => now, fetchKeys: async () => { fetches++; return { keys: [jwk] }; } });
const why = async t => { try { await verify(t); return 'ok'; } catch (e) { return e.message; } };
ok(await why(sign(good)) === 'ok', 'a good token passes');
ok(await why(sign({ ...good, aud: AUD })) === 'ok', 'aud as a string passes');
ok(await why(sign(good, { key: other.privateKey })) === 'bad signature', 'bad signature');
ok(await why(sign({ ...good, aud: ['other'] })) === 'wrong aud', 'wrong aud');
ok(await why(sign({ ...good, iss: 'https://evil.cloudflareaccess.com' })) === 'wrong iss', 'wrong iss');
ok(await why(sign({ ...good, exp: now / 1000 - 3600 })) === 'expired', 'expired');
ok(await why(sign({ ...good, exp: undefined })) === 'expired', 'no exp');
ok(await why(sign({ ...good, email: 'someone@example.com' })) === 'email not allowed', 'wrong email');
ok(await why('') === 'missing token' && await why('a.b') === 'malformed token', 'missing or malformed');
ok(await why(sign(good, { alg: 'HS256' })) === 'alg must be RS256', 'only RS256');
ok(await why(sign(good, { kid: 'nope' })) === 'unknown key id', 'unknown kid');
ok(fetches <= 2, 'keys are cached');
const tampered = sign(good).split('.'); tampered[1] = Buffer.from(JSON.stringify({ ...good, email: EMAIL.toUpperCase(), exp: good.exp + 1 })).toString('base64url');
ok(await why(tampered.join('.')) === 'bad signature', 'a changed payload fails the signature');
assert.throws(() => createAccessVerifier({ team: TEAM, aud: AUD }), /email/); n++;
// F4: single flight, failure backoff, stale-if-error, timeout
{
  let t = now, calls = 0, fail = true;
  const v = createAccessVerifier({ team: TEAM, aud: AUD, emails: EMAIL, now: () => t, retryMs: 30e3, fetchKeys: async () => { calls++; await new Promise(r => setTimeout(r, 5)); if (fail) throw new Error('down'); return { keys: [jwk] }; } });
  const tok = sign(good);
  const res = await Promise.all(Array.from({ length: 20 }, () => v(tok).then(() => 'ok', e => e.message)));
  ok(calls === 1 && res.every(r => /signing keys unavailable \(down\)/.test(r)), 'certs down at start: one fetch for 20 requests, clear error');
  for (let i = 0; i < 10; i++) await v(tok).catch(() => {});
  ok(calls === 1, 'no refetch within the backoff');
  t += 31e3; fail = false;
  ok(await v(tok).then(() => 'ok') === 'ok' && calls === 2, 'recovers after the backoff');
  t += 3600e3 + 1; fail = true;
  const late = sign({ ...good, exp: t / 1000 + 600 });
  ok(await v(late).then(() => 'ok', e => e.message) === 'ok' && calls === 3, 'certs down after an hour: the stale keys still verify');
  const hang = createAccessVerifier({ team: TEAM, aud: AUD, emails: EMAIL, now: () => now, timeoutMs: 50, fetchKeys: () => new Promise(() => {}) });
  const t0 = Date.now(); const m = await hang(tok).then(() => 'ok', e => e.message);
  ok(/timed out/.test(m) && Date.now() - t0 < 2000, 'a hung certs fetch times out');
}

// ---------- URL-mode desk data ----------
const D = buildData({ images: 'urls' });
const json = JSON.stringify(D);
ok(!json.includes('data:image') && !/"data:[a-z]+\//.test(json), 'URL-mode data has no data: URIs');
ok(D.mode === 'server' && D.readonly === true && D.marks && typeof D.marks === 'object', 'server mode, read only, marks injected');
const capped = collect();
const revs = new Map(capped.map(i => [i.id, i.rev]));
ok(D.items.length === capped.length && D.items.every(i => revs.get(i.id) === i.rev), 'same ids and rev as the artifact build');
const imgsOf = it => it.images || [];
const bigArt = D.items.find(i => i.kind === 'art' && imgsOf(i).length > 10);
if (bigArt) ok(imgsOf(capped.find(i => i.id === bigArt.id)).length === 10, 'art specs are not capped at 10');
const bigGal = D.items.find(i => i.kind === 'gallery' && !i.source.includes('/sprites/') && imgsOf(i).length > 40);
if (bigGal) ok(imgsOf(bigGal).length > imgsOf(capped.find(i => i.id === bigGal.id)).length && !bigGal.more, 'galleries are not capped at 24 or 40');
ok(D.items.every(i => imgsOf(i).every(p => D.full[p] === '/media/' + p.split('/').map(encodeURIComponent).join('/'))), 'full covers every image as /media/<path>');
ok(D.items.every(i => imgsOf(i).every(p => (i.kind === 'gallery' ? D.gimgs[p] : D.imgs[p]).endsWith(i.kind === 'gallery' ? '?w=320' : '?w=640'))), 'thumbnail urls');
ok(Object.values(D.served).every(u => u.startsWith('/media/') && /\.(glb|gltf)$/i.test(u)), 'models served as .glb/.gltf');
ok(D.items.filter(i => i.kind === 'audio').every(i => i.audio.served.startsWith('/media/')), 'audio served from /media/');

// ---------- the server ----------
assert.throws(() => checkExposure(['desk.example.com'], null), /nor Tailscale is configured/); n++;
assert.throws(() => createDesk({ root: repo, hosts: ['desk.example.com'], thumbs: createThumbs(path.join(tmp, 't0'), { workers: 0 }), watch: false }), /Access/); n++;
ok((() => { checkExposure([], null); checkExposure(['desk.example.com'], verify); return true; })(), 'localhost without Access, or a tunnel host with Access, is fine (F2)');

const get = (srv, p, { method = 'GET', headers = {}, body = null } = {}) => new Promise((resolve, reject) => {
  const r = http.request({ host: '127.0.0.1', port: srv.address().port, path: p, method, headers }, res => {
    const chunks = []; res.on('data', c => chunks.push(c)); res.on('end', () => resolve({ status: res.statusCode, headers: res.headers, body: Buffer.concat(chunks) }));
  });
  r.on('error', reject); r.end(body);
});
const thumbsOff = createThumbs(path.join(tmp, 'thumbs'), { workers: 0 });
const srv = createDesk({ root: ROOT, thumbs: thumbsOff, watch: false });
await new Promise(r => srv.listen(0, '127.0.0.1', r));
try {
  let r = await get(srv, '/');
  const html = r.body.toString('utf8');
  ok(r.status === 200 && /text\/html/.test(r.headers['content-type']) && html.includes('"mode":"server"') && !html.includes('data:image/jpeg;base64'), 'serves the page with URL-mode data');
  ok(/frame-ancestors 'none'/.test(r.headers['content-security-policy'] || '') && r.headers['x-content-type-options'] === 'nosniff', 'page security headers');
  ok((await get(srv, '/', { headers: { 'If-None-Match': r.headers.etag } })).status === 304, 'page ETag');
  const img = Object.keys(D.full).find(p => /\.png$/i.test(p) && p.startsWith('art/'));
  const real = fs.statSync(path.join(ROOT, img)).size;
  r = await get(srv, D.full[img]);
  ok(r.status === 200 && r.headers['content-type'] === 'image/png' && r.body.length === real && r.headers.etag && r.headers['last-modified'], 'serves a real repo image with ETag');
  ok((await get(srv, D.full[img], { headers: { 'If-None-Match': r.headers.etag } })).status === 304, 'media ETag');
  r = await get(srv, D.full[img] + '?w=320');
  ok(r.status === 200 && r.body.length === real, 'no Pillow: a thumbnail request falls back to the original');
  r = await get(srv, D.full[img], { headers: { Range: 'bytes=0-9' } });
  ok(r.status === 206 && r.body.length === 10 && r.headers['content-range'] === `bytes 0-9/${real}`, 'Range');
  ok((await get(srv, D.full[img], { headers: { Range: `bytes=${real + 10}-` } })).status === 416, 'unsatisfiable Range');
  r = await get(srv, D.full[img], { method: 'HEAD' });
  ok(r.status === 200 && r.body.length === 0 && +r.headers['content-length'] === real, 'HEAD');
  for (const p of ['/media/../package.json', '/media/%2e%2e/package.json', '/media/.git/HEAD', '/media/.env', '/media/.mcp.json', '/media/tools/desk/server.mjs']) {
    const s = (await get(srv, p)).status; ok(s === 403 || s === 404, `refused: ${p} (${s})`);
  }
  ok((await get(srv, '/', { method: 'POST' })).status === 405 && (await get(srv, '/media/BOARD.md', { method: 'PUT' })).status === 405, 'GET and HEAD only');
  ok((await get(srv, '/', { headers: { Host: 'evil.example.com' } })).status === 421, 'unknown Host is refused (DNS rebinding)');
  ok(hostAllowed('localhost:4317') && hostAllowed('127.0.0.1') && !hostAllowed('desk.example.com') && hostAllowed('desk.example.com', ['desk.example.com']), 'host allowlist');
  ok((await get(srv, '/nope')).status === 404, 'unknown route');
  ok((await get(srv, '/healthz')).status === 200, 'healthz');
} finally { srv.close(); }

// F1: aborted media responses close their files.
if (process.platform === 'linux') {
  w('art/big.png', Buffer.alloc(16e6, 7));
  const small = createDesk({ root: repo, thumbs: createThumbs(path.join(tmp, 't3'), { workers: 0 }), watch: false, data: () => ({ ...D }) });
  await new Promise(r => small.listen(0, '127.0.0.1', r));
  const fds = () => fs.readdirSync('/proc/self/fd').length;
  const abort = () => new Promise(resolve => {
    const r = http.request({ host: '127.0.0.1', port: small.address().port, path: '/media/art/big.png' }, res => { res.once('data', () => { r.destroy(); resolve(); }); });
    r.on('error', () => resolve()); r.end();
  });
  await abort(); await new Promise(r => setTimeout(r, 100));
  const before = fds();
  for (let i = 0; i < 50; i++) await abort();
  await new Promise(r => setTimeout(r, 300));
  const after = fds();
  ok(after - before < 10, `50 aborted downloads leave no open files (fds ${before} -> ${after})`);
  small.close();
}

// F3: a watcher error is logged and re-armed, never thrown.
{
  let changes = 0;
  const wt = watchTree(repo, ['art', 'BOARD.md'], () => changes++, 50);
  ok(wt.live().includes('art'), 'watching art');
  const before = changes;
  wt.watcherOf('art').emit('error', Object.assign(new Error('ENOSPC: System limit for number of file watchers reached'), { code: 'ENOSPC' }));
  ok(!wt.live().includes('art') && changes > before, 'a failed watcher is closed and marks the page dirty');
  await new Promise(r => setTimeout(r, 200));
  ok(wt.live().includes('art'), 'and is re-armed');
  wt.close();
}

// F8: thumbnail job timeout, worker respawn, bounded queue (a fake worker that comes up and never answers).
if (process.platform !== 'win32') {
  const fake = path.join(tmp, 'fakepy.sh');
  fs.writeFileSync(fake, '#!/bin/sh\necho ready webp\nexec sleep 30\n'); fs.chmodSync(fake, 0o755);
  const th = createThumbs(path.join(tmp, 't4'), { workers: 1, python: fake, jobMs: 200, maxQueue: 2 });
  await th.ready;
  const mk = i => { const f = path.join(repo, `art/q${i}.png`); fs.writeFileSync(f, 'x' + i); return th.get(f, fs.statSync(f), 320).then(() => 'ok', e => e.code || e.message); };
  const p1 = mk(1); await new Promise(r => setTimeout(r, 30));
  const p2 = mk(2), p3 = mk(3); const p4 = await mk(4);
  ok(p4 === 'EQUEUEFULL', 'a full queue is refused (503)');
  ok(/exited/.test(await p1), 'a hung job times out');
  await new Promise(r => setTimeout(r, 1500));
  const s = th.stats();
  ok(s.timeouts >= 1 && s.respawns >= 1, `the worker is respawned (timeouts ${s.timeouts}, respawns ${s.respawns})`);
  th.close(); await Promise.all([p2, p3]);
}

// With Access on, every route but /healthz needs a verified token.
const locked = createDesk({ root: ROOT, thumbs: createThumbs(path.join(tmp, 't2'), { workers: 0 }), watch: false, access: verify, data: () => ({ ...D }) });
await new Promise(r => locked.listen(0, '127.0.0.1', r));
try {
  ok((await get(locked, '/')).status === 403, 'Access on: no token is refused');
  ok((await get(locked, '/', { headers: { 'Cf-Access-Jwt-Assertion': sign({ ...good, aud: ['x'] }) } })).status === 403, 'Access on: wrong aud is refused');
  ok((await get(locked, '/', { headers: { 'Cf-Access-Jwt-Assertion': sign(good) } })).status === 200, 'Access on: a good header token passes');
  ok((await get(locked, '/media/BOARD.md', { headers: { Cookie: 'a=b; CF_Authorization=' + sign(good) } })).status === 200, 'Access on: the cookie works too');
  let h = await get(locked, '/healthz');
  ok(h.status === 200 && h.body.toString().trim() === '{"ok":true}', 'Access on: /healthz without a token says only ok (F10)');
  h = await get(locked, '/healthz', { headers: { 'Cf-Access-Jwt-Assertion': sign(good) } });
  ok('commit' in JSON.parse(h.body.toString()), 'Access on: /healthz details with a token');
} finally { locked.close(); }

// Tailscale mode: the ts.net host needs an allowed Tailscale-User-Login; localhost passes; the lore agent is same-origin only.
const ts = tailscaleFromEnv({ DESK_TAILSCALE_USERS: ' Owner@Example.com ' });
ok(ts.has('owner@example.com') && tailscaleFromEnv({}) === null, 'Tailscale logins from env');
ok((() => { checkExposure(['kr0-home.example.ts.net'], null, ts); return true; })(), 'a ts.net host with Tailscale logins is fine');
const prompts = [];
const fakeAsk = createAsk({ root: ROOT, run: async prompt => { prompts.push(prompt); return { text: 'The Juggernaut is 8 m. [lore/x.md]\n\nTags: #juggernaut', ms: 5 }; } });
const tsd = createDesk({ root: ROOT, thumbs: createThumbs(path.join(tmp, 't4'), { workers: 0 }), watch: false, tailscale: ts, hosts: ['kr0-home.example.ts.net'], data: () => ({ ...D }), ask: fakeAsk });
await new Promise(r => tsd.listen(0, '127.0.0.1', r));
try {
  const H = 'kr0-home.example.ts.net';
  ok((await get(tsd, '/', { headers: { Host: H } })).status === 403, 'Tailscale: no login is refused');
  ok((await get(tsd, '/', { headers: { Host: H, 'Tailscale-User-Login': 'someone@else.com' } })).status === 403, 'Tailscale: another login is refused');
  ok((await get(tsd, '/', { headers: { Host: H, 'Tailscale-User-Login': 'owner@example.com' } })).status === 200, 'Tailscale: the owner passes');
  ok((await get(tsd, '/')).status === 200, 'Tailscale: localhost still passes');
  const q = JSON.stringify({ question: 'How big is the Juggernaut?', history: [{ role: 'me', text: 'hi' }] });
  ok((await get(tsd, '/api/ask', { method: 'POST', headers: { Host: H, 'Content-Type': 'application/json', 'X-Desk': 'ask' }, body: q })).status === 403, 'ask: refused without the login');
  ok((await get(tsd, '/api/ask', { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: q })).status === 403, 'ask: refused without the X-Desk header (cross-site)');
  ok((await get(tsd, '/api/ask')).status === 405, 'ask: POST only');
  let r = await get(tsd, '/api/ask', { method: 'POST', headers: { Host: H, 'Tailscale-User-Login': 'owner@example.com', 'Content-Type': 'application/json', 'X-Desk': 'ask' }, body: q });
  const j = JSON.parse(r.body.toString());
  ok(r.status === 200 && /Juggernaut/.test(j.text) && Array.isArray(j.sources) && j.sources.length > 0, 'ask: answers with sources');
  ok(prompts.length === 1 && /# Search results/.test(prompts[0]) && /How big is the Juggernaut/.test(prompts[0]) && /kr0: hi/.test(prompts[0]), 'ask: the prompt carries search results, history and the question');
  r = await get(tsd, '/api/ask', { method: 'POST', headers: { 'Content-Type': 'application/json', 'X-Desk': 'ask' }, body: '{"question":""}' });
  ok(r.status === 400, 'ask: empty question is a 400');
  ok((await get(tsd, '/media/BOARD.md', { method: 'POST' })).status === 405, 'Tailscale: other writes stay refused');
} finally { tsd.close(); }

fs.rmSync(tmp, { recursive: true, force: true });
console.log(`desk: ok (${n} checks)`);
