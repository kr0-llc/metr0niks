// npm run feedback:pending: what still needs routing to a thread, read from the repo (no desk needed).
//   submissions   review/submissions/*.json with status new (kr0's marks)
//   priorities    feedback/human/web/*-priorities-*.json with status new (kr0's tiers, grouped by owner thread)
//   reports       web and in-game reports no triage has covered yet
// Whoever routes (the coordinator, the desk owner thread) passes each item on, then sets "status": "received" and pushes.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { feedbackIndex } from './feedback.mjs';

const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
const readJson = f => { try { return JSON.parse(fs.readFileSync(f, 'utf8')); } catch (e) { return null; } };
const list = (dir, re) => fs.existsSync(dir) ? fs.readdirSync(dir).filter(f => re.test(f)).sort() : [];
const out = [];
for (const f of list(path.join(ROOT, 'review/submissions'), /\.json$/)) {
  const j = readJson(path.join(ROOT, 'review/submissions', f)); if (j && j.status === 'new') out.push(`submission ${j.id}: ${j.count} marks (review/submissions/${f})`);
}
for (const f of list(path.join(ROOT, 'feedback/human/web'), /-priorities-\d+\.json$/)) {
  const j = readJson(path.join(ROOT, 'feedback/human/web', f)); if (j && (j.status || 'new') === 'new') out.push(`priorities ${f}: ${(j.items || []).length} groups for ${(j.by_owner || []).length} owners (feedback/human/web/${f.replace(/\.json$/, '.md')})`);
}
const fx = feedbackIndex(ROOT);
if (fx.counts.unrouted) out.push(`${fx.counts.unrouted} reports not triaged yet (the desk's Analyze feedback does it)`);
console.log(out.length ? out.join('\n') : 'Nothing waiting to be routed.');
