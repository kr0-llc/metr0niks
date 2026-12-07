// The private Metr0niks dashboard (TDD-D44): usage, heat maps, feedback and raids from the data folder serve.mjs fills.
//   node tools/web/dashboard.mjs        http://127.0.0.1:8378   (data in HL_WEB_DATA or ~/.local/share/metr0niks-web)
// LOCAL ONLY: binds 127.0.0.1 and refuses anything else. The public tunnel points at serve.mjs (8377), never here.
// Read-only on the data folder except feedback/<id>/report.json (the status the Feedback tab sets) and triage-decisions.json (kr0's board calls).
// The Feedback tab has three views: Inbox (live), Triage (feedback/triage.json in the repo, written by Claude) and Board (kr0's decisions).
import http from 'node:http'; import fs from 'node:fs'; import path from 'node:path'; import os from 'node:os';
import { fileURLToPath, pathToFileURL } from 'node:url';
import { pickMinimap } from './minimaps/view.mjs';
const shotOf = dir => ['shot.jpg', 'shot.png'].find(f => fs.existsSync(path.join(dir, f))) || null;   // JPEG since 2026-12-07, PNG before

export const STATUSES = ['new', 'triaged', 'planned', 'fixed', 'wontfix'];
export const LAYERS = ['players', 'enemies', 'pickups', 'kills', 'deaths'];
export const defaultData = () => process.env.HL_WEB_DATA || path.join(os.homedir(), '.local/share/metr0niks-web');
const here = path.dirname(fileURLToPath(import.meta.url));
export const MINIMAP_DIR = path.join(here, 'minimaps');     // <kind>-L<level>-S<seed>.json, written by unity/Assets/Hardlight/Web/Editor/MinimapExport.cs
export const minimapNames = (dir = MINIMAP_DIR) => listDir(dir).filter(f => /^[a-z]+-L\d+-S-?\d+\.json$/.test(f)).sort();
export const FONT_FILE = path.join(here, '../../unity/Assets/WebGLTemplates/Metr0niks/TemplateData/Bangers-Regular.ttf');   // the one copy of the display font (OFL), shared with the web page
const idOk = s => /^[A-Za-z0-9][A-Za-z0-9.-]*$/.test(s) && s.length <= 80;

// ---- reading the data folder (tolerant: a bad line or file is skipped) ----
const readJson = f => { try { return JSON.parse(fs.readFileSync(f, 'utf8')); } catch { return null; } };
const listDir = d => { try { return fs.readdirSync(d); } catch { return []; } };
export function readEvents(data) {
  const out = [];
  for (const f of listDir(path.join(data, 'events')).filter(f => f.endsWith('.ndjson')).sort())
    for (const line of fs.readFileSync(path.join(data, 'events', f), 'utf8').split('\n')) { if (!line.trim()) continue; try { out.push(JSON.parse(line)); } catch { /* skip */ } }
  return out;
}
export function readRaids(data, withBody = true) {
  const out = [];
  for (const b of listDir(path.join(data, 'raids'))) for (const f of listDir(path.join(data, 'raids', b)).filter(f => f.endsWith('.json'))) {
    const j = readJson(path.join(data, 'raids', b, f)); if (!j) continue;
    j.id = f.slice(0, -5); j.buildDir = b; if (!j.build) j.build = b;
    out.push(j);
  }
  return out.sort((a, b) => String(b.received || b.id).localeCompare(String(a.received || a.id)));
}
export function readFeedback(data) {
  const out = [];
  for (const id of listDir(path.join(data, 'feedback'))) {
    const dir = path.join(data, 'feedback', id); const j = readJson(path.join(dir, 'report.json')); if (!j) continue;
    j.id = id; j.hasShot = !!shotOf(dir); out.push(j);
  }
  return out.sort((a, b) => String(b.received || b.id).localeCompare(String(a.received || a.id)));
}

// ---- pure aggregation ----
const bump = (o, k, n = 1) => { k = String(k ?? 'unknown'); o[k] = (o[k] || 0) + n; };
export function median(xs) { if (!xs.length) return 0; const s = [...xs].sort((a, b) => a - b), m = s.length >> 1; return s.length % 2 ? s[m] : (s[m - 1] + s[m]) / 2; }
export function usageSummary(events) {
  const u = { sessions: 0, guests: 0, raidsStarted: 0, raidsFinished: 0, outcomes: {}, perLevel: {}, medianRaidSeconds: 0, perDay: {}, perBuild: {}, perSurface: {} };
  const uids = new Set(), secs = [], seen = new Map();
  const row = (o, k) => o[k] ??= { sessions: 0, guests: 0, raidsStarted: 0, raidsFinished: 0 };
  for (const e of events) {
    if (!e || typeof e !== 'object') continue;
    if (e.uid) uids.add(e.uid);
    const day = String(e.received || '').slice(0, 10) || 'unknown';
    const rows = [row(u.perDay, day), row(u.perBuild, e.build ?? 'unknown'), row(u.perSurface, e.surface ?? 'unknown')];
    if (e.uid) rows.forEach(r => { if (!seen.has(r)) seen.set(r, new Set()); seen.get(r).add(e.uid); });
    if (e.event === 'session_start') { u.sessions++; rows.forEach(r => r.sessions++); }
    else if (e.event === 'raid_start') { u.raidsStarted++; rows.forEach(r => r.raidsStarted++); bump(u.perLevel, e.level); }
    else if (e.event === 'raid_end') { u.raidsFinished++; rows.forEach(r => r.raidsFinished++); bump(u.outcomes, e.outcome); if (Number.isFinite(e.seconds)) secs.push(e.seconds); }
  }
  u.guests = uids.size; u.medianRaidSeconds = Math.round(median(secs) * 10) / 10;
  for (const [r, set] of seen) r.guests = set.size;
  return u;
}

// The load funnel (page-level events from the web template, then the game's own events). Pure: events in, numbers out.
//   visits (distinct sid with page_view) -> load_start -> load_done (distinct sid), then the game's events from surface "web" or "firebase":
//   session_start -> raid_start -> raid_end (distinct uid: the game cannot see the page's sid). drop = share lost from the step before, 0 to 100.
export const FUNNEL_STEPS = [['visits', 'Visits'], ['load_start', 'Load started'], ['load_done', 'Loaded'], ['session_start', 'Game session'], ['raid_start', 'Raid started'], ['raid_end', 'Raid ended']];
const pageStep = { visits: 'page_view', load_start: 'load_start', load_done: 'load_done' };
export function funnelOf(events) {
  const sets = Object.fromEntries(FUNNEL_STEPS.map(([k]) => [k, new Set()]));
  let hidden = 0, errors = 0, unsupported = 0; const loadMs = [];
  for (const e of events) {
    if (!e || typeof e !== 'object') continue;
    for (const k of ['visits', 'load_start', 'load_done']) if (e.event === pageStep[k] && e.sid) sets[k].add(String(e.sid));
    if (e.event === 'page_view' && e.supported === false) unsupported++;
    if (e.event === 'load_done' && Number.isFinite(e.ms)) loadMs.push(e.ms);
    if (e.event === 'page_hidden_before_load') hidden++;
    if (e.event === 'load_error') errors++;
    if ((e.surface === 'web' || e.surface === 'firebase') && e.uid && sets[e.event] && !pageStep[e.event]) sets[e.event].add(String(e.uid));
  }
  const steps = []; let prev = 0;
  FUNNEL_STEPS.forEach(([key, label], i) => {
    const n = sets[key].size, first = steps.length ? steps[0].n : n;
    steps.push({ key, label, n, drop: i && prev > 0 ? Math.max(0, Math.round((1 - n / prev) * 100)) : 0, ofVisits: first > 0 ? Math.round(n / first * 100) : 0 });
    prev = n;
  });
  return { steps, medianLoadSeconds: Math.round(median(loadMs) / 100) / 10, hiddenBeforeLoad: hidden, loadErrors: errors, unsupported };
}
export function loadFunnel(events) {
  const by = (f) => { const g = {}; for (const e of events) { if (!e || typeof e !== 'object') continue; const k = String(f(e) || 'unknown'); (g[k] ??= []).push(e); } return Object.fromEntries(Object.entries(g).map(([k, v]) => [k, funnelOf(v)])); };
  return { all: funnelOf(events), perDay: by(e => String(e.received || '').slice(0, 10)), perBuild: by(e => e.build) };
}

// One heat layer from raid files: { w, d, cell, raids, max, total, cells:[[col,row,value]], points:[[x,z]] } in metres.
// players: tracks (1 Hz, decimetres) binned to seconds per cell; enemies: the stored enemy-second grid;
// pickups (crate, pod, scrap), kills, deaths (mech down, raid lost): event positions, counted per cell.
export function heatLayer(raids, layer, opts = {}) {
  if (!LAYERS.includes(layer)) throw new Error('unknown layer');
  const cell = opts.cell || 4; let w = 0, d = 0, n = 0;
  const bins = new Map(), points = [], paths = [];
  const add = (x, z, v) => { if (!Number.isFinite(x) || !Number.isFinite(z)) return; const c = Math.floor(x / cell), r = Math.floor(z / cell); if (c < 0 || r < 0) return; const k = r * 100000 + c; bins.set(k, (bins.get(k) || 0) + v); };
  const wanted = { pickups: ['crate', 'pod', 'scrap'], kills: ['kill'], deaths: ['down', 'lost'] }[layer];
  for (const r of raids) {
    if (!r || typeof r !== 'object') continue;
    n++; if (r.district) { w = Math.max(w, +r.district.w || 0); d = Math.max(d, +r.district.d || 0); }
    if (layer === 'players') {
      for (const t of r.tracks || []) {
        for (let i = 0; i + 2 < t.length; i += 3) { const x = t[i + 1] / 10, z = t[i + 2] / 10; add(x, z, 1); }
        if (raids.length <= 3 && t.length >= 6) { const p = []; for (let i = 0; i + 2 < t.length; i += 3) p.push([t[i + 1] / 10, t[i + 2] / 10]); paths.push(p); }   // the mechs' own routes, when few raids are on screen
      }
    } else if (layer === 'enemies') {
      const gc = (r.district && +r.district.cell) || cell;   // the stored grid's own cell size
      for (const g of r.grid || []) { const x = (g[0] + 0.5) * gc, z = (g[1] + 0.5) * gc; add(x, z, g[2]); }
    } else {
      for (const e of r.events || []) if (wanted.includes(e.e)) { add(e.x, e.z, 1); points.push([e.x, e.z]); }
    }
  }
  const cells = []; let max = 0, total = 0;
  for (const [k, v] of bins) { const r = Math.floor(k / 100000), c = k % 100000; cells.push([c, r, Math.round(v * 100) / 100]); max = Math.max(max, v); total += v; }
  return { layer, w, d, cell, raids: n, max, total: Math.round(total * 100) / 100, cells, points, paths };
}

// ---- feedback status: the only write ----
export function setStatus(data, id, status) {
  if (!STATUSES.includes(status)) throw Object.assign(new Error('bad status'), { status: 400 });
  if (typeof id !== 'string' || !idOk(id)) throw Object.assign(new Error('bad id'), { status: 400 });
  const root = path.resolve(data, 'feedback'), file = path.resolve(root, id, 'report.json');
  if (!file.startsWith(root + path.sep) || !fs.existsSync(file)) throw Object.assign(new Error('not found'), { status: 404 });
  const j = readJson(file); if (!j) throw Object.assign(new Error('bad report'), { status: 500 });
  j.status = status; fs.writeFileSync(file, JSON.stringify(j, null, 2)); return j;
}

// ---- triage: Claude writes feedback/triage.json (in the repo), kr0's calls live in <data>/triage-decisions.json ----
export const TRIAGE_FILE = path.join(here, '../../feedback/triage.json');
export const DECISIONS = ['board', 'later', 'drop', 'ask'];
export const readTriage = (file = TRIAGE_FILE) => { const j = readJson(file); return j && typeof j === 'object' ? { updated: j.updated ?? null, summary: j.summary ?? '', items: j.items && typeof j.items === 'object' ? j.items : {}, routing: Array.isArray(j.routing) ? j.routing : [] } : { updated: null, summary: '', items: {}, routing: [] }; };
export const readDecisions = data => { const j = readJson(path.join(data, 'triage-decisions.json')); return j && typeof j === 'object' && !Array.isArray(j) ? j : {}; };
export function setDecision(data, id, decision, note = '') {
  if (decision !== '' && !DECISIONS.includes(decision)) throw Object.assign(new Error('bad decision'), { status: 400 });
  if (typeof id !== 'string' || !idOk(id)) throw Object.assign(new Error('bad id'), { status: 400 });
  const root = path.resolve(data, 'feedback'), dir = path.resolve(root, id);
  if (!dir.startsWith(root + path.sep) || !fs.existsSync(dir)) throw Object.assign(new Error('not found'), { status: 404 });
  const d = readDecisions(data);
  if (decision === '') delete d[id]; else d[id] = { decision, note: String(note || '').slice(0, 500), at: new Date().toISOString() };
  const f = path.join(data, 'triage-decisions.json'); fs.writeFileSync(f + '.tmp', JSON.stringify(d, null, 2)); fs.renameSync(f + '.tmp', f);
  return d[id] ?? null;
}
// What kr0 put on the board, as markdown grouped by workstream (the dashboard's copy button and /api/board.md).
export function boardMarkdown(triage, decisions, feedback = []) {
  const byId = Object.fromEntries(feedback.map(r => [r.id, r])), groups = {};
  for (const [id, d] of Object.entries(decisions)) {
    if (d.decision !== 'board') continue;
    const t = triage.items[id] || {}, r = byId[id] || {};
    (groups[t.route || 'Unrouted'] ??= []).push(`- ${t.title || String(r.text || id).slice(0, 90)} (${r.surface || t.source || '?'}, ${id})${d.note ? ': ' + d.note : ''}`);
  }
  const keys = Object.keys(groups).sort();
  return keys.length ? keys.map(k => `### ${k}\n${groups[k].join('\n')}`).join('\n\n') + '\n' : 'Nothing on the board yet.\n';
}

// ---- server ----
const send = (res, code, body, type = 'application/json') => { res.writeHead(code, { 'Content-Type': type, 'Cache-Control': 'no-store' }); res.end(typeof body === 'string' || Buffer.isBuffer(body) ? body : JSON.stringify(body)); };
const hostOk = h => /^(127\.0\.0\.1|localhost)(:\d+)?$/.test(h || '');   // refuses DNS-rebinding names
// HL_DASH_EXTRA_HOSTS: comma-separated exact host names (no port) that may reach the dashboard through `tailscale serve`, which proxies from the
// tailnet to 127.0.0.1 and sets Tailscale-User-Login. Such a request is accepted only when that header is present. Never a Funnel host.
const extraHosts = (process.env.HL_DASH_EXTRA_HOSTS || '').split(',').map(x => x.trim().toLowerCase()).filter(Boolean);
export const hostAllowed = (host, headers = {}, extra = extraHosts) => hostOk(host) || (extra.includes(String(host || '').toLowerCase().replace(/:\d+$/, '')) && !!headers['tailscale-user-login']);

export function create(data) {
  return http.createServer((req, res) => {
    try {
      if (!hostAllowed(req.headers.host, req.headers)) return send(res, 403, { error: 'local only' });
      const url = new URL(req.url, 'http://x'), p = url.pathname;
      if (req.method === 'POST') {
        const m = /^\/api\/feedback\/([^/]+)\/status$/.exec(p), dm = /^\/api\/triage\/([^/]+)\/decision$/.exec(p); if (!m && !dm) return send(res, 404, { error: 'not found' });
        const parts = []; let n = 0;
        req.on('data', c => { n += c.length; if (n < 4096) parts.push(c); });
        req.on('end', () => { try { const b = JSON.parse(Buffer.concat(parts).toString('utf8')); if (dm) { const d = setDecision(data, decodeURIComponent(dm[1]), b.decision ?? '', b.note); return send(res, 200, { ok: true, decision: d }); } const j = setStatus(data, decodeURIComponent(m[1]), b.status); send(res, 200, { ok: true, status: j.status }); } catch (e) { send(res, e.status || 400, { error: e.message }); } });
        return;
      }
      if (req.method !== 'GET') return send(res, 405, { error: 'method' });
      if (p === '/' || p === '/index.html') return send(res, 200, fs.readFileSync(path.join(here, 'dashboard.html')), 'text/html; charset=utf-8');
      if (p === '/api/funnel') return send(res, 200, loadFunnel(readEvents(data)));
      if (p === '/fonts/Bangers-Regular.ttf') return send(res, 200, fs.readFileSync(FONT_FILE), 'font/ttf');
      if (p === '/api/usage') return send(res, 200, usageSummary(readEvents(data)));
      if (p === '/api/raids') return send(res, 200, readRaids(data).map(r => ({ id: r.id, build: r.build, surface: r.surface, level: r.level, kind: r.kind, districtSeed: r.districtSeed, outcome: r.outcome, seconds: r.seconds, mechs: (r.tracks || []).length, received: r.received })));
      if (p === '/api/meta') { const rs = readRaids(data); return send(res, 200, { builds: [...new Set(rs.map(r => r.build))].sort(), levels: [...new Set(rs.map(r => r.level))].sort((a, b) => a - b), layers: LAYERS, statuses: STATUSES }); }
      if (p === '/api/heat') {
        const q = url.searchParams, layer = q.get('layer') || 'players';
        if (!LAYERS.includes(layer)) return send(res, 400, { error: 'layer' });
        let rs = readRaids(data);
        if (q.get('build') && q.get('build') !== 'all') rs = rs.filter(r => r.build === q.get('build'));
        if (q.get('level') && q.get('level') !== 'all') rs = rs.filter(r => String(r.level) === q.get('level'));
        if (q.get('raid')) rs = rs.filter(r => r.id === q.get('raid'));
        const out = heatLayer(rs, layer), pick = pickMinimap(rs, minimapNames());
        return send(res, 200, { ...out, map: pick.file, mapNote: pick.note });
      }
      const mm = /^\/api\/minimap\/([a-z]+-L\d+-S-?\d+\.json)$/.exec(p);
      if (mm) { const f = path.join(MINIMAP_DIR, mm[1]); if (!minimapNames().includes(mm[1])) return send(res, 404, { error: 'not found' }); return send(res, 200, fs.readFileSync(f)); }
      if (p === '/minimaps/view.mjs') return send(res, 200, fs.readFileSync(path.join(MINIMAP_DIR, 'view.mjs')), 'text/javascript; charset=utf-8');
      if (p === '/api/feedback') return send(res, 200, readFeedback(data));
      if (p === '/api/triage') return send(res, 200, { triage: readTriage(), decisions: readDecisions(data), decisionValues: DECISIONS });
      if (p === '/api/board.md') return send(res, 200, boardMarkdown(readTriage(), readDecisions(data), readFeedback(data)), 'text/markdown; charset=utf-8');
      const s = /^\/api\/feedback\/([^/]+)\/shot\.png$/.exec(p);
      if (s) { const id = decodeURIComponent(s[1]); const root = path.resolve(data, 'feedback'), d = path.resolve(root, idOk(id) ? id : '..'), n = shotOf(d), f = n ? path.join(d, n) : d; if (!n || !f.startsWith(root + path.sep)) return send(res, 404, { error: 'not found' }); return send(res, 200, fs.readFileSync(f), n.endsWith('.jpg') ? 'image/jpeg' : 'image/png'); }
      send(res, 404, { error: 'not found' });
    } catch { send(res, 500, { error: 'error' }); }
  });
}

export const HOST = '127.0.0.1';
export async function listen(srv, port = 8378, host = HOST) {
  if (host !== HOST) throw new Error(`the dashboard is local only: it binds ${HOST}, not ${host}`);
  return new Promise(ok => srv.listen(port, HOST, () => ok(srv)));
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  const a = process.argv.slice(2); const hi = a.indexOf('--host');
  const host = hi >= 0 ? a[hi + 1] : (process.env.HL_DASH_HOST || HOST);
  const port = Number(process.env.HL_DASH_PORT || 8378), data = defaultData();
  try { await listen(create(data), port, host); console.log(`Metr0niks dashboard: http://127.0.0.1:${port}  (local only; data ${data})`); }
  catch (e) { console.error(e.message); process.exit(1); }
}
