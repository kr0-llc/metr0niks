// The paid and generated asset folders that git never holds (Asset Store licence, size): one master copy outside every checkout, symlinked into
// each worktree that needs it (kr0 2026-12-03). Paths are relative to unity/Assets; each folder has a sibling .meta that travels with it, so the
// GUIDs (and every level scene that points at pack assets) match in all checkouts.
import fs from 'node:fs'; import os from 'node:os'; import path from 'node:path';

export const ENTRIES = ['_DLNK', 'FlatKit', 'Frame_M_BW', 'Protofactor', '_IndustrialZone', 'SailOut/Levels'];

export const masterDir = () => path.resolve(process.env.HL_PACKS_DIR || path.join(os.homedir(), 'Developer/Metr0niks-packs'));

const lst = (p) => { try { return fs.lstatSync(p); } catch { return null; } };

/// What one checkout holds for one name (a folder or its .meta): 'link' (to the master), 'wrong-link', 'real', or 'none'.
export function state(assets, master, rel) {
  const p = path.join(assets, rel); const s = lst(p);
  if (!s) return 'none';
  if (!s.isSymbolicLink()) return 'real';
  return path.resolve(path.dirname(p), fs.readlinkSync(p)) === path.join(master, rel) ? 'link' : 'wrong-link';
}

/// Symlinks the master's folders (and .metas) into <unity>/Assets. A real copy already there is never replaced (replace: true swaps it for a link
/// after the master holds it). Returns one {rel, what} per name.
export function link(unity, { master = masterDir(), only = null, replace = false } = {}) {
  const assets = path.join(unity, 'Assets'); const out = [];
  for (const e of ENTRIES) {
    if (only && !only.includes(e)) continue;
    for (const rel of [e, e + '.meta']) {
      const src = path.join(master, rel);
      if (!lst(src)) { out.push({ rel, what: 'not in the master (seed it first)' }); continue; }
      const st = state(assets, master, rel); const dst = path.join(assets, rel);
      if (st === 'link') { out.push({ rel, what: 'already linked' }); continue; }
      if (st === 'real' && !replace) { out.push({ rel, what: 'kept the real copy here (--replace to swap it for a link)' }); continue; }
      if (st === 'real' || st === 'wrong-link') fs.rmSync(dst, { recursive: true, force: true });
      fs.mkdirSync(path.dirname(dst), { recursive: true });
      fs.symlinkSync(src, dst);
      out.push({ rel, what: 'linked' });
    }
  }
  return out;
}
