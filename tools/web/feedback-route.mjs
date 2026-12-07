// npm run feedback:route [-- --json]            lists web reports in feedback/human/web/<id>/ not yet triaged and routed, with their owner
// npm run feedback:route -- --mark <triage.md> <id>...   records those ids as routed by that triage file
// State: feedback/human/web/routed.json ({ "<id>": { "triage": "<file>", "at": "<ISO>" } }). The Review Desk submit task uses this
// after kr0-linux pushes new reports (tools/web/feedback-push.sh), so each report is triaged and routed once.
// Owners: feedback/routes.json { "routes": [ { "game", "scene"?, "thread", "title" } ] }, the same file the Review Desk reads. A route with a
// scene wins over the game's own route; no match goes to the coordinator.
import fs from 'node:fs'; import path from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
const shotOf = dir => ['shot.jpg', 'shot.png'].find(f => fs.existsSync(path.join(dir, f))) || null;   // JPEG since 2026-12-07, PNG before

const field = (md, name) => (md.match(new RegExp(`^- ${name}: (.*)$`, 'm')) || [])[1] ?? '';
const text = md => ((md.split('## Text')[1] || '').match(/```\n([\s\S]*?)\n```/) || [])[1] ?? '';
export const Fallback = { thread: '', title: 'coordinator' };
export function readState(dir) { try { return JSON.parse(fs.readFileSync(path.join(dir, 'routed.json'), 'utf8')); } catch { return {}; } }
export function readRoutes(file) {
  try { const j = JSON.parse(fs.readFileSync(file, 'utf8')); return Array.isArray(j) ? j : Array.isArray(j?.routes) ? j.routes : []; } catch { return []; }
}
/// The owner of one report ({ game, scene }): a route naming its game and scene, else its game alone, else the coordinator.
export function route(report, routes) {
  const list = (routes || []).filter(r => r && typeof r.game === 'string');
  const game = report.game || report.surface || '', scene = report.scene || '';
  const hit = list.find(r => r.game === game && r.scene && r.scene === scene) || list.find(r => r.game === game && !r.scene);
  return hit ? { thread: hit.thread || '', title: hit.title || hit.game } : { ...Fallback };
}
export function pending(dir, routes = []) {
  const st = readState(dir);
  if (!fs.existsSync(dir)) return [];
  return fs.readdirSync(dir).sort().filter(id => !st[id] && fs.existsSync(path.join(dir, id, 'report.md'))).map(id => {
    const md = fs.readFileSync(path.join(dir, id, 'report.md'), 'utf8');
    const surface = field(md, 'Surface'), game = field(md, 'Game') || surface, scene = field(md, 'Scene'), kind = field(md, 'Kind');
    const o = route({ game, scene }, routes);
    return { id, received: field(md, 'Received'), build: field(md, 'Build'), surface, game, scene: scene === 'n/a' ? '' : scene, kind: kind === 'n/a' ? '' : kind,
      level: field(md, 'Level'), box: field(md, 'Box'), owner: o.title, thread: o.thread,
      shot: shotOf(path.join(dir, id)) ? `${id}/${shotOf(path.join(dir, id))}` : null, text: text(md) };
  });
}
export function mark(dir, triage, ids, at = new Date().toISOString()) {
  const st = readState(dir), known = new Set(fs.readdirSync(dir));
  for (const id of ids) { if (!known.has(id) || !fs.existsSync(path.join(dir, id, 'report.md'))) throw new Error(`no report ${id}`); st[id] = { triage, at }; }
  const sorted = Object.fromEntries(Object.keys(st).sort().map(k => [k, st[k]]));
  fs.writeFileSync(path.join(dir, 'routed.json'), JSON.stringify(sorted, null, 2) + '\n');
  return ids.length;
}
if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  const here = path.dirname(fileURLToPath(import.meta.url));
  const dir = path.resolve(here, '../../feedback/human/web'), a = process.argv.slice(2);
  const mi = a.indexOf('--mark');
  if (mi >= 0) { const [triage, ...ids] = a.slice(mi + 1); if (!triage || !ids.length) { console.error('usage: --mark <triage.md> <id>...'); process.exit(2); }
    console.log(`marked ${mark(dir, triage, ids)} routed by ${triage}`); }
  else { const p = pending(dir, readRoutes(path.resolve(here, '../../feedback/routes.json')));
    if (a.includes('--json')) console.log(JSON.stringify(p, null, 2));
    else { console.log(`${p.length} web report(s) not yet routed`);
      for (const r of p) console.log(`- ${r.id} [${r.game}${r.scene ? '/' + r.scene : ''}, ${r.build}, ${r.level}]${r.kind ? ' ' + r.kind : ''} -> ${r.owner}: ${r.text.replace(/\s+/g, ' ').slice(0, 160)}`); } }
}
