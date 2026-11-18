// tools/web/dashboard.mjs and feedback-pull.mjs: aggregation, heat binning, local-only bind, status writes, pull once.
import http from 'node:http'; import fs from 'node:fs'; import os from 'node:os'; import path from 'node:path'; import assert from 'node:assert/strict'; import { execFileSync } from 'node:child_process';
import { create, listen, usageSummary, heatLayer, setStatus, HOST } from '../../tools/web/dashboard.mjs';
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

// heat layers
let h = heatLayer([raid], 'players');
ok(h.raids === 1 && h.w === 480 && h.d === 336 && h.total === 4, 'players total');
ok(h.cells.find(c => c[0] === 2 && c[1] === 69 && c[2] === 2) && h.cells.find(c => c[0] === 3 && c[1] === 69 && c[2] === 1), 'players binned (dm to 4 m cells)');
h = heatLayer([raid], 'enemies'); ok(h.total === 4.5 && h.cells.find(c => c[0] === 4 && c[1] === 47 && c[2] === 3.5), 'enemy grid summed per cell');
h = heatLayer([raid], 'kills'); ok(h.total === 2 && h.points.length === 2 && h.cells.find(c => c[0] === 2 && c[1] === 2 && c[2] === 2), 'kills');
h = heatLayer([raid], 'deaths'); ok(h.total === 1, 'deaths'); h = heatLayer([raid], 'pickups'); ok(h.total === 1, 'pickups ignore points off the map');
h = heatLayer([raid, raid], 'kills'); ok(h.raids === 2 && h.total === 4, 'two raids add');
assert.throws(() => heatLayer([raid], 'nope')); n++;

// the server: loopback only, API shapes, status writes
await assert.rejects(listen(create(data), 0, '0.0.0.0'), /local only/); n++;
await assert.rejects(listen(create(data), 0, '::'), /local only/); n++;
const srv = create(data); await listen(srv, 0); ok(HOST === '127.0.0.1' && srv.address().address === '127.0.0.1', 'binds 127.0.0.1');
const base = 'http://127.0.0.1:' + srv.address().port; const j = async p => (await fetch(base + p)).json();
ok((await fetch(base + '/')).status === 200, 'page'); ok((await j('/api/usage')).sessions === 2, 'usage api');
ok((await j('/api/raids')).length === 1 && (await j('/api/heat?layer=kills&build=b1&level=1')).total === 2 && (await j('/api/heat?layer=kills&level=9')).raids === 0, 'raids and heat api');
ok((await fetch(base + '/api/heat?layer=x')).status === 400, 'bad layer');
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
// the CLI refuses a public host
let refused = false; try { execFileSync('node', ['tools/web/dashboard.mjs', '--host', '0.0.0.0'], { env: { ...process.env, HL_WEB_DATA: data, HL_DASH_PORT: '0' }, stdio: 'pipe' }); } catch (e) { refused = e.status === 1 && /local only/.test(String(e.stderr)); }
ok(refused, 'CLI refuses 0.0.0.0');
fs.rmSync(tmp, { recursive: true, force: true }); console.log(`web-dashboard-check: ${n} checks pass`);
