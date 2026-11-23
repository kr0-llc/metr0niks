// tools/web/dashboard.mjs and feedback-pull.mjs: aggregation, heat binning, local-only bind, status writes, pull once.
import http from 'node:http'; import fs from 'node:fs'; import os from 'node:os'; import path from 'node:path'; import assert from 'node:assert/strict'; import { execFileSync } from 'node:child_process';
import { create, listen, usageSummary, loadFunnel, funnelOf, FUNNEL_STEPS, heatLayer, setStatus, setDecision, readDecisions, readTriage, boardMarkdown, TRIAGE_FILE, HOST } from '../../tools/web/dashboard.mjs';
import { fitView, toCanvas, toWorld, cellRect, pickMinimap, decodeMap, cellColour } from '../../tools/web/minimaps/view.mjs';
import { minimapNames, MINIMAP_DIR, hostAllowed } from '../../tools/web/dashboard.mjs';
import { pull } from '../../tools/web/feedback-pull.mjs';
let n = 0; const ok = (c, m) => { assert.ok(c, m); n++; };
const tmp = fs.mkdtempSync(path.join(os.tmpdir(), 'hldash-')); const data = path.join(tmp, 'data');
const mk = (...p) => fs.mkdirSync(path.join(data, ...p), { recursive: true });
mk('events'); mk('raids', 'b1'); mk('feedback', 'fb1');
const ev = [
  { event: 'session_start', build: 'b1', uid: 'u1', surface: 'web', received: '2026-11-18T10:00:00Z' },
  { event: 'session_start', build: 'b1', uid: 'u2', surface: 'lab', received: '2026-11-19T10:00:00Z' },
  { event: 'raid_start', build: 'b1', uid: 'u1', surface: 'web', level: 1, received: '2026-11-18T10:01:00Z' },
  { event: 'raid_start', build: 'b1', uid: 'u1', surface: 'web', level: 2, received: '2026-11-18T10:05:00Z' },
  { event: 'raid_end', build: 'b1', uid: 'u1', surface: 'web', level: 1, outcome: 'extracted', seconds: 100, received: '2026-11-18T10:03:00Z' },
  { event: 'raid_end', build: 'b1', uid: 'u1', surface: 'web', level: 2, outcome: 'quit', seconds: 20, received: '2026-11-18T10:06:00Z' },
  { event: 'raid_end', build: 'b1', uid: 'u2', surface: 'lab', level: 1, outcome: 'quit', seconds: 30, received: '2026-11-19T10:06:00Z' }];
fs.writeFileSync(path.join(data, 'events', '2026-11-18.ndjson'), ev.map(e => JSON.stringify(e)).join('\n') + '\nnot json\n');
const raid = { build: 'b1', surface: 'web', level: 1, outcome: 'quit', seconds: 11.8, district: { w: 480, d: 336, cell: 4 },
  tracks: [[0, 90, 2780, 1, 90, 2780, 2, 130, 2780], [0, 10, 10]], grid: [[4, 47, 2], [4, 47, 1.5], [5, 47, 1]],
  events: [{ t: 1, e: 'kill', x: 10, z: 10 }, { t: 2, e: 'kill', x: 11, z: 11 }, { t: 3, e: 'down', x: 50, z: 50 }, { t: 4, e: 'crate', x: 70, z: 70 }, { t: 5, e: 'scrap', x: -3, z: 5 }], received: '2026-11-18T10:03:00Z' };
fs.writeFileSync(path.join(data, 'raids', 'b1', 'r1.json'), JSON.stringify(raid));
const png = Buffer.concat([Buffer.from([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a]), Buffer.alloc(8)]);
const rep = { build: 'b1', uid: 'u1', surface: 'web', text: 'the ``` door', box: { x: 0.1, y: 0.2, w: 0.3, h: 0.4 }, system: 'GPU x', inRaid: true, level: 1, tick: 271, mech: { x: 9, z: 278 }, received: '2026-11-18T10:04:00Z', status: 'new' };
fs.writeFileSync(path.join(data, 'feedback', 'fb1', 'report.json'), JSON.stringify(rep)); fs.writeFileSync(path.join(data, 'feedback', 'fb1', 'shot.png'), png);

// usage summary
const u = usageSummary(ev);
ok(u.sessions === 2 && u.guests === 2 && u.raidsStarted === 2 && u.raidsFinished === 3, 'usage counts');
ok(u.outcomes.quit === 2 && u.outcomes.extracted === 1 && u.perLevel['1'] === 1 && u.perLevel['2'] === 1, 'outcomes and levels');
ok(u.medianRaidSeconds === 30, 'median'); ok(u.perDay['2026-11-18'].raidsFinished === 2 && u.perDay['2026-11-19'].sessions === 1 && u.perDay['2026-11-18'].guests === 1, 'per day');
ok(u.perBuild.b1.sessions === 2 && u.perSurface.lab.raidsFinished === 1, 'per build and surface');
ok(usageSummary([]).medianRaidSeconds === 0, 'empty');

// load funnel: page events by sid, game events by uid (web surface only), drop-off, median load, quitters, by day and by build
{
  const pv = (sid, day, build, extra = {}) => ({ event: 'page_view', sid, build, surface: 'web', received: day + 'T10:00:00Z', ...extra });
  const web = (event, sid, day, build, extra = {}) => ({ event, sid, build, surface: 'web', received: day + 'T10:00:01Z', ...extra });
  const g = (event, uid, day, build, surface = 'web') => ({ event, uid, build, surface, received: day + 'T10:05:00Z' });
  const fe = [pv('s1', '2026-11-18', 'b1'), pv('s2', '2026-11-18', 'b1'), pv('s3', '2026-11-18', 'b1'), pv('s4', '2026-11-19', 'b2', { supported: false }), pv('s5', '2026-11-19', 'b2'), pv('s1', '2026-11-18', 'b1'),
    web('load_start', 's1', '2026-11-18', 'b1', { ms: 5 }), web('load_start', 's2', '2026-11-18', 'b1'), web('load_start', 's3', '2026-11-18', 'b1'), web('load_start', 's5', '2026-11-19', 'b2'),
    web('load_done', 's1', '2026-11-18', 'b1', { ms: 20000 }), web('load_done', 's2', '2026-11-18', 'b1', { ms: 40000 }), web('load_done', 's5', '2026-11-19', 'b2', { ms: 9000 }),
    web('page_hidden_before_load', 's3', '2026-11-18', 'b1', { ms: 7000 }), web('load_error', 's5', '2026-11-19', 'b2', { message: 'x' }),
    g('session_start', 'u1', '2026-11-18', 'b1'), g('session_start', 'u2', '2026-11-18', 'b1'), g('session_start', 'u1', '2026-11-18', 'b1'), g('session_start', 'u9', '2026-11-18', 'b1', 'lab'),
    g('raid_start', 'u1', '2026-11-18', 'b1'), g('raid_end', 'u1', '2026-11-18', 'b1'), g('raid_start', 'u1', '2026-11-18', 'b1'), g('session_start', 'u3', '2026-11-19', 'b2')];
  const f = funnelOf(fe); const by = Object.fromEntries(f.steps.map(x => [x.key, x]));
  ok(f.steps.map(x => x.key).join() === FUNNEL_STEPS.map(x => x[0]).join(), 'funnel step order');
  ok(by.visits.n === 5 && by.load_start.n === 4 && by.load_done.n === 3, 'web steps count distinct visits (a repeated page_view is one)');
  ok(by.session_start.n === 3 && by.raid_start.n === 1 && by.raid_end.n === 1, 'game steps count distinct guests on the web surface (the lab is left out)');
  ok(by.visits.drop === 0 && by.load_start.drop === 20 && by.load_done.drop === 25 && by.session_start.drop === 0 && by.raid_start.drop === 67 && by.raid_end.drop === 0, 'drop-off from the step above, never negative (session 3 of loaded 3)');
  ok(by.load_done.ofVisits === 60 && by.raid_end.ofVisits === 20, 'share of visits');
  ok(f.medianLoadSeconds === 20 && f.hiddenBeforeLoad === 1 && f.loadErrors === 1 && f.unsupported === 1, 'median load seconds, quitters, errors, unsupported browsers');
  const l = loadFunnel(fe);
  ok(l.perDay['2026-11-18'].steps[0].n === 3 && l.perDay['2026-11-19'].steps[0].n === 2 && l.perDay['2026-11-18'].medianLoadSeconds === 30, 'funnel by day');
  ok(l.perBuild.b1.hiddenBeforeLoad === 1 && l.perBuild.b2.loadErrors === 1 && l.perBuild.b2.steps[2].n === 1 && l.all.steps[0].n === 5, 'funnel by build and overall');
  const z = funnelOf([]); ok(z.steps.every(x => x.n === 0 && x.drop === 0 && x.ofVisits === 0) && z.medianLoadSeconds === 0, 'empty funnel is all zeros');
  ok(funnelOf([null, 3, { event: 'load_done' }, { event: 'session_start', uid: 'u', surface: 'web' }]).steps[3].n === 1, 'bad events are skipped');
}

// heat layers
let h = heatLayer([raid], 'players');
ok(h.raids === 1 && h.w === 480 && h.d === 336 && h.total === 4, 'players total');
ok(h.cells.find(c => c[0] === 2 && c[1] === 69 && c[2] === 2) && h.cells.find(c => c[0] === 3 && c[1] === 69 && c[2] === 1), 'players binned (dm to 4 m cells)');
h = heatLayer([raid], 'enemies'); ok(h.total === 4.5 && h.cells.find(c => c[0] === 4 && c[1] === 47 && c[2] === 3.5), 'enemy grid summed per cell');
h = heatLayer([raid], 'kills'); ok(h.total === 2 && h.points.length === 2 && h.cells.find(c => c[0] === 2 && c[1] === 2 && c[2] === 2), 'kills');
h = heatLayer([raid], 'deaths'); ok(h.total === 1, 'deaths'); h = heatLayer([raid], 'pickups'); ok(h.total === 1, 'pickups ignore points off the map');
h = heatLayer([raid, raid], 'kills'); ok(h.raids === 2 && h.total === 4, 'two raids add');
assert.throws(() => heatLayer([raid], 'nope')); n++;

// minimap: the world-to-canvas transform (z is north, drawn up), file selection, and the committed files
{
  const v = fitView(480, 336, 960, 680); ok(v.s === 2 && v.width === 960 && v.height === 672, 'fit scale');
  const near = (a, b) => Math.abs(a - b) < 1e-9;
  let p = toCanvas(0, 0, v); ok(near(p[0], 0) && near(p[1], 672), 'origin (south-west) is the bottom-left corner');
  p = toCanvas(480, 336, v); ok(near(p[0], 960) && near(p[1], 0), 'far corner (north-east) is the top-right');
  p = toCanvas(0, 336, v); ok(near(p[0], 0) && near(p[1], 0), 'north-west is top-left');
  p = toCanvas(9, 278, v); ok(p[1] < toCanvas(9, 20, v)[1], 'higher z draws higher on the canvas (north up)');
  const back = toWorld(...toCanvas(123.5, 77.25, v), v); ok(near(back[0], 123.5) && near(back[1], 77.25), 'round trip');
  const q = cellRect(0, 0, 4, v); ok(near(q.x, 0) && near(q.y, 672 - 8) && near(q.w, 8), 'row 0 cell sits on the south edge');
  const names = ['uplink-L1-S4.json', 'uplink-L2-S4.json', 'strike-L2-S4.json'];
  ok(pickMinimap([{ kind: 'uplink', level: 2, districtSeed: 4 }], names).file === 'uplink-L2-S4.json', 'exact file');
  ok(pickMinimap([{ kind: 'uplink', level: 5, districtSeed: 4 }], names).file === 'uplink-L1-S4.json', 'an uplink level without a file takes the seed\'s map (the Undercity ignores the level)');
  ok(pickMinimap([{ level: 1 }], names).file === 'uplink-L1-S4.json', 'kind and seed default to uplink and 4');
  let pk = pickMinimap([{ kind: 'strike', level: 3, districtSeed: 4 }], names); ok(pk.file === null && /strike-L3-S4/.test(pk.note), 'a Foundry level without a file falls back to the plain frame, with a note');
  pk = pickMinimap([{ kind: 'uplink', level: 1, districtSeed: 9 }], names); ok(pk.file === null && pk.note, 'unknown seed falls back');
  pk = pickMinimap([{ kind: 'uplink', level: 1, districtSeed: 4 }, { kind: 'uplink', level: 3, districtSeed: 4 }], names); ok(pk.file === 'uplink-L1-S4.json', 'mixed uplink levels share the one map');
  pk = pickMinimap([{ kind: 'uplink', level: 1, districtSeed: 4 }, { kind: 'strike', level: 2, districtSeed: 4 }], names); ok(pk.file === null && /pick one/.test(pk.note), 'mixed kinds: no map, a note');
  ok(pickMinimap([], names).file === null, 'no raids, no map');
  const files = minimapNames(); ok(files.includes('uplink-L1-S4.json'), 'the default district map is committed');
  for (let l = 1; l <= 5; l++) ok(files.includes(`uplink-L${l}-S4.json`), 'default level ' + l);
  for (const f of files) {
    const txt = fs.readFileSync(path.join(MINIMAP_DIR, f)); ok(txt.length < 300 * 1024, f + ' under 300 KB');
    const m = JSON.parse(txt.toString('utf8')); const dm = decodeMap(m);
    ok(m.w > 0 && m.d > 0 && m.h.length === Math.ceil(m.d / m.cell) && m.h.every(r => r.length === Math.ceil(m.w / m.cell)) && m.g.length === m.h.length && m.t.length === m.h.length, f + ' raster matches its size');
    ok(Array.isArray(m.route) && m.route.length >= 2 && m.spawn && m.extract, f + ' route, spawn, extract');
    let tall = 0; for (let z = 0; z < dm.cd; z++) for (let x = 0; x < dm.cw; x++) if (dm.h(x, z) > 0) tall++; ok(tall > dm.cw * dm.cd * 0.1 && tall < dm.cw * dm.cd * 0.95, f + ' has both buildings and open street');
    ok(m.spawn[0] >= 0 && m.spawn[0] <= m.w && m.spawn[1] >= 0 && m.spawn[1] <= m.d, f + ' spawn inside the map');
  }
  ok(cellColour(0, 1, [], 0).join() === '20,20,28' && cellColour(30, 1, [], 4)[0] > 100 && cellColour(20, 1, [], 25)[0] < 80, 'street dark, building light, plaza floor mid');
}

// the server: loopback only, API shapes, status writes
await assert.rejects(listen(create(data), 0, '0.0.0.0'), /local only/); n++;
await assert.rejects(listen(create(data), 0, '::'), /local only/); n++;
const srv = create(data); await listen(srv, 0); ok(HOST === '127.0.0.1' && srv.address().address === '127.0.0.1', 'binds 127.0.0.1');
const base = 'http://127.0.0.1:' + srv.address().port; const j = async p => (await fetch(base + p)).json();
ok((await fetch(base + '/')).status === 200, 'page');
ok((await j('/api/funnel')).all.steps.length === 6 && (await j('/api/funnel')).perDay['2026-11-18'].steps[3].n === 1, 'funnel api');
{ const ff = await fetch(base + '/fonts/Bangers-Regular.ttf'); ok(ff.status === 200 && (await ff.arrayBuffer()).byteLength > 50000, 'display font served from the shared file'); const html = await (await fetch(base + '/')).text(); ok(/Load funnel/.test(html) && /role="tab"/.test(html) && !/https?:\/\/(?!www\.w3\.org)/.test(html.replace(/\/\/.*$/gm, '')), 'page has the funnel, tab roles and no CDN'); } ok((await j('/api/usage')).sessions === 2, 'usage api');
ok((await j('/api/raids')).length === 1 && (await j('/api/heat?layer=kills&build=b1&level=1')).total === 2 && (await j('/api/heat?layer=kills&level=9')).raids === 0, 'raids and heat api');
ok((await fetch(base + '/api/heat?layer=x')).status === 400, 'bad layer');
{ const hh = await j('/api/heat?layer=players&level=1'); ok(hh.map === 'uplink-L1-S4.json' && hh.paths.length === 1, 'heat api names its minimap and carries the mech routes');
  const mj = await fetch(base + '/api/minimap/uplink-L1-S4.json'); ok(mj.status === 200 && JSON.parse(await mj.text()).w === 480, 'minimap api');
  ok((await fetch(base + '/api/minimap/..%2Fdashboard.mjs')).status === 404 && (await fetch(base + '/api/minimap/nope-L1-S4.json')).status === 404, 'minimap api serves only the minimap files');
  ok((await fetch(base + '/minimaps/view.mjs')).headers.get('content-type').startsWith('text/javascript'), 'view module served'); }
const fb = await j('/api/feedback'); ok(fb.length === 1 && fb[0].hasShot && fb[0].status === 'new', 'feedback api');
ok((await fetch(base + '/api/feedback/fb1/shot.png')).headers.get('content-type') === 'image/png', 'shot');
ok((await fetch(base + '/api/feedback/..%2F..%2Fx/shot.png')).status === 404, 'no shot outside');
const hostCode = await new Promise(r => http.get({ host: '127.0.0.1', port: srv.address().port, path: '/api/usage', headers: { Host: 'evil.example' } }, x => { x.resume(); r(x.statusCode); }));
ok(hostCode === 403, 'foreign Host header refused');
const post = (id, status) => fetch(`${base}/api/feedback/${id}/status`, { method: 'POST', body: JSON.stringify({ status }) });
ok((await post('fb1', 'triaged')).status === 200 && JSON.parse(fs.readFileSync(path.join(data, 'feedback/fb1/report.json'), 'utf8')).status === 'triaged', 'status saved');
for (const bad of ['pulled', 'rm -rf', '', null, 7]) ok((await post('fb1', bad)).status === 400, 'refuses status ' + bad);
ok((await post('..%2Fraids%2Fb1%2Fr1.json', 'fixed')).status !== 200 && (await post('..', 'fixed')).status !== 200, 'cannot leave feedback/');
ok(JSON.parse(fs.readFileSync(path.join(data, 'raids/b1/r1.json'), 'utf8')).status === undefined, 'raid file untouched');
assert.throws(() => setStatus(data, '../raids/b1/r1', 'fixed')); n++; assert.throws(() => setStatus(data, 'nope', 'fixed')); n++;
ok((await fetch(base + '/api/usage', { method: 'POST', body: '{}' })).status === 404, 'no other posts');
srv.close();

// feedback pull
fs.writeFileSync(path.join(data, 'feedback/fb1/report.json'), JSON.stringify(rep));   // back to new
mk('feedback', 'fb2'); fs.writeFileSync(path.join(data, 'feedback/fb2/report.json'), JSON.stringify({ ...rep, status: 'fixed' }));
const out = path.join(tmp, 'out');
let r = pull(data, out, true); ok(r.done.length === 1 && !fs.existsSync(out) && JSON.parse(fs.readFileSync(path.join(data, 'feedback/fb1/report.json'), 'utf8')).status === 'new', 'dry run changes nothing');
r = pull(data, out); const md = fs.readFileSync(path.join(out, 'fb1/report.md'), 'utf8');
ok(r.done[0] === 'fb1' && fs.existsSync(path.join(out, 'fb1/shot.png')) && !fs.existsSync(path.join(out, 'fb2')), 'copied once');
ok(/tick: 271/i.test(md) && /Level: 1/.test(md) && /Surface: web/.test(md) && /\(shot\.png\)/.test(md) && /x 0\.1, y 0\.2/.test(md) && /GPU x/.test(md), 'report.md fields');
ok(JSON.parse(fs.readFileSync(path.join(data, 'feedback/fb1/report.json'), 'utf8')).status === 'pulled', 'source marked pulled');
r = pull(data, out); ok(r.done.length === 0, 'second pull finds nothing');
fs.writeFileSync(path.join(data, 'feedback/fb1/report.json'), JSON.stringify(rep)); fs.writeFileSync(path.join(out, 'fb1/report.md'), 'mine');
r = pull(data, out); ok(r.skipped[0] === 'fb1' && fs.readFileSync(path.join(out, 'fb1/report.md'), 'utf8') === 'mine' && JSON.parse(fs.readFileSync(path.join(data, 'feedback/fb1/report.json'), 'utf8')).status === 'new', 'never overwrites');
// triage: decisions are the only other write, boardMarkdown groups the board calls by route
{
  assert.throws(() => setDecision(data, '../raids/b1/r1', 'board')); n++; assert.throws(() => setDecision(data, 'nope', 'board')); n++; assert.throws(() => setDecision(data, 'fb1', 'maybe')); n++;
  const d1 = setDecision(data, 'fb1', 'board', 'first'); ok(d1.decision === 'board' && readDecisions(data).fb1.note === 'first', 'decision saved');
  const tri = { items: { fb1: { title: 'Fix X', route: 'Garage' } }, routing: [] };
  const md = boardMarkdown(tri, readDecisions(data), [{ id: 'fb1', surface: 'web' }]); ok(/### Garage\n- Fix X \(web, fb1\): first/.test(md), 'board markdown groups by route');
  setDecision(data, 'fb1', 'later'); ok(/Nothing on the board/.test(boardMarkdown(tri, readDecisions(data), [])), 'only board calls are listed');
  setDecision(data, 'fb1', ''); ok(!('fb1' in readDecisions(data)), 'empty decision clears');
  const t = readTriage(TRIAGE_FILE); ok(Object.keys(t.items).length > 0 && Object.values(t.items).every(i => ['blocker', 'bug', 'ux', 'feel', 'idea', 'note'].includes(i.severity) && i.title), 'feedback/triage.json items have a severity and a title');
  ok(t.routing.every(r => r.items.every(id => id in t.items)), 'routing only names triaged items');
  const srv2 = await listen(create(data), 0); const port2 = srv2.address().port;
  const post = (u, b) => new Promise(res => { const q = http.request({ host: HOST, port: port2, path: u, method: 'POST' }, r => { r.resume(); res(r.statusCode); }); q.end(JSON.stringify(b)); });
  ok(await post('/api/triage/fb1/decision', { decision: 'board' }) === 200 && await post('/api/triage/fb1/decision', { decision: 'x' }) === 400 && await post('/api/triage/zz/decision', { decision: 'board' }) === 404, 'decision endpoint');
  const g = await new Promise(res => http.get({ host: HOST, port: port2, path: '/api/board.md' }, r => { let b = ''; r.on('data', c => b += c); r.on('end', () => res(b)); })); ok(/fb1/.test(g), '/api/board.md lists the board call');
  srv2.close();
}
// the CLI refuses a public host
let refused = false; try { execFileSync('node', ['tools/web/dashboard.mjs', '--host', '0.0.0.0'], { env: { ...process.env, HL_WEB_DATA: data, HL_DASH_PORT: '0' }, stdio: 'pipe' }); } catch (e) { refused = e.status === 1 && /local only/.test(String(e.stderr)); }
ok(refused, 'CLI refuses 0.0.0.0');
const ts = ['kr0-home.tail0245a1.ts.net'];
ok(hostAllowed('127.0.0.1:8378', {}, []) && hostAllowed('localhost', {}, []), 'loopback hosts are always allowed');
ok(!hostAllowed('kr0-home.tail0245a1.ts.net', { 'tailscale-user-login': 'a@b' }, []), 'a tailnet host is refused when not configured');
ok(!hostAllowed('kr0-home.tail0245a1.ts.net', {}, ts), 'a configured tailnet host is refused without the Tailscale identity header');
ok(hostAllowed('kr0-home.tail0245a1.ts.net', { 'tailscale-user-login': 'a@b' }, ts) && hostAllowed('KR0-HOME.tail0245a1.ts.net:443', { 'tailscale-user-login': 'a@b' }, ts), 'a configured tailnet host with the identity header is allowed');
ok(!hostAllowed('evil.example', { 'tailscale-user-login': 'a@b' }, ts), 'any other host is refused');
fs.rmSync(tmp, { recursive: true, force: true }); console.log(`web-dashboard-check: ${n} checks pass`);
