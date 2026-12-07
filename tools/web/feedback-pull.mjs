// npm run feedback:pull  [--dry-run]  [--out <dir>]
// Copies every feedback item with status "new" from the web data folder (HL_WEB_DATA or ~/.local/share/metr0niks-web)
// to feedback/human/web/<id>/ (report.md + shot.jpg or shot.png + logs.txt), then sets the source status to "pulled".
// Never overwrites an existing folder: if one exists the item is skipped and stays "new".
import fs from 'node:fs'; import path from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
import { defaultData } from './dashboard.mjs';
const shotOf = dir => ['shot.jpg', 'shot.png'].find(f => fs.existsSync(path.join(dir, f))) || null;   // JPEG since 2026-12-07, PNG before

const fence = s => '```\n' + String(s ?? '').replace(/```/g, "'''").trimEnd() + '\n```';
// The log lines worth reading first: exceptions, errors and asserts, with the line after each (the top of its stack).
export function logErrors(text, max = 12) {
  const lines = String(text || '').split('\n'), out = []; let n = 0;
  for (let i = 0; i < lines.length; i++) {
    if (!/Exception|NullReference|^\[\d\d:\d\d:\d\d\] \[(Error|Assert)\]|^\[(Error|Assert)\]|^ERROR/.test(lines[i])) continue;
    n++; if (out.length < max * 2) out.push(lines[i].slice(0, 300), ...(lines[i + 1] && /^\s/.test(lines[i + 1]) ? [lines[i + 1].slice(0, 300)] : []));
  }
  return { count: n, excerpt: out.join('\n') };
}
export function render(r, logs = null, shot = 'shot.png') {
  // the modal's reports keep the raid fields (tick, seeds, mech, a box if a scene sends one) in context: read them from there when the top has none
  const c = r.context && typeof r.context === 'object' ? r.context : {};
  r = { ...r, tick: r.tick ?? c.tick, raidSeed: r.raidSeed ?? c.raidSeed, districtSeed: r.districtSeed ?? c.districtSeed, mech: r.mech ?? c.mech, box: r.box ?? c.box, inRaid: r.inRaid ?? c.inRaid };
  const b = r.box && typeof r.box === 'object' ? `x ${r.box.x}, y ${r.box.y}, w ${r.box.w}, h ${r.box.h} (0..1 of the image, origin top left)` : 'none';
  // Reports from the shared feedback modal (unity/Assets/Feedback) carry source {game, scene, build, level, platform}, kind, marked and the
  // scene's own context; older Hardlight reports carry only surface, level and the raid fields. Both render.
  const src = r.source && typeof r.source === 'object' ? r.source : {};
  const level = src.level || r.level;
  const ctx = r.context && typeof r.context === 'object' ? '## Context\n\n' + jsonFence(r.context) + '\n\n' : '';
  return `# Feedback ${r.id}\n\n- Game: ${src.game || r.surface || 'unknown'}\n- Scene: ${src.scene || 'n/a'}\n- Kind: ${r.kind || 'n/a'}\n- Marked: ${r.marked ? 'yes' : 'no'}\n`
    + `- Surface: ${r.surface ?? 'unknown'}\n- Build: ${r.build ?? src.build ?? 'unknown'}\n- Level: ${level ?? 'n/a'}${r.inRaid === false ? ' (not in a raid)' : ''}\n- Tick: ${r.tick ?? 'n/a'}\n`
    + `- Seeds: raid ${r.raidSeed ?? 'n/a'}, district ${r.districtSeed ?? 'n/a'}\n- Mech: ${r.mech ? `${r.mech.x}, ${r.mech.z}` : 'n/a'}\n- Box: ${b}\n- Received: ${r.received ?? 'n/a'}\n- Guest: ${r.uid ?? 'n/a'}\n\n`
    + `## Text\n\n${fence(r.text || '(no text)')}\n\n## Screenshot\n\n![screenshot](${shot})\n\n${ctx}## System\n\n${fence(r.system || 'n/a')}\n`
    + (logs != null ? logsSection(logs) : '');
}
// "## Logs": the file, its size, how many error lines, and those lines (the desk and the triage read them; the whole log is logs.txt).
function logsSection(logs) {
  const e = logErrors(logs);
  return `\n## Logs\n\n- File: [logs.txt](logs.txt), ${Math.max(1, Math.round(Buffer.byteLength(logs) / 1024))} KB\n- Errors: ${e.count}\n`
    + (e.count ? `\n${fence(e.excerpt)}\n` : '');
}
const jsonFence = o => '```json\n' + JSON.stringify(o, null, 2).replace(/```/g, "'''") + '\n```';
export function pull(data, outDir, dry = false) {
  const root = path.join(data, 'feedback'); const done = [], skipped = [];
  if (!fs.existsSync(root)) return { done, skipped };
  for (const id of fs.readdirSync(root).sort()) {
    const src = path.join(root, id), rf = path.join(src, 'report.json'); let r;
    try { r = JSON.parse(fs.readFileSync(rf, 'utf8')); } catch { continue; }
    if (r.status !== 'new') continue;
    const dest = path.join(outDir, id);
    if (fs.existsSync(dest)) { skipped.push(id); continue; }
    if (!dry) {
      fs.mkdirSync(dest, { recursive: true }); r.id = id;
      const lf = path.join(src, 'logs.txt'), logs = fs.existsSync(lf) ? fs.readFileSync(lf, 'utf8') : null;
      const shot = shotOf(src);
      fs.writeFileSync(path.join(dest, 'report.md'), render(r, logs, shot || 'shot.png'));
      if (shot) fs.copyFileSync(path.join(src, shot), path.join(dest, shot));
      if (logs != null) fs.copyFileSync(lf, path.join(dest, 'logs.txt'));
      delete r.id; r.status = 'pulled'; fs.writeFileSync(rf, JSON.stringify(r, null, 2));
    }
    done.push(id);
  }
  return { done, skipped };
}
if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  const a = process.argv.slice(2), dry = a.includes('--dry-run'), oi = a.indexOf('--out');
  const out = path.resolve(oi >= 0 ? a[oi + 1] : path.join(path.dirname(fileURLToPath(import.meta.url)), '../../feedback/human/web'));
  const { done, skipped } = pull(defaultData(), out, dry);
  console.log(`${dry ? 'would pull' : 'pulled'} ${done.length} to ${out}${done.length ? ': ' + done.join(', ') : ''}${skipped.length ? `; skipped (folder exists): ${skipped.join(', ')}` : ''}`);
}
