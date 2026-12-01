// tools/web/feedback-route.mjs: pending lists unrouted reports with their text, mark records them once, unknown ids are refused.
import fs from 'node:fs'; import os from 'node:os'; import path from 'node:path';
import { pending, mark, readState, route, readRoutes } from '../../tools/web/feedback-route.mjs';
import { render } from '../../tools/web/feedback-pull.mjs';
let n = 0; const ok = (c, m) => { if (!c) { console.error('feedback-route-check FAIL: ' + m); process.exit(1); } n++; };
const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'fbroute-'));
for (const [id, t] of [['a1', 'pause click error'], ['b2', 'slider looks weird']]) {
  fs.mkdirSync(path.join(dir, id)); fs.writeFileSync(path.join(dir, id, 'report.md'), render({ id, text: t, build: 'b', surface: 'web', level: 1 }));
}
fs.writeFileSync(path.join(dir, 'b2', 'shot.png'), 'x'); fs.writeFileSync(path.join(dir, 'triage.md'), '# t');
let p = pending(dir);
ok(p.length === 2 && p[0].id === 'a1' && p[0].text === 'pause click error' && p[0].surface === 'web' && p[0].level === '1', 'pending lists reports');
ok(p[0].shot === null && p[1].shot === 'b2/shot.png', 'shot path');
ok(mark(dir, '2026-01-01-triage.md', ['a1'], 'T') === 1 && readState(dir).a1.triage === '2026-01-01-triage.md', 'mark');
p = pending(dir); ok(p.length === 1 && p[0].id === 'b2', 'marked report leaves pending');
let threw = false; try { mark(dir, 't.md', ['nope']); } catch { threw = true; } ok(threw, 'unknown id refused');
threw = false; try { mark(dir, 't.md', ['triage.md']); } catch { threw = true; } ok(threw, 'non-report refused');
ok(pending(path.join(dir, 'missing')).length === 0, 'missing dir');
// the shared modal's tags (unity/Assets/Feedback): Game, Scene, Kind, Marked and Context in report.md; owners from feedback/routes.json
const md = render({ id: 'c3', text: 'wall seam', surface: 'sailout', source: { game: 'sailout', scene: 'SailOutLab', level: 'Neon City 1', build: '1.0' }, kind: 'look', marked: true, context: { look: 'toon', fps: 60 }, system: 'OS: x' });
ok(/^- Game: sailout$/m.test(md) && /^- Scene: SailOutLab$/m.test(md) && /^- Kind: look$/m.test(md) && /^- Marked: yes$/m.test(md) && /^- Level: Neon City 1$/m.test(md), 'modal tags render');
ok(md.indexOf('## Context') > 0 && md.indexOf('## Context') < md.indexOf('## System') && md.includes('"look": "toon"'), 'context fence before System');
const hl = render({ id: 'h', text: 't', surface: 'hardlight', source: { game: 'hardlight', level: 'level 3 · Undercity' }, context: { inRaid: true, tick: 812, raidSeed: 9, districtSeed: 4, mech: { x: 1.5, z: -2 } } });
ok(/^- Tick: 812$/m.test(hl) && /^- Seeds: raid 9, district 4$/m.test(hl) && /^- Mech: 1.5, -2$/m.test(hl) && /^- Box: none$/m.test(hl), 'raid lines filled from the modal context');
const old = render({ id: 'o', text: 't', surface: 'web', level: 2 });
ok(/^- Game: web$/m.test(old) && /^- Scene: n\/a$/m.test(old) && /^- Marked: no$/m.test(old) && !old.includes('## Context'), 'old reports still render');
const routes = [{ game: 'sailout', thread: 't1', title: 'SailOut' }, { game: 'sailout', scene: 'SailOutUplink', thread: 't2', title: 'Uplink' }, { game: 'hardlight', thread: 't3', title: 'QA' }];
ok(route({ game: 'sailout', scene: 'SailOutLab' }, routes).title === 'SailOut', 'game route');
ok(route({ game: 'sailout', scene: 'SailOutUplink' }, routes).thread === 't2', 'scene route wins');
ok(route({ game: 'nope' }, routes).title === 'coordinator' && route({ surface: 'hardlight' }, routes).title === 'QA', 'fallback and surface');
fs.mkdirSync(path.join(dir, 'c3')); fs.writeFileSync(path.join(dir, 'c3', 'report.md'), md);
p = pending(dir, routes); const c = p.find(x => x.id === 'c3');
ok(c && c.game === 'sailout' && c.scene === 'SailOutLab' && c.kind === 'look' && c.owner === 'SailOut' && c.thread === 't1', 'pending carries game, scene, kind, owner');
ok(p.find(x => x.id === 'b2').owner === 'coordinator', 'web report with no route goes to the coordinator');
const real = readRoutes(new URL('../../feedback/routes.json', import.meta.url));
ok(real.length >= 6 && ['hardlight', 'hardlight-lab', 'sailout', 'foundrylab', 'web', 'desktop'].every(g => real.some(r => r.game === g && typeof r.title === 'string')), 'feedback/routes.json names every game');
fs.rmSync(dir, { recursive: true, force: true });
console.log(`feedback-route-check: ${n} checks pass`);
