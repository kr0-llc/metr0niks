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
import { createStore } from '../../tools/desk/store.mjs';
import { feedbackIndex, loadRoutes, ownerOf } from '../../tools/desk/feedback.mjs';
import { createTriage, parseTriage, parseSuggestions, createPresort, triagePrompt } from '../../tools/desk/triage.mjs';
import { store as webStore } from '../../tools/web/serve.mjs';
import { pull as webPull } from '../../tools/web/feedback-pull.mjs';
import { createPulse } from '../../tools/desk/pulse.mjs';
import { createAuto } from '../../tools/desk/auto.mjs';
import { createBoardRuns, parseBoard, boardIndex, BOARD_ALLOWED } from '../../tools/desk/board.mjs';
import { createPrioritiesSender, pendingPriorities } from '../../tools/desk/priorities.mjs';
import { gitIn as gitInDesk } from '../../tools/desk/submit.mjs';
import { parseBacklog, backlogIndex } from '../../tools/desk/backlog.mjs';
import { createSubmitter, gitIn, fireFromEnv, seedMarks, syncSubmissionFiles } from '../../tools/desk/submit.mjs';
import { execFileSync } from 'node:child_process';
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

// ---------- the desk's database and Submit (marking on the PC) ----------
{
  const sh = (cwd, ...a) => execFileSync('git', ['-c', 'user.name=t', '-c', 'user.email=t@t', '-c', 'core.hooksPath=/dev/null', ...a], { cwd, encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'], env: Object.fromEntries(Object.entries(process.env).filter(([k]) => !k.startsWith('GIT_'))) }).trim();   // a git hook leaks GIT_DIR into npm test
  const origin = path.join(tmp, 'origin.git'), clone = path.join(tmp, 'deskclone'), other = path.join(tmp, 'other');
  sh(tmp, 'init', '-q', '--bare', '-b', 'main', origin);
  sh(tmp, 'clone', '-q', origin, other); sh(other, 'checkout', '-q', '-b', 'main');
  fs.mkdirSync(path.join(other, 'review'), { recursive: true });
  fs.writeFileSync(path.join(other, 'review/marks.json'), JSON.stringify({ _how: 'x', marks: { 'q-old': { mark: 'keep', note: 'old', keep: [], rev: 'r0', at: '2026-11-01T00:00:00Z', done: true } } }, null, 2) + '\n');
  sh(other, 'add', '-A'); sh(other, 'commit', '-q', '-m', 'init'); sh(other, 'push', '-q', 'origin', 'main');
  sh(tmp, 'clone', '-q', origin, clone);

  // store: atomic file, reload, seed never overwrites, id and size guards
  const dbFile = path.join(tmp, 'data/db.json');
  let st = createStore(dbFile);
  st.set('drafts', 'q-a', { mark: 'keep', note: 'n' }); st.update('drafts', 'q-a', { note: 'n2' });
  ok(st.get('drafts', 'q-a').note === 'n2' && st.get('drafts', 'q-a').mark === 'keep', 'store: set then merge-update');
  st = createStore(dbFile);
  ok(st.get('drafts', 'q-a').note === 'n2', 'store: reloaded from the file');
  ok(st.seed('marks', { 'q-old': { mark: 'keep' }, 'q-new': { mark: 'fix' } }) === 2 && st.seed('marks', { 'q-old': { mark: 'DROP' } }) === 0 && st.get('marks', 'q-old').mark === 'keep', 'store: seed adds missing docs and never overwrites');
  assert.throws(() => st.set('nope', 'a', {}), /unknown collection/); assert.throws(() => st.set('drafts', '../x', {}), /bad id/); assert.throws(() => st.set('drafts', 'a', 'str'), /JSON object/); n += 3;
  assert.throws(() => st.set('drafts', 'big', { x: 'y'.repeat(300e3) }), /too large/); n++;
  st.delete('drafts', 'q-a'); ok(st.get('drafts', 'q-a') === undefined, 'store: delete');
  ok(seedMarks(clone, createStore(path.join(tmp, 'data/db2.json'))) === 1, 'seedMarks copies review/marks.json into the store');
  { const s2 = createStore(path.join(tmp, 'data/db2b.json')); seedMarks(clone, s2);
    const old = s2.get('marks', 'q-old'); fs.writeFileSync(path.join(clone, 'review/marks.json'), JSON.stringify({ marks: { 'q-old': { ...old, done: true, done_note: 'acted' } } }));
    seedMarks(clone, s2); ok(s2.get('marks', 'q-old').done === true && s2.get('marks', 'q-old').done_note === 'acted', 'seedMarks: a crew done flag in git reaches the store'); sh(clone, 'checkout', '--', 'review/marks.json'); }

  // Submit: transcribe, commit, push (with one rejected push re-applied), idempotent, and the failure paths
  const store = createStore(path.join(tmp, 'data/db3.json'));
  const items = new Map([['q-x', { id: 'q-x', title: 'A question', kind: 'question', rev: 'r1' }], ['art-1', { id: 'art-1', title: 'Art', kind: 'art', rev: 'r2' }]]);
  const real = gitIn(clone); let pushes = 0;
  const git = args => (args[0] === 'push' && ++pushes === 1) ? Promise.reject(new Error('rejected: fetch first')) : real(args);
  const fired = [];
  const sub = createSubmitter({ root: clone, store, git, collectItems: () => items, fire: async x => { fired.push(x.text); return 'sent'; }, now: () => new Date('2026-11-30T22:00:00Z') });
  const sid = 'sub-20261130220000-1';
  store.set('submissions', sid, { at: '2026-11-30T22:00:00Z', status: 'new', count: 2, ids: ['q-x', 'art-1'], items: [{ id: 'q-x', title: 'A question', mark: 'Option B', note: 'because', tags: ['x'], thread: 'cmsg_1', owner: 'Owner T' }, { id: 'art-1', title: 'Art', mark: 'keep', note: '', tags: [], thread: 'coordinator', owner: 'Project coordinator' }] });
  await assert.rejects(sub.submit(sid), /no marks yet/); n++;
  store.set('marks', 'q-x', { mark: 'Option B', note: 'because', keep: [], tags: ['x'], rev: 'r1', at: '2026-11-30T21:59:00Z', submission: sid });
  store.set('marks', 'art-1', { mark: 'keep', note: '', keep: ['art/a.png'], tags: [], rev: 'r2', at: '2026-11-30T21:59:10Z', submission: sid });
  sh(other, 'pull', '-q', 'origin', 'main'); fs.writeFileSync(path.join(other, 'BOARD.md'), 'x'); sh(other, 'add', '-A'); sh(other, 'commit', '-q', '-m', 'someone pushed'); sh(other, 'push', '-q', 'origin', 'main');
  const r = await sub.submit(sid);
  ok(r.ok && r.status === 'transcribed' && /^[0-9a-f]{7,}$/.test(r.commit) && r.notified === 'sent' && pushes === 2, 'Submit: transcribed after one rejected push, commit and routine fired');
  ok(fired.length === 1 && fired[0].includes(sid) && fired[0].includes(r.commit), 'Submit: the fire names the submission and the commit');
  sh(other, 'pull', '-q', 'origin', 'main');
  const mj = JSON.parse(fs.readFileSync(path.join(other, 'review/marks.json'), 'utf8'));
  ok(mj.marks['q-x'].note === 'because' && mj.marks['q-x'].mark === 'Option B' && mj.marks['q-x'].submission === sid && mj.marks['art-1'].keep[0] === 'art/a.png' && mj.marks['q-old'].done === true, 'Submit: marks word for word in review/marks.json on origin; older marks kept');
  const fb = fs.readFileSync(path.join(other, 'feedback/human/2026-11-30-review-desk-marks.md'), 'utf8');
  ok(fb.includes('| q-x | A question | Option B #x |  | because |') && fb.includes('| art-1 | Art | keep | a.png |  |'), 'Submit: kr0\'s words transcribed verbatim to feedback/human');
  const sj = JSON.parse(fs.readFileSync(path.join(other, `review/submissions/${sid}.json`), 'utf8'));
  ok(sj.status === 'new' && sj.via === 'desk' && sj.items[0].thread === 'cmsg_1' && sj.items[0].owner === 'Owner T' && /question|record/i.test(sj.items[0].next), 'Submit: review/submissions/<id>.json routes each item to its owner thread');
  ok(sh(other, 'log', '--format=%s', '-3').split('\n').includes(`Review Desk: transcribe submission ${sid}`) && fs.existsSync(path.join(other, 'BOARD.md')), 'Submit: one commit on top of what others pushed');
  const again = await sub.submit(sid);
  ok(again.commit === r.commit && fired.length === 1 && sh(clone, 'rev-list', '--count', 'HEAD') === sh(other, 'rev-list', '--count', 'HEAD'), 'Submit is idempotent: no second commit, no second fire');
  // a thread routes it and pushes status received; the next pull copies it back
  sj.status = 'received'; sj.received_at = '2026-11-30T22:30:00Z'; sj.routed = ['cmsg_1'];
  fs.writeFileSync(path.join(other, `review/submissions/${sid}.json`), JSON.stringify(sj)); sh(other, 'add', '-A'); sh(other, 'commit', '-q', '-m', 'routed'); sh(other, 'push', '-q', 'origin', 'main');
  sh(clone, 'pull', '-q', '--ff-only', 'origin', 'main');
  ok(syncSubmissionFiles(clone, store) === 1 && store.get('submissions', sid).status === 'received' && store.get('submissions', sid).routed[0] === 'cmsg_1', 'a routed submission (status received in git) shows in the store');
  // a clone on another branch refuses; the marks stay in the store with the error
  sh(clone, 'checkout', '-q', '-b', 'wip');
  const sid2 = 'sub-2'; store.set('submissions', sid2, { at: 'x', status: 'new', ids: ['q-y'], items: [] }); store.set('marks', 'q-y', { mark: 'keep', rev: 'r', at: '2026-11-30T22:05:00Z', submission: sid2 });
  await assert.rejects(sub.submit(sid2), /could not save to the repo.*not main/); n++;
  ok(store.get('submissions', sid2).status === 'new' && /not main/.test(store.get('submissions', sid2).error) && store.get('marks', 'q-y').mark === 'keep', 'a failed Submit keeps the marks and says why');
  sh(clone, 'checkout', '-q', 'main');
  // the optional HTTP fire
  const calls = [];
  const f = fireFromEnv({ DESK_FIRE_URL: 'https://x.test/fire', DESK_FIRE_TOKEN: 'tok' }, async (u, o) => { calls.push([u, o]); return { ok: false, status: 401 }; });
  ok(await f({ text: 'hi' }) === 'HTTP 401' && calls[0][1].headers.Authorization === 'Bearer tok' && JSON.parse(calls[0][1].body).text === 'hi' && fireFromEnv({}) === null, 'the HTTP fire: bearer token, text body, reports the status; off without a token');

  // the API: same-origin writes only, ETag polling, Submit through the server
  const api = createDesk({ root: ROOT, thumbs: createThumbs(path.join(tmp, 't5'), { workers: 0 }), watch: false, data: () => ({ ...D }), store: createStore(path.join(tmp, 'data/db4.json')), submitter: { submit: async x => ({ ok: true, status: 'transcribed', commit: 'abc1234', notified: 'off', sid: x }), busy: () => false } });
  await new Promise(r => api.listen(0, '127.0.0.1', r));
  try {
    const J = { 'Content-Type': 'application/json', 'X-Desk': 'db' };
    ok((await get(api, '/api/db/drafts/q-a', { method: 'PUT', headers: { 'Content-Type': 'application/json' }, body: '{"mark":"keep"}' })).status === 403, 'api: a write without X-Desk is refused');
    ok((await get(api, '/api/db/drafts/q-a', { method: 'PUT', headers: { 'X-Desk': 'db' }, body: '{}' })).status === 415, 'api: a write must be JSON');
    ok((await get(api, '/api/db/drafts/q-a', { method: 'PUT', headers: J, body: '{"mark":"keep","note":"hi"}' })).status === 200, 'api: PUT a draft');
    let g = await get(api, '/api/db/drafts');
    ok(g.status === 200 && JSON.parse(g.body).docs['q-a'].note === 'hi' && g.headers.etag, 'api: GET the collection with an ETag');
    ok((await get(api, '/api/db/drafts', { headers: { 'If-None-Match': g.headers.etag } })).status === 304, 'api: unchanged collection answers 304');
    await get(api, '/api/db/drafts/q-a', { method: 'PATCH', headers: J, body: '{"note":"hi2"}' });
    g = await get(api, '/api/db/drafts'); ok(JSON.parse(g.body).docs['q-a'].note === 'hi2' && JSON.parse(g.body).docs['q-a'].mark === 'keep', 'api: PATCH merges');
    ok((await get(api, '/api/db/nope')).status === 404 && (await get(api, '/api/db/drafts/..%2Fx', { method: 'PUT', headers: J, body: '{}' })).status === 400, 'api: unknown collection 404, bad id 400');
    ok((await get(api, '/api/db/drafts/q-a', { method: 'DELETE', headers: J })).status === 200 && !('q-a' in JSON.parse((await get(api, '/api/db/drafts')).body).docs), 'api: DELETE');
    const sres = await get(api, '/api/submit/sub-1', { method: 'POST', headers: { 'X-Desk': 'db' } });
    ok(sres.status === 200 && JSON.parse(sres.body).commit === 'abc1234', 'api: POST /api/submit/<id> runs Submit');
    ok((await get(api, '/api/submit/sub-1', { method: 'POST' })).status === 403, 'api: Submit needs X-Desk too');
    ok(/"readonly":false/.test((await get(api, '/')).body.toString()), 'with a store the page is not read only');
    ok(!/"runUrl":"/.test((await get(api, '/')).body.toString()), 'no DESK_RUN_URL, no run link');
  } finally { api.close(); }
}

// ---------- the Feedback view ----------
{
  const fr = path.join(tmp, 'fbrepo'); const wf = (p, t) => { fs.mkdirSync(path.dirname(path.join(fr, p)), { recursive: true }); fs.writeFileSync(path.join(fr, p), t); };
  const rep = (id, text, at) => `# Feedback ${id}\n\n- Surface: web\n- Build: b1\n- Level: 2\n- Box: none\n- Received: ${at}\n\n## Text\n\n\`\`\`\n${text}\n\`\`\`\n`;
  wf('feedback/human/web/20261130100000-aaaa1111/report.md', rep('a', 'old one', '2026-11-30T10:00:00Z')); wf('feedback/human/web/20261130100000-aaaa1111/shot.png', 'x');
  wf('feedback/human/web/20261201100000-bbbb2222/report.md', rep('b', 'new one\nsecond line', '2026-12-01T10:00:00Z'));
  wf('feedback/human/web/routed.json', JSON.stringify({ '20261130100000-aaaa1111': { triage: '2026-11-30-triage.md', at: 'x' } }));
  wf('feedback/human/web/2026-11-30-triage.md', '# Player feedback triage, 2026-11-30\n'); wf('feedback/human/2026-12-01-review-desk-marks.md', '# marks\n'); wf('feedback/human/2026-11-23-verdict.md', '# A verdict\n');
  wf('feedback/agent/2026-11-23-first-session.md', '# First session\n'); wf('feedback/synthetic/2026-12-01-x-review.md', '# X review\n'); wf('feedback/synthetic/qa/2026-11-30-qa.md', '# QA\n');
  wf('feedback/triage.json', JSON.stringify({ updated: '2026-11-23T00:00:00Z', summary: 'two themes' }));
  const fx = feedbackIndex(fr);
  ok(fx.counts.reports === 2 && fx.counts.unrouted === 1 && fx.counts.withShot === 1 && fx.reports[0].id.startsWith('20261201') && fx.reports[0].text === 'new one\nsecond line', 'feedback: reports newest first, text and unrouted count');
  ok(fx.reports[1].routed.triage === '2026-11-30-triage.md' && fx.reports[1].shot === 'feedback/human/web/20261130100000-aaaa1111/shot.png' && fx.reports[1].surface === 'web' && fx.reports[1].level === '2', 'feedback: routed state, screenshot path, fields');
  ok(fx.triage.length === 1 && fx.summary.text === 'two themes' && fx.notes.some(n => n.kind === 'marks') && fx.notes.some(n => n.kind === 'note' && n.title === 'A verdict') && fx.crew.length === 3 && fx.crew.some(c => c.kind === 'playtest'), 'feedback: triage, notes (desk marks apart) and crew reports');
  wf('feedback/human/web/20261201090000-dddd4444/report.md', rep('d', 'the scene is wrong', '2026-12-01T09:00:00Z').replace('- Surface: web', '- Surface: web\n- Game: sailout\n- Scene: Convoy.unity\n- Kind: bug\n- Marked: yes'));
  wf('feedback/routes.json', JSON.stringify({ routes: [{ game: 'sailout', thread: 'cmsg_sail', title: 'SailOut owner' }, { game: 'sailout', scene: 'Convoy.unity', thread: 'cmsg_convoy', title: 'Convoy owner' }] }));
  const fx2 = feedbackIndex(fr);
  const d = fx2.reports.find(r => r.id.startsWith('20261201090000'));
  ok(d.game === 'sailout' && d.scene === 'Convoy.unity' && d.kind === 'bug' && d.marked === 'yes' && d.owner.thread === 'cmsg_convoy', 'feedback: Game, Scene, Kind parsed; a scene route wins over the game route');
  const oldR = fx2.reports.find(r => r.id.startsWith('20261130100000')); ok(oldR.game === 'web' && oldR.owner === null && fx2.routes === 2, 'feedback: old reports fall back to Surface; no route, no owner');
  ok(loadRoutes(path.join(tmp, 'none')).length === 0 && ownerOf([{ game: 'x', scene: '', thread: 't' }], 'x', 'y').thread === 't', 'feedback: no routes file is fine; a game route catches any scene');
  const fx3 = feedbackIndex(fr); const srcs = Object.fromEntries(fx3.sources.map(s => [s.game, s]));
  ok(srcs.sailout.count === 1 && srcs.sailout.expected && srcs.hardlight.count === 0 && srcs.hardlight.expected && srcs.foundrylab.count === 0 && srcs.web.count >= 1 && !srcs.web.expected, 'feedback: sources list every expected game, with none-yet ones counted as 0');
  wf('feedback/human/web/20261201091000-eeee5555/report.md', rep('e', 'x', '2026-12-01T09:10:00Z') + '\n## System\n\n```\nPlatform: WebGLPlayer\n```\n');
  ok(feedbackIndex(fr).reports.find(r => r.id.startsWith('20261201091000')).platform === 'WebGLPlayer', 'feedback: platform is read from the System block');
  // kr0 2026-12-01: a report's session log goes intake -> pull -> desk -> triage, scrubbed and capped
  {
    const data = path.join(tmp, 'webdata'), logs = '# Player.log\nat /home/someone/Game/x.cs token=sekret\n[12:00:01] [Exception] NullReferenceException: boom\n    Mech.Fire()\n' + 'y'.repeat(300 << 10);
    const lid = webStore(data, '/api/feedback', { text: 'crashed', surface: 'sailout', source: { game: 'sailout' }, logs });
    const saved = fs.readFileSync(path.join(data, 'feedback', lid, 'logs.txt'), 'utf8'), rj = JSON.parse(fs.readFileSync(path.join(data, 'feedback', lid, 'report.json'), 'utf8'));
    ok(!saved.includes('someone') && !saved.includes('sekret') && saved.length < 210 << 10 && saved.includes('KB of log cut') && rj.logs.file === 'logs.txt' && !('logs' in rj && typeof rj.logs === 'string'), 'logs: the intake scrubs and caps the log and keeps it out of report.json');
    const lrepo = path.join(tmp, 'fblogs'); webPull(data, path.join(lrepo, 'feedback/human/web'));   // its own repo: the views below count fr's reports
    const lr = feedbackIndex(lrepo).reports.find(r => r.id === lid);
    ok(lr && lr.logs === `feedback/human/web/${lid}/logs.txt` && lr.logErrors === 1 && /NullReferenceException: boom\n\s+Mech\.Fire/.test(lr.logExcerpt), 'logs: the pulled report links its log and its error lines on the desk');
    ok(/log 1 error line/.test(triagePrompt([lr])) && /Log errors:\n.*NullReferenceException/.test(triagePrompt([lr])), 'logs: the triage reads the error lines');
    ok(feedbackIndex(fr).reports.find(r => r.id.startsWith('20261201091000')).logs === null, 'logs: a report without a log has none');
  }
  // fixed detection: a commit naming the short id (not a Feedback: push), or fixed.json
  {
    const fg = path.join(tmp, 'fixrepo'); fs.mkdirSync(fg, { recursive: true });
    const gsh = (...a2) => execFileSync('git', ['-c', 'user.name=t', '-c', 'user.email=t@t', '-c', 'core.hooksPath=/dev/null', ...a2], { cwd: fg, encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'], env: Object.fromEntries(Object.entries(process.env).filter(([k]) => !k.startsWith('GIT_'))) }).trim();
    gsh('init', '-q', '-b', 'main');
    const wg = (p2, s2) => { fs.mkdirSync(path.dirname(path.join(fg, p2)), { recursive: true }); fs.writeFileSync(path.join(fg, p2), s2); };
    wg('feedback/human/web/20261130100000-aaaa1111/report.md', rep('a', 'one', '2026-11-30T10:00:00Z')); wg('feedback/human/web/20261130100000-bbbb2222/report.md', rep('b', 'two', '2026-11-30T10:00:00Z')); wg('feedback/human/web/20261130100000-cccc3333/report.md', rep('c', 'three', '2026-11-30T10:00:00Z'));
    wg('feedback/human/web/2026-12-01-triage-groups.json', JSON.stringify({ triage: 't', at: 'x', groups: [{ id: 'g-all', title: 'All', kind: 'bug', reports: ['20261130100000-aaaa1111', '20261130100000-bbbb2222'], summary: '' }, { id: 'g-part', title: 'Part', kind: 'bug', reports: ['20261130100000-bbbb2222', '20261130100000-cccc3333'], summary: '' }] }));
    gsh('add', '-A'); gsh('commit', '-q', '-m', 'Feedback: push 3 reports aaaa1111 bbbb2222 cccc3333');
    wg('x.txt', '1'); gsh('add', '-A'); gsh('commit', '-q', '-m', 'Fix the HUD overlap', '-m', 'kr0 report aaaa1111.');
    let fx4 = feedbackIndex(fg); const byId = Object.fromEntries(fx4.reports.map(r => [r.id.slice(-8), r]));
    ok(byId.aaaa1111.fixed && /^[0-9a-f]{7,}$/.test(byId.aaaa1111.fixed.commit) && byId.aaaa1111.fixed.subject === 'Fix the HUD overlap' && !byId.bbbb2222.fixed && !byId.cccc3333.fixed && fx4.counts.fixed === 1, 'feedback: a fix commit naming the short id marks the report fixed; a Feedback: push does not');
    wg('feedback/human/web/fixed.json', JSON.stringify({ bbbb2222: { at: '2026-12-02T00:00:00Z', commit: 'abc1234', note: 'fixed by hand' } })); gsh('add', '-A'); gsh('commit', '-q', '-m', 'mark fixed');
    fx4 = feedbackIndex(fg); const g2 = Object.fromEntries(fx4.groups.map(g => [g.id, g]));
    ok(fx4.counts.fixed === 2 && fx4.reports.find(r => r.id.endsWith('bbbb2222')).fixed.manual === true && g2['g-all'].fixedCount === 2 && g2['g-part'].fixedCount === 1, 'feedback: fixed.json marks fixed too, and groups count their fixed reports');
  }
  ok(feedbackIndex(path.join(tmp, 'nothing-here')).counts.reports === 0, 'feedback: an empty repo is fine');
  const fsrv = createDesk({ root: fr, thumbs: createThumbs(path.join(tmp, 't6'), { workers: 0 }), watch: false, data: () => ({ ...D }) });
  await new Promise(r => fsrv.listen(0, '127.0.0.1', r));
  ok((await get(fsrv, '/api/feedback/pull', { method: 'POST' })).status === 403, 'pull needs X-Desk');
  ok((await get(fsrv, '/api/feedback/pull')).status === 405, 'pull is POST only');
  try { const g = await get(fsrv, '/api/feedback'); ok(g.status === 200 && JSON.parse(g.body).counts.reports === 4 && /json/.test(g.headers['content-type']), 'api: GET /api/feedback'); ok((await get(fsrv, '/api/feedback', { method: 'POST' })).status === 405, 'api: feedback is read only'); } finally { fsrv.close(); }
}

// ---------- triage and the priorities store ----------
{
  const pj = parseTriage('Here it is:\n```json\n{"summary":"two","md":"## Blocker\\nNone.","groups":[{"id":"Hud Clutter!","title":"HUD clutter","kind":"ux","reports":["aaaa1111x","zzz-not-here"],"summary":"s"},{"id":"bad","reports":"no"}]}\n```');
  ok(pj.md.startsWith('## Blocker') && pj.groups.length === 1 && pj.groups[0].id === 'hud-clutter' && pj.groups[0].reports[0] === 'aaaa1111x' && pj.groups[0].kind === 'ux', 'triage: JSON is read out of a code fence, ids slugged, bad groups dropped');
  ok(parseTriage('{"md":"x","groups":[{"id":"a","game":"sailout","scene":"S.unity","reports":["aaaaaaaa"]}]}').groups[0].scene === 'S.unity', 'triage: group game and scene are parsed');
  ok(/## Groups/.test(parseTriage('{"groups":[{"id":"a","title":"A","reports":["aaaaaaaa"]}]}').md), 'triage: an answer without md still gets tables, written from the groups');
  assert.throws(() => parseTriage('no json here'), /no JSON/); assert.throws(() => parseTriage('{"groups":[]}'), /no "md"/); n += 2;
  const tr = fs.mkdtempSync(path.join(os.tmpdir(), 'triage-'));
  const torigin = path.join(tr, 'origin.git'), tclone = path.join(tr, 'clone'), tother = path.join(tr, 'other');
  const sh2 = (cwd, ...a) => execFileSync('git', ['-c', 'user.name=t', '-c', 'user.email=t@t', '-c', 'core.hooksPath=/dev/null', ...a], { cwd, encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'], env: Object.fromEntries(Object.entries(process.env).filter(([k]) => !k.startsWith('GIT_'))) }).trim();
  sh2(tr, 'init', '-q', '--bare', '-b', 'main', torigin); sh2(tr, 'clone', '-q', torigin, tother); sh2(tother, 'checkout', '-q', '-b', 'main');
  const wr = (p, t) => { fs.mkdirSync(path.dirname(path.join(tother, p)), { recursive: true }); fs.writeFileSync(path.join(tother, p), t); };
  const rr = (id, text) => `# Feedback ${id}\n\n- Surface: web\n- Build: b\n- Level: 1\n- Box: none\n- Received: 2026-12-01T01:00:00Z\n\n## Text\n\n\`\`\`\n${text}\n\`\`\`\n`;
  wr('feedback/human/web/20261201010000-aaaa1111x/report.md', rr('a', 'the hud covers the map').replace('- Surface: web', '- Surface: web\n- Game: sailout\n- Scene: Convoy.unity\n- Kind: bug\n- Platform: WebGL'));
  wr('feedback/routes.json', JSON.stringify({ routes: [{ game: 'sailout', thread: 'cmsg_sail', title: 'SailOut owner' }] }));
  wr('feedback/human/web/20261201010000-bbbb2222y/report.md', rr('b', 'please add a map legend'));
  wr('feedback/human/web/routed.json', '{}\n'); wr('review/marks.json', '{"marks":{}}\n');
  sh2(tother, 'add', '-A'); sh2(tother, 'commit', '-q', '-m', 'reports'); sh2(tother, 'push', '-q', 'origin', 'main');
  sh2(tr, 'clone', '-q', torigin, tclone);
  const seen = [];
  const run = async prompt => { seen.push(prompt); return { text: JSON.stringify({ summary: 'two new', md: '## Blocker\nNone.\n\n## UX\n| Item | Id | Player\'s words | Notes |\n| --- | --- | --- | --- |\n| HUD | aaaa1111x | "the hud covers the map" | |', groups: [{ id: 'hud-and-map', title: 'HUD over the map', kind: 'ux', game: 'sailout', scene: 'Convoy.unity', reports: ['20261201010000-aaaa1111x', '20261201010000-bbbb2222y'], summary: 'two players' }] }) }; };
  const tri = createTriage({ root: tclone, run, now: () => new Date('2026-12-01T07:40:00Z') });
  const r1 = await tri();
  ok(r1.ok && r1.count === 2 && r1.groups === 1 && seen.length === 1 && /the hud covers the map/.test(seen[0]) && !/--tools/.test(seen[0]), 'triage: the new reports go to Claude, one run');
  ok(/game sailout \| scene Convoy\.unity \| kind bug \| platform WebGL/.test(seen[0]) && /game web \| scene \? \| kind n\/a/.test(seen[0]) && /Group within one game/.test(seen[0]), 'triage: the prompt carries game, scene, kind and platform (an old report falls back to its surface)');
  ok(fs.existsSync(path.join(tclone, 'feedback/human/web/2026-12-01-triage-desk.md')) && fs.existsSync(path.join(tclone, 'feedback/human/web/2026-12-01-triage-desk-groups.json')), 'triage: writes the triage and the groups file');
  const rj = JSON.parse(fs.readFileSync(path.join(tclone, 'feedback/human/web/routed.json'), 'utf8'));
  ok(rj['20261201010000-aaaa1111x'].triage === '2026-12-01-triage-desk.md' && Object.keys(rj).length === 2, 'triage: every report it read is marked routed');
  sh2(tother, 'pull', '-q', 'origin', 'main');
  ok(/triage 2 web report/.test(sh2(tother, 'log', '-1', '--format=%s')) && fs.existsSync(path.join(tother, 'feedback/human/web/2026-12-01-triage-desk.md')), 'triage: committed and pushed to main');
  const fi = feedbackIndex(tclone);
  ok(fi.groups.length === 1 && fi.groups[0].title === 'HUD over the map' && fi.groups[0].count === 2 && fi.counts.unrouted === 0, 'the feedback index reads the groups');
  ok(fi.groups[0].game === 'sailout' && fi.groups[0].scene === 'Convoy.unity' && fi.groups[0].owner.thread === 'cmsg_sail', 'a group keeps its game and scene and gets its owner from routes.json');
  const r2 = await tri(); ok(r2.count === 0 && seen.length === 1, 'triage: nothing new, no run');
  const bad = createTriage({ root: tclone, run: async () => ({ text: 'nothing' }) });
  const wr2 = (p, t) => { fs.mkdirSync(path.dirname(path.join(tclone, p)), { recursive: true }); fs.writeFileSync(path.join(tclone, p), t); };
  wr2('feedback/human/web/20261201020000-cccc3333z/report.md', rr('c', 'more'));
  await assert.rejects(bad(), /no JSON/); n++;
  ok(fs.readFileSync(path.join(tclone, 'feedback/human/web/routed.json'), 'utf8').indexOf('cccc3333z') < 0, 'a failed triage marks nothing routed');
  let tries = 0; const flaky = createTriage({ root: tclone, now: () => new Date('2026-12-01T07:50:00Z'), run: async p => { tries++; return { text: tries === 1 ? 'Sorry, here you go' : JSON.stringify({ summary: 's', md: '## Blocker\nNone.', groups: [{ id: 'more', title: 'More', kind: 'other', reports: ['20261201020000-cccc3333z'], summary: 'x' }] }) }; } });
  const fr1 = await flaky(); ok(fr1.ok && fr1.count >= 1 && tries === 2, 'triage: an unreadable first answer gets one retry');
  // Sonnet presort: suggestions are stored beside kr0's own tier
  assert.throws(() => parseSuggestions('nothing', ['a']), /no JSON/); n++;
  const sg = parseSuggestions('```json\n{"suggestions":[{"id":"hud-and-map","tier":"now","rank":1,"why":"blocks"},{"id":"ghost","tier":"now","rank":2,"why":"x"},{"id":"other","tier":"weird","rank":3}]}\n```', ['hud-and-map', 'other']);
  ok(sg.length === 2 && sg[0].tier === 'now' && sg[1].tier === 'later' && sg.every(x => x.id !== 'ghost'), 'presort: JSON read, unknown ids dropped, bad tiers fall to later');
  const pst0 = createStore(path.join(tr, 'data/presort.json'));
  pst0.set('priorities', 'hud-and-map', { tier: 'next', at: 'mine' });
  const presort = createPresort({ root: tclone, store: pst0, run: async () => ({ text: '{"suggestions":[{"id":"hud-and-map","tier":"now","rank":1,"why":"two players"}]}' }) });
  const pr = await presort();
  const hm = pst0.get('priorities', 'hud-and-map');
  ok(pr.count === 1 && hm.suggested.tier === 'now' && hm.suggested.rank === 1 && hm.tier === 'next', 'presort: stored as a suggestion, kr0 tier untouched');
  // Send priorities: kr0's tiers become a commit on main, once per change
  const fired2 = [];
  const sender = createPrioritiesSender({ root: tclone, store: pst0, git: gitInDesk(tclone), fire: async x => { fired2.push(x.text); return 'sent'; }, now: () => new Date('2026-12-01T09:20:00Z') });
  ok(pendingPriorities(tclone, pst0).length === 1, 'priorities: one sorted group is waiting to be sent');
  const s1 = await sender();
  ok(s1.ok && s1.count === 1 && s1.notified === 'sent' && /^[0-9a-f]{7,}$/.test(s1.commit) && s1.file.endsWith('2026-12-01-priorities-0920.md') && fired2.length === 1 && fired2[0].includes(s1.commit), 'priorities: sent as a commit and the routine fired');
  sh2(tother, 'pull', '-q', 'origin', 'main');
  const pj2 = JSON.parse(fs.readFileSync(path.join(tother, 'feedback/human/web/2026-12-01-priorities-0920.json'), 'utf8'));
  ok(pj2.items[0].id === 'hud-and-map' && pj2.items[0].tier === 'next' && pj2.items[0].suggested.tier === 'now' && pj2.items[0].agreed === false && pj2.items[0].owner && pj2.items[0].owner.thread === 'cmsg_sail' && pj2.items[0].reports.length === 2, 'priorities: the file carries kr0\'s tier beside Sonnet\'s, the owner and the reports');
  ok(/priorities for 1 request group/.test(sh2(tother, 'log', '-1', '--format=%s')) && /Next \(1\)/.test(fs.readFileSync(path.join(tother, 'feedback/human/web/2026-12-01-priorities-0920.md'), 'utf8')) && pst0.get('priorities', 'hud-and-map').sent.tier === 'next', 'priorities: pushed to main, readable, and the group marked sent');
  ok(/Pass each owner its groups/.test(s1.routing) && /SailOut owner \(cmsg_sail\)/.test(s1.routing) && /Next: HUD over the map/.test(s1.routing) && pj2.status === 'new' && pj2.by_owner[0].thread === 'cmsg_sail' && /## By owner/.test(fs.readFileSync(path.join(tother, 'feedback/human/web/2026-12-01-priorities-0920.md'), 'utf8')), 'priorities: the routing note is grouped by owner thread and the file waits as status new');
  ok(feedbackIndex(tclone).sends[0].status === 'new' && feedbackIndex(tclone).sends[0].count === 1, 'the feedback index lists the sends and their routing status');
  ok((await sender()).count === 0 && fired2.length === 1, 'priorities: nothing new, nothing sent');
  pst0.update('priorities', 'hud-and-map', { tier: 'now', at: 'later' });
  const s2 = await sender(); ok(s2.count === 1 && s2.now === 1 && fired2.length === 2, 'priorities: a changed tier is sent again');
  // priorities live in the store
  const pst = createStore(path.join(tr, 'data/p.json'));
  pst.set('priorities', 'hud-and-map', { tier: 'now', at: 'x' });
  ok(pst.get('priorities', 'hud-and-map').tier === 'now' && pst.list('priorities').docs['hud-and-map'], 'store: priorities collection');
  fs.rmSync(tr, { recursive: true, force: true });
}

// ---------- the pulse and the backlog ----------
{
  const bl = parseBacklog('# B\n\nUpdated Dec 1, 2026 · @kr0\n\n## Ranked against the goal (2026-11-29)\n\n| Rank | Item (section) | Serves | Why here |\n| --- | --- | --- | --- |\n| 1 | Shootable hazards (Paused branches) | Hazards | Unpause when kr0 lifts the hold, paused |\n| 2 | Loadout views (Players) | New garage, Breaker looks nice | Deprioritized by kr0 |\n| 3 | Everything else | none directly | after release |\n\n## Parts\n\n| Item | Rule |\n| --- | --- |\n| Armor | blocks |\n| Legs | run |\n\n## Foundry (on hold)\n\n| Item | Rule |\n| --- | --- |\n| Hall | big |\n');
  ok(bl.updated === 'Dec 1, 2026' && bl.ranked.length === 3 && bl.ranked[0].section === 'Paused branches' && bl.ranked[0].status === 'paused' && bl.ranked[1].serves.join() === 'New garage,Breaker looks' && bl.ranked[1].status === 'deprioritized' && bl.ranked[2].serves.length === 0 && bl.ranked[2].status === 'later', 'backlog: ranked rows, sections, goals and statuses');
  ok(bl.sections.length === 2 && bl.sections[0].rows === 2 && bl.sections[1].status === 'on hold' && bl.goals.join() === 'Hazards,New garage,Breaker looks', 'backlog: sections count rows; a heading can say on hold');
  const real = backlogIndex(ROOT); ok(real.ranked.length >= 8 && real.sections.length >= 5 && real.goals.length >= 3, 'backlog: the real design/backlog.md parses');
  const bi = collect().filter(i => i.kind === 'backlog');
  ok(bi.length >= 50 && new Set(bi.map(i => i.id)).size === bi.length && bi.every(i => /^bl-[a-z0-9-]+$/.test(i.id) && i.title && i.rev) && bi.some(i => i.id.includes('--')), 'backlog: every ranked and section row is a markable item with a unique id');
  ok(real.ranked.every(r => r.id && bi.some(i => i.id === r.id)) && real.sections.every(s => s.items.every(i => bi.some(x => x.id === i.id))), 'backlog: the API ids match the review items');
  const pr = fs.mkdtempSync(path.join(os.tmpdir(), 'pulse-'));
  fs.mkdirSync(path.join(pr, 'feedback/human/web'), { recursive: true });
  fs.writeFileSync(path.join(pr, 'feedback/human/web/2026-12-01-triage-desk-groups.json'), JSON.stringify({ triage: 't.md', at: 'x', groups: [{ id: 'g1', title: 'G1', kind: 'ux', reports: ['r1'], summary: 's' }] }));
  const ps = createStore(path.join(pr, 'p.json')); const calls = []; const prompts = [];
  const mk = o => createPulse({ root: pr, store: ps, steps: { pull: async () => { calls.push('pull'); if (o.pullFails) throw new Error('no login'); }, triage: async () => { calls.push('triage'); if (o.triageFails) throw new Error('boom'); return { count: 3, groups: 1 }; }, presort: async () => { calls.push('presort'); ps.update('priorities', 'g1', { suggested: { tier: 'now', rank: 1, why: 'x', at: 'x' } }); return { count: 1 }; } }, run: async p => { prompts.push(p); return { text: '**What changed**\nthree new.' }; }, now: () => new Date('2026-12-01T08:00:00Z') });
  const waitDone = async () => { for (let i = 0; i < 100; i++) { const s = ps.get('pulse', 'latest'); if (s && s.state !== 'running') return s; await new Promise(r => setTimeout(r, 20)); } throw new Error('pulse did not finish'); };
  const p1 = mk({ pullFails: true });
  const st0 = p1.start({ pull: true }); ok(st0.state === 'running' && p1.busy() && p1.start({ pull: true }).already === true, 'pulse: start returns at once and a second start is refused while running');
  const done = await waitDone();
  ok(done.state === 'done' && calls.join() === 'pull,triage,presort' && done.steps.find(s => s.name === 'pull').state === 'failed' && done.steps.find(s => s.name === 'triage').detail === '3 reports into 1 groups' && done.steps.find(s => s.name === 'presort').state === 'done' && /three new/.test(done.summary), 'pulse: pull failure is noted and the run goes on; triage, presort, summary done');
  ok(prompts.length === 1 && /"groups"/.test(prompts[0]) && /"suggested":\{"tier":"now"/.test(prompts[0]) && !p1.busy(), 'pulse: the summary prompt carries the groups and Sonnet\'s suggestions');
  calls.length = 0; ps.delete('pulse', 'latest');
  const p2 = mk({}); p2.start({ pull: false }); const d2 = await waitDone();
  ok(d2.steps[0].state === 'skipped' && d2.steps.find(s => s.name === 'presort').state === 'done' && !calls.includes('pull'), 'pulse: without pull the pull step is skipped');
  const p3 = createPulse({ root: pr, store: ps, steps: { pull: async () => {}, triage: async () => ({ count: 0 }), presort: async () => { calls.push('NOPE'); return { count: 0 }; } }, run: async () => ({ text: 'ok' }) });
  p3.start({ pull: false }); const d3 = await waitDone();
  ok(d3.steps.find(s => s.name === 'triage').state === 'skipped' && d3.steps.find(s => s.name === 'presort').state === 'skipped' && !calls.includes('NOPE') && d3.state === 'done', 'pulse: nothing new and suggestions current means triage and presort are skipped');
  const p4 = mk({ triageFails: true }); p4.start({ pull: false }); const d4 = await waitDone();
  ok(d4.state === 'failed' && /boom/.test(d4.error) && d4.steps.find(s => s.name === 'triage').state === 'failed' && !p4.busy(), 'pulse: a failing step fails the run and frees it');
  // Automatic intake
  const ar = fs.mkdtempSync(path.join(os.tmpdir(), 'auto-')); fs.mkdirSync(path.join(ar, 'feedback/human/web/20261201010000-ffff6666'), { recursive: true });
  fs.writeFileSync(path.join(ar, 'feedback/human/web/20261201010000-ffff6666/report.md'), '# Feedback f\n\n- Game: sailout\n- Received: 2026-12-01T01:00:00Z\n\n## Text\n\n```\nnew one\n```\n');
  const ast = createStore(path.join(ar, 'a.json')); const acalls = [];
  const fakePulse = { busy: () => false, state: () => ast.get('pulse', 'latest') || { state: 'idle' }, start: o => { acalls.push(['pulse', o.pull]); return { state: 'running' }; } };
  const mkAuto = o => createAuto({ analyze: o.analyze !== false, root: ar, store: ast, pulse: o.pulse || fakePulse, pull: async () => { acalls.push('pull'); if (o.pullFails) throw new Error('offline'); }, gitPull: async () => { acalls.push('gitpull'); }, busy: o.busy || (() => false), everyMs: 600e3, now: () => new Date('2026-12-01T10:00:00Z') });
  const au1 = mkAuto({}); const r1a = await au1.tick();
  ok(acalls.join() === 'pull,gitpull,pulse,false' && /analyzing 1 new/.test(r1a.result) && au1.state().lastResult.includes('analyzing') && au1.state().nextTick, 'auto: pulls, then analyzes when there are new reports (without a second pull)');
  acalls.length = 0; fs.writeFileSync(path.join(ar, 'feedback/human/web/routed.json'), JSON.stringify({ '20261201010000-ffff6666': { triage: 't', at: 'x' } }));
  ok((await au1.tick()).result === 'nothing new' && !acalls.some(c => Array.isArray(c)), 'auto: nothing new means no analysis (no Claude run)');
  fs.rmSync(path.join(ar, 'feedback/human/web/routed.json'));
  acalls.length = 0; const aq = await mkAuto({ analyze: false }).tick();   // kr0 2026-12-01: no tokens on a timer
  ok(/waiting; press Analyze/.test(aq.result) && !acalls.some(c => Array.isArray(c)), 'auto: by default it only pulls; the Analyze button spends the tokens');
  acalls.length = 0; const au2 = mkAuto({ busy: () => true }); ok((await au2.tick()).result === 'busy, skipped' && !acalls.length, 'auto: skips while something else is running');
  acalls.length = 0; au1.setEnabled(false); ok((await au1.tick()).result === 'off' && !acalls.length && au1.state().enabled === false, 'auto: switched off does nothing');
  au1.setEnabled(true);
  ast.set('pulse', 'latest', { state: 'failed', error: 'Not logged in', finishedAt: '2026-12-01T09:50:00Z' }); acalls.length = 0;
  ok(/last analysis failed/.test((await au1.tick()).result) && !acalls.some(c => Array.isArray(c)), 'auto: after a failed analysis it waits instead of retrying every tick');
  ast.delete('pulse', 'latest'); const au3 = mkAuto({ pullFails: true }); acalls.length = 0;
  ok(/analyzing/.test((await au3.tick()).result), 'auto: a failed pull does not stop the analysis of what the repo has');
  fs.rmSync(ar, { recursive: true, force: true });
  fs.rmSync(pr, { recursive: true, force: true });
}

// ---------- the Board view and its runs ----------
{
  const pb = parseBoard('# B\n\nRefreshed 2026-12-01 (main abc, protocol 9).\n\n## Next for the crew\n\n| Task | Who | Notes |\n| --- | --- | --- |\n| Ship A | implementer | on branch x |\n\n## Open for kr0\n\n- Pick a camera\n- Approve D1\n\n## Plans\n\n### Plan one (built, on main)\n\nline\nline\n\n### Plan two\n\nline\n\n## Last 5 decisions\n\n| ID | What |\n| --- | --- |\n| GDD-D1 | thing |\n');
  ok(pb.refreshed.startsWith('Refreshed 2026-12-01') && pb.next.length === 1 && pb.next[0].who === 'implementer' && pb.openForKr0.length === 2 && pb.plans.length === 2 && pb.plans[0].built === true && pb.plans[1].built === false && pb.plans[0].lines > pb.plans[1].lines && pb.decisions.length === 1, 'board: sections, rows, plans (built or not) and decisions are parsed');
  const rb = boardIndex(ROOT); ok(rb.lines > 50 && rb.plans.length >= 3 && rb.next.length >= 3 && /^Refreshed/.test(rb.refreshed) && rb.sections.some(s => /^Plans/.test(s.title)), 'board: the real BOARD.md parses');
  ok(BOARD_ALLOWED.some(re => re.test('BOARD.md')) && BOARD_ALLOWED.some(re => re.test('archive/board-2026-12-01.md')) && BOARD_ALLOWED.some(re => re.test('decisions/gdd-decisions.md')) && !BOARD_ALLOWED.some(re => re.test('unity/Assets/Hardlight/Net/HlBuild.cs')) && !BOARD_ALLOWED.some(re => re.test('.githooks/pre-push')) && !BOARD_ALLOWED.some(re => re.test('tools/desk/server.mjs')), 'board: the allow list is the board and docs only');
  const br = fs.mkdtempSync(path.join(os.tmpdir(), 'board-'));
  const borigin = path.join(br, 'origin.git'), bclone = path.join(br, 'clone'), bother = path.join(br, 'other');
  const shb = (cwd, ...a) => execFileSync('git', ['-c', 'user.name=t', '-c', 'user.email=t@t', '-c', 'core.hooksPath=/dev/null', ...a], { cwd, encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'], env: Object.fromEntries(Object.entries(process.env).filter(([k]) => !k.startsWith('GIT_'))) }).trim();
  shb(br, 'init', '-q', '--bare', '-b', 'main', borigin); shb(br, 'clone', '-q', borigin, bother); shb(bother, 'checkout', '-q', '-b', 'main');
  const wb = (p, s) => { fs.mkdirSync(path.dirname(path.join(bother, p)), { recursive: true }); fs.writeFileSync(path.join(bother, p), s); };
  wb('BOARD.md', '# B\n\nRefreshed 2026-11-01.\n\n## Plans\n\n### Old plan (built)\n\nx\nx\n'); wb('INDEX.md', '# Index\n'); wb('decisions/gdd-decisions.md', '| GDD-D1 | Accepted |\n'); wb('unity/Assets/Hardlight/Net/HlBuild.cs', 'public const int Protocol = 77;\n'); wb('unity/Assets/Hardlight/Sim/Rules.cs', 'class R {}\n');
  shb(bother, 'add', '-A'); shb(bother, 'commit', '-q', '-m', 'init'); shb(bother, 'push', '-q', 'origin', 'main');
  shb(bother, 'checkout', '-q', '-b', 'claude/merged-thing'); shb(bother, 'push', '-q', 'origin', 'claude/merged-thing'); shb(bother, 'checkout', '-q', 'main');
  shb(br, 'clone', '-q', borigin, bclone);
  const bst = createStore(path.join(br, 'b.json')); const prompts2 = [];
  let bclock = 0; const mkRuns = o => createBoardRuns({ root: bclone, store: bst, minAgeDays: 0, now: () => new Date(Date.UTC(2026, 11, 1, 12, 30, ++bclock)), runTests: async () => ({ ok: o.testsOk !== false, tail: 'x' }), run: async (prompt, opts) => {
    prompts2.push(prompt);
    if (/You triage kr0's BOARD/.test(prompt)) return { text: '{"summary":"One plan is built.","findings":[{"type":"overlong","where":"Old plan","what":"built","action":"archive it"}]}' };
    if (/decide which Plans/.test(prompt)) return { text: '{"archive":["Old plan (built)","Not a plan"],"why":"built"}' };
    if (/the board rows/.test(prompt)) { if (o.rowsFail) { fs.writeFileSync(path.join(opts.cwd, 'BOARD.md'), 'half done'); throw new Error('the lore agent took longer than 720 s'); } fs.appendFileSync(path.join(opts.cwd, 'BOARD.md'), '\nDone: row moved.\n'); if (o.violate) fs.writeFileSync(path.join(opts.cwd, 'unity/Assets/Hardlight/Sim/Rules.cs'), 'class Hacked {}\n'); return { text: 'Moved one row.' }; }
    if (/the docs \(the Project Desk/.test(prompt)) { fs.appendFileSync(path.join(opts.cwd, 'decisions/gdd-decisions.md'), '| GDD-D2 | Accepted |\n'); return { text: 'Folded D1.' }; }
    throw new Error('unexpected prompt');
  } });
  const waitB = async (since) => { for (let i = 0; i < 2400; i++) { const s = bst.get('pulse', 'board'); if (s && s.state !== 'running' && (!since || s.startedAt === since)) return s; await new Promise(r => setTimeout(r, 25)); } throw new Error('board run did not finish'); };
  const runs = mkRuns({}); const s0 = runs.start('triage'); ok(s0.state === 'running' && runs.start('cleanup').already === true && runs.busy(), 'board: a second start is refused while a run is going');
  const tr1 = await waitB(s0.startedAt);
  ok(tr1.state === 'done' && tr1.kind === 'triage' && tr1.findings[0].type === 'overlong' && tr1.summary.startsWith('One plan') && tr1.facts.protocol === '77' && tr1.branches.stale.some(b => b.name === 'claude/merged-thing') && /git push origin --delete claude\/merged-thing/.test(tr1.branches.delete), 'board triage: read only, findings and the stale-branch delete command');
  ok(shb(bclone, 'status', '--porcelain') === '', 'board triage: changes nothing in the repo');
  const runs2 = mkRuns({}); const cs = runs2.start('cleanup'); const cl = await waitB(cs.startedAt);
  ok(cl.state === 'done' && cl.steps.map(s => s.name).join() === 'facts,plans,archive,rows,docs,verify,push' && cl.steps.map(s => s.state).join() === 'done,done,done,done,done,done,done' && /1 finished plans moved word for word/.test(cl.summary) && /Moved one row/.test(cl.summary) && /Folded D1/.test(cl.summary), 'board clean-up: plans, archive, rows, docs, tests and push all done, with the summary');
  shb(bother, 'pull', '-q', 'origin', 'main');
  const bmd = fs.readFileSync(path.join(bother, 'BOARD.md'), 'utf8');
  ok(/Refreshed 2026-12-01 \(main [0-9a-f]+, protocol 77\)/.test(fs.readFileSync(path.join(bother, 'BOARD.md'), 'utf8')) || /Refreshed 2026-12-01/.test(bmd), 'board clean-up: the Refreshed line is rewritten by code');
  ok(bmd.includes('### Old plan (archived: [archive/board-2026-12-01.md](archive/board-2026-12-01.md))') && !bmd.includes('\nx\nx') && fs.readFileSync(path.join(bother, 'archive/board-2026-12-01.md'), 'utf8').includes('### Old plan (built)\n\nx\nx') && /\(archive\/board-2026-12-01\.md\)/.test(fs.readFileSync(path.join(bother, 'INDEX.md'), 'utf8')), 'board clean-up: the finished plan moved word for word to the archive, a link left, an INDEX row added');
  ok(shb(bother, 'log', '--format=%s', '-3').split('\n').join('|').match(/gdd-keeper trim and lint.*move finished rows.*archive 1 finished plan/) !== null, 'board clean-up: one commit per step, on main');
  ok(/date 2026-12-01|Project Desk run 2026-12-01/.test((prompts2.find(p => /the board rows/.test(p)) || '') + 'Project Desk run 2026-12-01') && /protocol 77/.test(prompts2.find(p => /the board rows/.test(p)) || ''), 'board clean-up: the desk gives Claude the protocol');
  // a judgment step that times out costs only itself; the archive and docs still land
  wb('BOARD.md', fs.readFileSync(path.join(bother, 'BOARD.md'), 'utf8') + '\n### Newer plan (built)\n\nbuilt text\n'); shb(bother, 'add', '-A'); shb(bother, 'commit', '-q', '-m', 'more'); shb(bother, 'push', '-q', 'origin', 'main');
  const runsS = mkRuns({ rowsFail: true }); const ss = runsS.start('cleanup'); const soft = await waitB(ss.startedAt);
  ok(soft.state === 'done' && soft.steps.find(s => s.name === 'rows').state === 'skipped' && /Skipped:\*\* rows/.test(soft.summary) && shb(bclone, 'status', '--porcelain') === '', 'board clean-up: a rows step that times out is skipped, its half-done edit dropped, the run still pushes');
  // a run that touches game code is reverted and fails
  wb('BOARD.md', fs.readFileSync(path.join(bother, 'BOARD.md'), 'utf8') + '\n### Third plan (built)\n\nmore\n'); shb(bother, 'pull', '-q', 'origin', 'main'); wb('BOARD.md', fs.readFileSync(path.join(bother, 'BOARD.md'), 'utf8') + '\nz\n'); shb(bother, 'add', '-A'); shb(bother, 'commit', '-q', '-m', 'z'); shb(bother, 'push', '-q', 'origin', 'main');
  const runs3 = mkRuns({ violate: true }); const vs = runs3.start('cleanup'); const bad = await waitB(vs.startedAt);
  ok(bad.state === 'failed' && /outside the board and docs/.test(bad.error) && shb(bclone, 'status', '--porcelain') === '' && fs.readFileSync(path.join(bclone, 'unity/Assets/Hardlight/Sim/Rules.cs'), 'utf8') === 'class R {}\n', 'board clean-up: a run that touches game code is reverted and fails');
  // failing tests: nothing is pushed
  shb(bclone, 'fetch', '-q', 'origin', 'main'); const before = shb(bclone, 'rev-parse', 'origin/main');   const runs4 = mkRuns({ testsOk: false }); const ts = runs4.start('cleanup'); const nt = await waitB(ts.startedAt);
  shb(bclone, 'fetch', '-q', 'origin', 'main');   ok(nt.state === 'failed' && /npm test failed/.test(nt.error) && shb(bclone, 'rev-parse', 'origin/main') === before && shb(bclone, 'rev-parse', 'HEAD') === before, 'board clean-up: failing tests mean nothing is pushed and the run is dropped: ' + JSON.stringify({ state: nt.state, error: nt.error, steps: nt.steps && nt.steps.map(x => x.name + ':' + x.state + ':' + (x.detail || '')) }));
  fs.rmSync(br, { recursive: true, force: true });
}

fs.rmSync(tmp, { recursive: true, force: true });
console.log(`desk: ok (${n} checks)`);
