// npm run feedback:pull  [--dry-run]  [--out <dir>]
// Copies every feedback item with status "new" from the web data folder (HL_WEB_DATA or ~/.local/share/metr0niks-web)
// to feedback/human/web/<id>/ (report.md + shot.png), then sets the source status to "pulled".
// Never overwrites an existing folder: if one exists the item is skipped and stays "new".
// When the player drew a box, shot-boxed.png is the same shot with the box drawn on (pink); triage reads that one.
// npm run feedback:pull -- --box-existing  adds shot-boxed.png to reports already in the repo that have a box but no boxed shot.
import fs from 'node:fs'; import path from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
import { defaultData } from './dashboard.mjs';
import { boxedPng, validBox } from './png-box.mjs';

const fence = s => '```\n' + String(s ?? '').replace(/```/g, "'''").trimEnd() + '\n```';
export function render(r) {
  const b = r.box && typeof r.box === 'object' ? `x ${r.box.x}, y ${r.box.y}, w ${r.box.w}, h ${r.box.h} (0..1 of the image, origin top left)` : 'none';
  return `# Feedback ${r.id}\n\n- Surface: ${r.surface ?? 'unknown'}\n- Build: ${r.build ?? 'unknown'}\n- Level: ${r.level ?? 'n/a'}${r.inRaid === false ? ' (not in a raid)' : ''}\n- Tick: ${r.tick ?? 'n/a'}\n- Seeds: raid ${r.raidSeed ?? 'n/a'}, district ${r.districtSeed ?? 'n/a'}\n- Mech: ${r.mech ? `${r.mech.x}, ${r.mech.z}` : 'n/a'}\n- Box: ${b}\n- Received: ${r.received ?? 'n/a'}\n- Guest: ${r.uid ?? 'n/a'}\n\n## Text\n\n${fence(r.text || '(no text)')}\n\n## Screenshot\n\n${r.boxed ? `![screenshot with the player's box](shot-boxed.png)\n\nClean: [shot.png](shot.png)` : '![screenshot](shot.png)'}\n\n## System\n\n${fence(r.system || 'n/a')}\n`;
}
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
      const shot = path.join(src, 'shot.png');
      if (fs.existsSync(shot)) {
        fs.copyFileSync(shot, path.join(dest, 'shot.png'));
        if (validBox(r.box)) { try { fs.writeFileSync(path.join(dest, 'shot-boxed.png'), boxedPng(fs.readFileSync(shot), r.box)); r.boxed = true; } catch { /* odd PNG: keep the clean shot and the numbers */ } }
      }
      fs.writeFileSync(path.join(dest, 'report.md'), render(r));
      delete r.id; delete r.boxed; r.status = 'pulled'; fs.writeFileSync(rf, JSON.stringify(r, null, 2));
    }
    done.push(id);
  }
  return { done, skipped };
}
// Reports already pulled: parse the Box line of report.md, write shot-boxed.png and point the Screenshot section at it.
export function boxExisting(outDir) {
  const done = [];
  for (const id of fs.existsSync(outDir) ? fs.readdirSync(outDir).sort() : []) {
    const dir = path.join(outDir, id), md = path.join(dir, 'report.md'), shot = path.join(dir, 'shot.png');
    if (!fs.existsSync(md) || !fs.existsSync(shot) || fs.existsSync(path.join(dir, 'shot-boxed.png'))) continue;
    const text = fs.readFileSync(md, 'utf8'), m = text.match(/^- Box: x ([\d.]+), y ([\d.]+), w ([\d.]+), h ([\d.]+)/m);
    if (!m) continue;
    const box = { x: +m[1], y: +m[2], w: +m[3], h: +m[4] }; if (!validBox(box)) continue;
    try { fs.writeFileSync(path.join(dir, 'shot-boxed.png'), boxedPng(fs.readFileSync(shot), box)); } catch { continue; }
    fs.writeFileSync(md, text.replace('![screenshot](shot.png)', "![screenshot with the player's box](shot-boxed.png)\n\nClean: [shot.png](shot.png)"));
    done.push(id);
  }
  return done;
}
if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  const a = process.argv.slice(2), dry = a.includes('--dry-run'), oi = a.indexOf('--out');
  const out = path.resolve(oi >= 0 ? a[oi + 1] : path.join(path.dirname(fileURLToPath(import.meta.url)), '../../feedback/human/web'));
  if (a.includes('--box-existing')) { const b = boxExisting(out); console.log(`boxed ${b.length} existing report(s)${b.length ? ': ' + b.join(', ') : ''}`); process.exit(0); }
  const { done, skipped } = pull(defaultData(), out, dry);
  console.log(`${dry ? 'would pull' : 'pulled'} ${done.length} to ${out}${done.length ? ': ' + done.join(', ') : ''}${skipped.length ? `; skipped (folder exists): ${skipped.join(', ')}` : ''}`);
}
