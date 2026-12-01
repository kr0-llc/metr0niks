// Lists FoundryLab feedback (F2 in the FoundryLab scene): newest first, with the note, level, and where the screenshot is.
// npm run foundrylab:feedback                 new items only
// npm run foundrylab:feedback -- --all        every item
// npm run foundrylab:feedback -- --mark <id> done    mark one read (also: new)
// FOUNDRYLAB_FEEDBACK_DIR overrides the folder (default ~/.local/share/metr0niks-foundrylab/feedback).
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';

const dir = process.env.FOUNDRYLAB_FEEDBACK_DIR || path.join(process.env.XDG_DATA_HOME || path.join(os.homedir(), '.local', 'share'), 'metr0niks-foundrylab', 'feedback');
const args = process.argv.slice(2);

function load() {
  if (!fs.existsSync(dir)) return [];
  return fs.readdirSync(dir).filter((f) => f.endsWith('.json')).map((f) => {
    const file = path.join(dir, f);
    try { return { file, ...JSON.parse(fs.readFileSync(file, 'utf8')) }; } catch { return null; }
  }).filter(Boolean).sort((a, b) => String(b.id).localeCompare(String(a.id)));
}

const mi = args.indexOf('--mark');
if (mi >= 0) {
  const id = args[mi + 1], status = args[mi + 2] || 'done';
  const item = load().find((r) => r.id === id);
  if (!item) { console.error(`no feedback '${id}' in ${dir}`); process.exit(1); }
  const { file, ...rest } = item;
  rest.status = status;
  fs.writeFileSync(file, JSON.stringify(rest, null, 2) + '\n');
  console.log(`${id}: ${status}`);
  process.exit(0);
}

const all = args.includes('--all');
const items = load().filter((r) => all || r.status !== 'done');
console.log(`${dir}\n${items.length} ${all ? 'item(s)' : 'new item(s)'}${items.length ? '' : ' (npm run foundrylab:feedback -- --all for everything)'}`);
for (const r of items) {
  const shot = r.screenshot ? path.join(dir, r.screenshot) + (r.marked ? ' (marked by kr0)' : '') : '(no screenshot)';
  const pos = (v) => (v ? v.join(' ') : '-');
  console.log(`\n${r.id}  [${r.status}]  ${r.category || 'no category'}  ${r.map || '?'}  ${r.mission || '?'}  tuning ${r.tuning}  ${r.freeCam ? 'free cam' : 'mech'}  via ${r.source || '?'}`);
  console.log(`  note: ${r.note || '(none)'}`);
  console.log(`  shot: ${shot}`);
  console.log(`  mech ${pos(r.mechPos)}   camera ${pos(r.camPos)}   Unity ${r.unity}`);
}
