// npm run feedback:route [-- --json]            lists web reports in feedback/human/web/<id>/ not yet triaged and routed
// npm run feedback:route -- --mark <triage.md> <id>...   records those ids as routed by that triage file
// State: feedback/human/web/routed.json ({ "<id>": { "triage": "<file>", "at": "<ISO>" } }). The Review Desk submit task uses this
// after kr0-linux pushes new reports (tools/web/feedback-push.sh), so each report is triaged and routed once.
import fs from 'node:fs'; import path from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const field = (md, name) => (md.match(new RegExp(`^- ${name}: (.*)$`, 'm')) || [])[1] ?? '';
const text = md => ((md.split('## Text')[1] || '').match(/```\n([\s\S]*?)\n```/) || [])[1] ?? '';
export function readState(dir) { try { return JSON.parse(fs.readFileSync(path.join(dir, 'routed.json'), 'utf8')); } catch { return {}; } }
export function pending(dir) {
  const st = readState(dir);
  if (!fs.existsSync(dir)) return [];
  return fs.readdirSync(dir).sort().filter(id => !st[id] && fs.existsSync(path.join(dir, id, 'report.md'))).map(id => {
    const md = fs.readFileSync(path.join(dir, id, 'report.md'), 'utf8');
    return { id, received: field(md, 'Received'), build: field(md, 'Build'), surface: field(md, 'Surface'), level: field(md, 'Level'),
      box: field(md, 'Box'), shot: fs.existsSync(path.join(dir, id, 'shot.png')) ? `${id}/shot.png` : null, text: text(md) };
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
  const dir = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../../feedback/human/web'), a = process.argv.slice(2);
  const mi = a.indexOf('--mark');
  if (mi >= 0) { const [triage, ...ids] = a.slice(mi + 1); if (!triage || !ids.length) { console.error('usage: --mark <triage.md> <id>...'); process.exit(2); }
    console.log(`marked ${mark(dir, triage, ids)} routed by ${triage}`); }
  else { const p = pending(dir);
    if (a.includes('--json')) console.log(JSON.stringify(p, null, 2));
    else { console.log(`${p.length} web report(s) not yet routed`); for (const r of p) console.log(`- ${r.id} [${r.surface}, ${r.build}, level ${r.level}] ${r.text.replace(/\s+/g, ' ').slice(0, 160)}`); } }
}
