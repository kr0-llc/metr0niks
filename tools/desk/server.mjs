// The Project Desk, milestone M1: the whole Review Desk at full size, read only, on kr0's PC.
//
//   npm run desk                     -> http://127.0.0.1:4317 (127.0.0.1 only)
//
// It reuses the Review Desk page (tools/review/page.html) and its data (buildData in tools/review/build.mjs: the same
// items, ids and rev, every image, files by URL under /media/). See tools/desk/README.md and
// research/2026-11-16-project-desk-plan.md. GET and HEAD only: nothing is written in M1.
//
// Environment (all optional):
//   DESK_PORT (4317)  DESK_HOST (127.0.0.1)  DESK_HOSTS  extra Host names to accept (the tunnel's hostname), comma separated
//   DESK_REPO         the repo to serve; must be the clone this server runs from (default: that clone)
//   DESK_PULL=1       git pull --ff-only every 60 s in DESK_REPO
//   DESK_ACCESS_TEAM, DESK_ACCESS_AUD, DESK_ACCESS_EMAILS  Cloudflare Access JWT check (off when unset)
//   DESK_TAILSCALE_USERS  Tailscale logins allowed through `tailscale serve` (the Tailscale-User-Login header), comma separated
//   DESK_DATA         folder for the desk's database (drafts, marks, submissions; default ~/.local/share/metr0niks-desk)
//   DESK_FIRE_URL, DESK_FIRE_TOKEN  optional HTTP fire of a routine after Submit (tools/desk/submit.mjs)
//   DESK_RUN_URL      the manual routine's claude.ai page; after Submit the page links to it (tap Run now)
//   DESK_AUTO=0       turn the automatic feedback intake off; DESK_AUTO_MIN (20) sets how often it checks
//   DESK_AUTO_ANALYZE=1  also run the analysis (triage, presort, summary: tokens) on each intake; off by default, the Analyze button does it
//   DESK_TRIAGE=0     turn the triage button off (POST /api/triage/run: claude -p reads the new reports, then commits the triage)
//   DESK_ASK=0        turn the lore agent (POST /api/ask, `claude -p` on this PC) off
import http from 'node:http';
import fs from 'node:fs';
import path from 'node:path';
import { execFile } from 'node:child_process';
import { pathToFileURL } from 'node:url';
import { ROOT } from '../rag/lib.mjs';
import { buildData, renderPage } from '../review/build.mjs';
import { resolveMedia, sendFile, createThumbs, THUMB_WIDTHS } from './media.mjs';
import { accessFromEnv, tokenOf } from './access.mjs';
import { createAsk } from './ask.mjs';
import { createStore } from './store.mjs';
import { createFeedback } from './feedback.mjs';
import { createTriage, createPresort } from './triage.mjs';
import { createPulse } from './pulse.mjs';
import { createPrioritiesSender } from './priorities.mjs';
import { createAuto } from './auto.mjs';
import { createBoardRuns, boardIndex } from './board.mjs';
import { backlogIndex } from './backlog.mjs';

// The Pull button runs the same user unit as the 15-minute timer (it holds the same lock, so the two never overlap).
export function pullFeedbackNow(unit = 'metr0niks-feedback-push.service') {
  return new Promise((resolve, reject) => execFile('systemctl', ['--user', 'start', '--wait', unit], { timeout: 180e3 }, (err, out, errOut) => {
    if (err) return reject(Object.assign(new Error(String(errOut || err.message).trim().split('\n').slice(-2).join(' ') || 'pull failed'), { status: 502 }));
    resolve({ ok: true, at: new Date().toISOString() });
  }));
}
import { createSubmitter, fireFromEnv, seedMarks, syncSubmissionFiles, gitIn } from './submit.mjs';
import os from 'node:os';

export const WATCH = ['art', 'lore', 'review', 'design', 'decisions', 'content', 'BOARD.md'];
const REBUILD_MIN_MS = 10e3;
const log = (...a) => console.log(new Date().toISOString().slice(11, 19), ...a);

const SECURITY = {
  'X-Content-Type-Options': 'nosniff', 'Referrer-Policy': 'no-referrer', 'X-Frame-Options': 'DENY',
  'Cross-Origin-Opener-Policy': 'same-origin', 'Cross-Origin-Resource-Policy': 'same-origin',
};
// The page: inline scripts and styles (one file), three.js from jsdelivr, fonts from Google, media from this server.
const PAGE_CSP = [
  "default-src 'self'", "script-src 'self' 'unsafe-inline' https://cdn.jsdelivr.net", "style-src 'self' 'unsafe-inline' https://fonts.googleapis.com",
  "font-src https://fonts.gstatic.com data:", "img-src 'self' data: blob:", "media-src 'self' blob:", "connect-src 'self' https://cdn.jsdelivr.net blob: data:",
  "worker-src 'self' blob:", "frame-ancestors 'none'", "base-uri 'none'", "form-action 'none'", "object-src 'none'",
].join('; ');

// Hosts the server answers to (DNS rebinding guard): localhost names on any port, plus DESK_HOSTS.
export function hostAllowed(host, extra = []) {
  const h = String(host || '').toLowerCase().replace(/:\d+$/, '');
  return ['127.0.0.1', 'localhost', '[::1]'].includes(h) || extra.includes(h);
}

// The tunnel's hostname must never be served without the Access check (review F2): createDesk and main refuse it.
export function checkExposure(hosts, access, tailscale = null) {
  if ((hosts || []).length && !access && !(tailscale && tailscale.size)) throw new Error(`DESK_HOSTS (${hosts.join(', ')}) accepts a non-loopback host, but neither Cloudflare Access nor Tailscale is configured. Set DESK_TAILSCALE_USERS (or DESK_ACCESS_TEAM, DESK_ACCESS_AUD and DESK_ACCESS_EMAILS) in secrets.env, or remove DESK_HOSTS to stay on localhost only.`);
}

// Recursive watchers on the content folders. A watcher that errors (inotify limit, a folder removed by a pull) is
// closed, logged and re-armed after a delay; the pull loop's change signal is the fallback. It never crashes the server.
// Tailscale mode: `tailscale serve` proxies tailnet requests to 127.0.0.1 and adds Tailscale-User-Login. A request for
// a DESK_HOSTS name (the ts.net name) must carry an allowed login; plain localhost requests (this PC) pass as before.
export function tailscaleFromEnv(env) {
  const s = new Set(String(env.DESK_TAILSCALE_USERS || '').split(',').map(x => x.trim().toLowerCase()).filter(Boolean));
  return s.size ? s : null;
}
export function tailscaleAllowed(req, tailscale) {
  if (hostAllowed(req.headers.host)) return true;
  return !!tailscale && tailscale.has(String(req.headers['tailscale-user-login'] || '').trim().toLowerCase());
}

// Reads a small JSON body (POST /api/ask).
function readJson(req, max = 64e3) {
  return new Promise((resolve, reject) => {
    let n = 0; const parts = [];
    req.on('data', d => { n += d.length; if (n > max) { reject(Object.assign(new Error('body too large'), { status: 413 })); req.destroy(); } else parts.push(d); });
    req.on('end', () => { try { resolve(JSON.parse(Buffer.concat(parts).toString('utf8') || '{}')); } catch (e) { reject(Object.assign(new Error('bad JSON'), { status: 400 })); } });
    req.on('error', reject);
  });
}

export function watchTree(root, names, onChange, rearmMs = 30e3) {
  const live = new Map(); let closed = false;
  const arm = w => {
    if (closed) return;
    const p = path.join(root, w);
    if (!fs.existsSync(p)) return;
    try {
      const watcher = fs.watch(p, { recursive: fs.statSync(p).isDirectory() }, () => onChange());
      watcher.on('error', e => {
        log(`desk: watcher on ${w} failed (${e.code || e.message}); re-arming in ${rearmMs / 1000} s`);
        try { watcher.close(); } catch (x) {}
        live.delete(w); onChange();
        setTimeout(() => arm(w), rearmMs).unref?.();
      });
      live.set(w, watcher);
    } catch (e) {
      log(`desk: cannot watch ${w} (${e.code || e.message}); retrying in ${rearmMs / 1000} s (the page still rebuilds after pulls)`);
      setTimeout(() => arm(w), rearmMs).unref?.();
    }
  };
  for (const w of names) arm(w);
  return { close: () => { closed = true; for (const x of live.values()) try { x.close(); } catch (e) {} }, live: () => [...live.keys()], watcherOf: w => live.get(w) };
}

export function createDesk({ root = ROOT, access = null, tailscale = null, hosts = [], thumbs = null, watch = true, data = buildData, pullState = () => null, ask = createAsk({ root }), store = null, submitter = null, runUrl = null, triage = null, presort = null, pulse = null, sendPriorities = null, auto = null, boardRuns = null, busyElsewhere = () => false } = {}) {
  checkExposure(hosts, access, tailscale);
  const boot = Date.now().toString(36);
  const feedback = createFeedback(root);
  let pullBusy = false, feedbackPulled = null;
  const th = thumbs || createThumbs(path.join(root, '.cache/desk/thumbs'), { log });
  let page = null, builtAt = 0, dirty = true, building = null, stats = { builds: 0, lastBuildMs: 0 };
  async function rebuild() {
    dirty = false;
    const t0 = Date.now();
    // build.mjs reads the repo synchronously (a few seconds); one build at a time.
    await new Promise(r => setImmediate(r));
    const D = data({ images: 'urls' });
    D.pull = pullState();
    D.readonly = !store; D.sync = null; D.notify = null;   // with a store the page marks and submits through /api/db
    D.runUrl = runUrl;     // the manual routine's page: the page offers a one-tap link to run it after Submit
    D.ask = !!ask;          // the page's Ask view posts to /api/ask   // the page shows a banner when pulls fail
    page = { html: renderPage(D), etag: `"d-${t0.toString(36)}"`, items: D.items.length, commit: D.commit };
    builtAt = Date.now(); stats.builds++; stats.lastBuildMs = builtAt - t0;
    log(`desk: built ${D.items.length} items, ${Object.keys(D.full).length} images, page ${(Buffer.byteLength(page.html) / 1e6).toFixed(2)} MB in ${stats.lastBuildMs} ms`);
  }
  async function getPage() {
    if (!page || (dirty && Date.now() - builtAt >= REBUILD_MIN_MS)) {
      building ||= rebuild().catch(e => { dirty = true; throw e; }).finally(() => { building = null; });
      if (!page) await building; else building.catch(() => {});   // a stale page is served while the next one builds
    }
    return page;
  }
  const watcher = watch ? watchTree(root, WATCH, () => { dirty = true; }) : null;

  const server = http.createServer(async (req, res) => {
    const send = (status, body, head = {}) => { res.writeHead(status, { 'Content-Type': 'text/plain; charset=utf-8', ...SECURITY, ...head }); res.end(req.method === 'HEAD' ? undefined : body); };
    try {
      if (!hostAllowed(req.headers.host, hosts)) return send(421, 'unknown host\n');
      const raw = String(req.url || '/'), qi = raw.indexOf('?');
      const pathname = qi < 0 ? raw : raw.slice(0, qi), query = new URLSearchParams(qi < 0 ? '' : raw.slice(qi + 1));
      let authed = !access && !tailscale;
      if (access) {
        try { await access(tokenOf(req)); authed = true; }
        catch (e) { if (pathname !== '/healthz') return send(403, 'Cloudflare Access check failed: ' + e.message + '\n'); }
      } else if (tailscale) {
        authed = tailscaleAllowed(req, tailscale);
        if (!authed && pathname !== '/healthz') return send(403, 'this desk answers only its owner\'s Tailscale login\n');
      }
      // The one write: the lore agent. Same origin only (a custom header forces a CORS preflight, which is never allowed).
      if (pathname === '/api/ask') {
        if (req.method !== 'POST') return send(405, 'POST only\n', { Allow: 'POST' });
        if (!ask) return send(404, 'the lore agent is off on this desk (DESK_ASK=0)\n');
        if (req.headers['x-desk'] !== 'ask' || !/^application\/json/.test(req.headers['content-type'] || '')) return send(403, 'bad request origin\n');
        try {
          const r = await ask(await readJson(req));
          return send(200, JSON.stringify(r), { 'Content-Type': 'application/json', 'Cache-Control': 'no-store' });
        } catch (e) {
          log('desk: ask failed:', e.message);
          return send(e.status || 502, JSON.stringify({ error: e.message, code: e.code || null }), { 'Content-Type': 'application/json', 'Cache-Control': 'no-store' });
        }
      }
      // The desk's database and Submit. Writes need the X-Desk header (a custom header forces a CORS preflight, never allowed)
      // and JSON; GET of a collection is cached by ETag so the page can poll cheaply.
      const dbm = pathname.match(/^\/api\/db\/([a-z]+)(?:\/([^/]+))?$/), subm = pathname.match(/^\/api\/submit\/([^/]+)$/);
      if (dbm || subm) {
        if (!store) return send(404, 'this desk is read only\n');
        const json = (status, o, h = {}) => send(status, JSON.stringify(o), { 'Content-Type': 'application/json', 'Cache-Control': 'no-store', ...h });
        try {
          if (dbm && req.method === 'GET' && !dbm[2]) {
            const { v, docs } = store.list(dbm[1]), etag = `"${boot}-${dbm[1]}-${v}"`;
            if (req.headers['if-none-match'] === etag) { res.writeHead(304, { ...SECURITY, ETag: etag }); return res.end(); }
            return json(200, { v, docs }, { ETag: etag });
          }
          if (req.method === 'GET' || req.method === 'HEAD') return send(405, 'use POST, PUT, PATCH or DELETE here\n');
          if (req.headers['x-desk'] !== 'db') return send(403, 'bad request origin\n');
          if (dbm && dbm[2]) {
            const id = decodeURIComponent(dbm[2]);
            if (req.method === 'DELETE') { store.delete(dbm[1], id); return json(200, { ok: true }); }
            if (req.method === 'PUT' || req.method === 'PATCH') {
              if (!/^application\/json/.test(req.headers['content-type'] || '')) return send(415, 'JSON only\n');
              const body = await readJson(req, 300e3);
              if (req.method === 'PUT') store.set(dbm[1], id, body); else store.update(dbm[1], id, body);
              return json(200, { ok: true });
            }
          }
          if (subm && req.method === 'POST') {
            if (!submitter) return json(501, { error: 'Submit is not set up on this desk' });
            if (boardRuns && boardRuns.busy()) return json(409, { error: 'a board run is editing the repo; your marks are safe, retry saving in a minute' });
            return json(200, await submitter.submit(decodeURIComponent(subm[1])));
          }
          return send(405, 'not allowed\n');
        } catch (e) { if (e.status !== 409) log('desk: api error:', req.method, pathname, e.message); return json(e.status || 500, { error: e.message }); }
      }
      if (pathname === '/api/backlog' && (req.method === 'GET' || req.method === 'HEAD')) return send(200, JSON.stringify(backlogIndex(root)), { 'Content-Type': 'application/json', 'Cache-Control': 'no-store' });
      if (pathname === '/api/board' && (req.method === 'GET' || req.method === 'HEAD')) return send(200, JSON.stringify(boardIndex(root) || { error: 'no BOARD.md' }), { 'Content-Type': 'application/json', 'Cache-Control': 'no-store' });
      if (pathname === '/api/board/run') {
        if (req.method !== 'POST') return send(405, 'POST only\n', { Allow: 'POST' });
        if (req.headers['x-desk'] !== 'triage' || !/^application\/json/.test(req.headers['content-type'] || '')) return send(403, 'bad request origin\n');
        if (!boardRuns) return send(404, JSON.stringify({ error: 'board runs are off on this desk (DESK_TRIAGE=0)' }), { 'Content-Type': 'application/json' });
        try {
          const o = await readJson(req, 2000);
          if (!boardRuns.busy() && busyElsewhere()) return send(429, JSON.stringify({ error: 'another desk job is writing to the repo; try again in a minute' }), { 'Content-Type': 'application/json' });
          return send(202, JSON.stringify(boardRuns.start(String(o.kind || ''))), { 'Content-Type': 'application/json', 'Cache-Control': 'no-store' });
        } catch (e) { return send(e.status || 400, JSON.stringify({ error: e.message }), { 'Content-Type': 'application/json' }); }
      }
      if (pathname === '/api/auto') {
        if (req.method !== 'POST') return send(405, 'POST only\n', { Allow: 'POST' });
        if (req.headers['x-desk'] !== 'triage' || !/^application\/json/.test(req.headers['content-type'] || '')) return send(403, 'bad request origin\n');
        if (!auto) return send(404, JSON.stringify({ error: 'automatic intake is off on this desk (DESK_AUTO=0)' }), { 'Content-Type': 'application/json' });
        try { const o = await readJson(req, 2000); return send(200, JSON.stringify(auto.setEnabled(!!o.enabled)), { 'Content-Type': 'application/json', 'Cache-Control': 'no-store' }); }
        catch (e) { return send(e.status || 400, JSON.stringify({ error: e.message }), { 'Content-Type': 'application/json' }); }
      }
      if (pathname === '/api/priorities/send') {
        if (req.method !== 'POST') return send(405, 'POST only\n', { Allow: 'POST' });
        if (req.headers['x-desk'] !== 'triage') return send(403, 'bad request origin\n');
        if (!sendPriorities) return send(404, JSON.stringify({ error: 'sending priorities is off on this desk' }), { 'Content-Type': 'application/json' });
        if (boardRuns && boardRuns.busy()) return send(429, JSON.stringify({ error: 'a board run is editing the repo; try again when it finishes' }), { 'Content-Type': 'application/json' });
        try { return send(200, JSON.stringify(await sendPriorities()), { 'Content-Type': 'application/json', 'Cache-Control': 'no-store' }); }
        catch (e) { log('desk: send priorities failed:', e.message); return send(e.status || 502, JSON.stringify({ error: e.message }), { 'Content-Type': 'application/json' }); }
      }
      if (pathname === '/api/pulse/run') {
        if (req.method !== 'POST') return send(405, 'POST only\n', { Allow: 'POST' });
        if (req.headers['x-desk'] !== 'triage' || !/^application\/json/.test(req.headers['content-type'] || '')) return send(403, 'bad request origin\n');
        if (!pulse) return send(404, JSON.stringify({ error: 'the pulse is off on this desk (DESK_TRIAGE=0)' }), { 'Content-Type': 'application/json' });
        if (boardRuns && boardRuns.busy()) return send(429, JSON.stringify({ error: 'a board run is editing the repo; try again when it finishes' }), { 'Content-Type': 'application/json' });
        try { const o = await readJson(req, 2000); return send(202, JSON.stringify(pulse.start({ pull: !!o.pull })), { 'Content-Type': 'application/json', 'Cache-Control': 'no-store' }); }
        catch (e) { return send(e.status || 400, JSON.stringify({ error: e.message }), { 'Content-Type': 'application/json' }); }
      }
      if (pathname === '/api/priorities/suggest') {
        if (req.method !== 'POST') return send(405, 'POST only\n', { Allow: 'POST' });
        if (req.headers['x-desk'] !== 'triage') return send(403, 'bad request origin\n');
        if (!presort) return send(404, JSON.stringify({ error: 'presort is off on this desk (DESK_TRIAGE=0)' }), { 'Content-Type': 'application/json' });
        try { return send(200, JSON.stringify(await presort()), { 'Content-Type': 'application/json', 'Cache-Control': 'no-store' }); }
        catch (e) { log('desk: presort failed:', e.message); return send(e.status || 502, JSON.stringify({ error: e.message, code: e.code || null }), { 'Content-Type': 'application/json' }); }
      }
      if (pathname === '/api/triage/run') {
        if (req.method !== 'POST') return send(405, 'POST only\n', { Allow: 'POST' });
        if (req.headers['x-desk'] !== 'triage') return send(403, 'bad request origin\n');
        if (!triage) return send(404, JSON.stringify({ error: 'triage is off on this desk (DESK_TRIAGE=0)' }), { 'Content-Type': 'application/json' });
        if (boardRuns && boardRuns.busy()) return send(429, JSON.stringify({ error: 'a board run is editing the repo; try again when it finishes' }), { 'Content-Type': 'application/json' });
        try { return send(200, JSON.stringify(await triage()), { 'Content-Type': 'application/json', 'Cache-Control': 'no-store' }); }
        catch (e) { log('desk: triage failed:', e.message); return send(e.status || 502, JSON.stringify({ error: e.message, code: e.code || null }), { 'Content-Type': 'application/json' }); }
      }
      if (pathname === '/api/feedback/pull') {
        if (req.method !== 'POST') return send(405, 'POST only\n', { Allow: 'POST' });
        if (req.headers['x-desk'] !== 'pull') return send(403, 'bad request origin\n');
        if (pullBusy) return send(429, JSON.stringify({ error: 'a pull is already running' }), { 'Content-Type': 'application/json' });
        pullBusy = true;
        try { const r = await pullFeedbackNow(); feedbackPulled = r.at; return send(200, JSON.stringify(r), { 'Content-Type': 'application/json', 'Cache-Control': 'no-store' }); }
        catch (e) { log('desk: feedback pull failed:', e.message); return send(e.status || 502, JSON.stringify({ error: e.message }), { 'Content-Type': 'application/json' }); }
        finally { pullBusy = false; }
      }
      if (req.method !== 'GET' && req.method !== 'HEAD') return send(405, 'read only\n', { Allow: 'GET, HEAD' });
      // /healthz: without a verified token (Access on) only {"ok":true}; the details need the same check as the page.
      if (pathname === '/healthz') return send(200, JSON.stringify(authed ? { ok: true, commit: page?.commit || null, items: page?.items || null, built: builtAt ? new Date(builtAt).toISOString() : null, dirty, thumbs: { format: th.format(), ...(th.stats?.() || {}) }, pull: pullState(), watching: watcher?.live() || [], ...stats } : { ok: true }) + '\n', { 'Content-Type': 'application/json', 'Cache-Control': 'no-store' });
      if (pathname === '/api/feedback' && (req.method === 'GET' || req.method === 'HEAD')) return send(200, JSON.stringify(feedback()), { 'Content-Type': 'application/json', 'Cache-Control': 'no-store' });
      if (pathname === '/' || pathname === '/index.html') {
        const p = await getPage();
        if (req.headers['if-none-match'] === p.etag) { res.writeHead(304, { ...SECURITY, ETag: p.etag }); return res.end(); }
        return send(200, p.html, { 'Content-Type': 'text/html; charset=utf-8', 'Cache-Control': 'no-cache', ETag: p.etag, 'Content-Security-Policy': PAGE_CSP });
      }
      if (pathname.startsWith('/media/')) {
        const r = resolveMedia(root, pathname.slice('/media/'.length));
        if (r.status) return send(r.status, r.status === 404 ? 'not found\n' : r.status === 400 ? 'bad path\n' : 'not allowed\n');
        const w = +query.get('w');
        if (w && THUMB_WIDTHS.includes(w) && /^image\/(png|jpeg|webp|gif)/.test(r.type)) {
          let t = null;
          try { t = await th.get(r.file, r.stat, w); }
          catch (e) {
            if (e.code === 'EQUEUEFULL') return send(503, 'thumbnails busy, try again\n', { 'Retry-After': '2' });
            log(`desk: thumbnail failed for ${r.rel}: ${e.message}`);   // falls back to the original
          }
          if (t) { const st = fs.statSync(t.file); return sendFile(req, res, t.file, st, t.type, { ...SECURITY, 'Cache-Control': 'private, max-age=86400' }); }
        }
        return sendFile(req, res, r.file, r.stat, r.type, SECURITY);
      }
      return send(404, 'not found\n');
    } catch (e) {
      log('desk: error', req.method, req.url, e.stack || e.message);
      if (!res.headersSent) send(500, 'server error\n'); else res.destroy();
    }
  });
  server.on('close', () => { watcher?.close(); th.close(); });
  server.desk = { markDirty: () => { dirty = true; }, getPage, stats: () => ({ ...stats, dirty, builtAt }), watcher };
  return server;
}

// git pull --ff-only every 60 s (DESK_PULL=1). The clone never holds local edits. No prompts (GIT_TERMINAL_PROMPT=0),
// no hooks (core.hooksPath=/dev/null). A failed pull is logged, kept in the state (healthz, page banner) and retried.
// Returns stop(); stop.state is { ok, last_try, last_ok, error, failures, head }.
export function startPullLoop(repo, onChange, everyMs = 60e3, onState = () => {}, isBusy = () => false) {
  let running = false;
  const state = { ok: null, last_try: null, last_ok: null, error: null, failures: 0, head: null };
  const env = { ...process.env, GIT_TERMINAL_PROMPT: '0', GIT_ASKPASS: 'echo', SSH_ASKPASS: 'echo', GIT_SSH_COMMAND: process.env.GIT_SSH_COMMAND || 'ssh -o BatchMode=yes' };
  const git = args => new Promise(resolve => execFile('git', ['-C', repo, '-c', 'core.hooksPath=/dev/null', ...args], { timeout: 50e3, env }, (err, out, errOut) => resolve({ err, out: String(out || '').trim(), errOut: String(errOut || '').trim() })));
  const tick = async () => {
    if (running || isBusy()) return; running = true;
    try {
      const before = (await git(['rev-parse', 'HEAD'])).out;
      const r = await git(['pull', '--ff-only', '--quiet']);
      const wasOk = state.ok;
      state.last_try = new Date().toISOString();
      if (r.err) {
        state.ok = false; state.failures++; state.error = (r.errOut.split('\n').find(Boolean) || r.err.message || 'git pull failed').slice(0, 300);
        log('desk: git pull failed:', state.error);
      } else { state.ok = true; state.failures = 0; state.error = null; state.last_ok = state.last_try; }
      const after = (await git(['rev-parse', 'HEAD'])).out;
      state.head = after.slice(0, 7) || null;
      if (after && after !== before) { log(`desk: pulled ${before.slice(0, 7)} -> ${after.slice(0, 7)}`); onChange(); }
      if (wasOk !== state.ok) onState(state);
    } finally { running = false; }
  };
  const t = setInterval(tick, everyMs); t.unref?.();
  tick();
  const stop = () => clearInterval(t);
  stop.state = state;
  return stop;
}

async function main() {
  const env = process.env;
  const repo = path.resolve(env.DESK_REPO || ROOT);
  if (fs.realpathSync(repo) !== fs.realpathSync(ROOT)) {
    console.error(`desk: DESK_REPO (${repo}) must be the clone this server runs from (${ROOT}). Start tools/desk/server.mjs from that clone instead.`);
    process.exit(2);
  }
  const host = env.DESK_HOST || '127.0.0.1';
  if (!['127.0.0.1', '::1', 'localhost'].includes(host)) { console.error('desk: DESK_HOST must be a loopback address (127.0.0.1); cloudflared dials out, no port is opened'); process.exit(2); }
  const port = +(env.DESK_PORT || 4317);
  let access;
  try { access = accessFromEnv(env); } catch (e) { console.error('desk: ' + e.message); process.exit(2); }
  const hosts = String(env.DESK_HOSTS || '').split(',').map(s => s.trim().toLowerCase()).filter(Boolean);
  const tailscale = tailscaleFromEnv(env);
  try { checkExposure(hosts, access, tailscale); } catch (e) { console.error('desk: refusing to start: ' + e.message); process.exit(2); }
  let pull = null, server;
  const store = createStore(path.join(env.DESK_DATA || path.join(os.homedir(), '.local/share/metr0niks-desk'), 'db.json'));
  const after = () => { try { seedMarks(repo, store); syncSubmissionFiles(repo, store); } catch (e) { log('desk: marks sync failed:', e.message); } server?.desk.markDirty(); };
  after();
  const submitter = createSubmitter({ root: repo, store, fire: fireFromEnv(env), log, onDone: after });
  const triage = env.DESK_TRIAGE === '0' ? null : createTriage({ root: repo, log });
  const presort = env.DESK_TRIAGE === '0' ? null : createPresort({ root: repo, store });
  const sendPriorities = createPrioritiesSender({ root: repo, store, fire: fireFromEnv(env), log });
  const pulse = triage && presort ? createPulse({ root: repo, store, steps: { pull: async () => { await pullFeedbackNow(); await gitIn(repo)(['pull', '--ff-only', '-q', 'origin', 'main']); }, triage, presort }, log }) : null;
  const boardRuns = env.DESK_TRIAGE === '0' ? null : createBoardRuns({ root: repo, store, log });
  const busyElsewhere = () => submitter.busy() || triage?.busy?.() || pulse?.busy?.() || sendPriorities.busy();
  const autoMs = Math.max(2, +(env.DESK_AUTO_MIN || 5)) * 60e3;
  const autoRef = env.DESK_AUTO === '0' || !pulse ? null : createAuto({ analyze: env.DESK_AUTO_ANALYZE === '1', root: repo, store, pulse, everyMs: autoMs, log,
    pull: () => pullFeedbackNow(), gitPull: () => gitIn(repo)(['pull', '--ff-only', '-q', 'origin', 'main']), busy: () => submitter.busy() || triage?.busy?.() || sendPriorities.busy() || boardRuns?.busy?.() });
  if (env.DESK_PULL === '1') pull = startPullLoop(repo, after, 60e3, () => server?.desk.markDirty(), () => submitter.busy() || triage?.busy?.() || pulse?.busy?.() || sendPriorities.busy() || boardRuns?.busy?.());
  server = createDesk({ root: repo, store, submitter, triage, presort, pulse, sendPriorities, auto: autoRef, boardRuns, busyElsewhere, runUrl: /^https:\/\/claude\.ai\//.test(env.DESK_RUN_URL || '') ? env.DESK_RUN_URL : null, access, tailscale, hosts, ask: env.DESK_ASK === '0' ? null : createAsk({ root: repo }), pullState: () => pull ? { ...pull.state } : null });
  server.listen(port, host, () => {
    if (autoRef) { autoRef.start(); log(`desk: automatic feedback intake every ${Math.round(autoMs / 60e3)} min`); }
    log(`desk: http://${host}:${port}  repo ${repo}  access ${access ? 'Cloudflare' : tailscale ? 'Tailscale (' + tailscale.size + ' login)' : 'off (localhost)'}  pull ${env.DESK_PULL === '1' ? 'every 60 s' : 'off'}`);
    server.desk.getPage().catch(e => log('desk: first build failed:', e.message));
  });
  for (const sig of ['SIGINT', 'SIGTERM']) process.on(sig, () => { server.close(); process.exit(0); });
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) main();
