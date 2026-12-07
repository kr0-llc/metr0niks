// tools/packs: link, never replace a real copy, relink a wrong link, seed copies without touching the source.
import fs from 'node:fs'; import os from 'node:os'; import path from 'node:path'; import assert from 'node:assert/strict'; import { execFileSync } from 'node:child_process';
import { ENTRIES, link, state } from '../../tools/packs/lib.mjs';

const tmp = fs.mkdtempSync(path.join(os.tmpdir(), 'packs-')); let n = 0;
const ok = (c, m) => { assert.ok(c, m); n++; };
try {
  const master = path.join(tmp, 'master'), a = path.join(tmp, 'a/unity'), b = path.join(tmp, 'b/unity');
  for (const e of ENTRIES) { fs.mkdirSync(path.join(master, e), { recursive: true }); fs.writeFileSync(path.join(master, e, 'f.txt'), e); fs.writeFileSync(path.join(master, e + '.meta'), 'guid'); }
  for (const u of [a, b]) fs.mkdirSync(path.join(u, 'Assets/SailOut'), { recursive: true });
  const r = link(a, { master });
  ok(r.length === ENTRIES.length * 2 && r.every(x => x.what === 'linked'), 'links every folder and meta');
  ok(fs.readFileSync(path.join(a, 'Assets/_DLNK/f.txt'), 'utf8') === '_DLNK', 'reads through the link');
  ok(fs.readFileSync(path.join(a, 'Assets/SailOut/Levels.meta'), 'utf8') === 'guid', 'nested folder and its meta link');
  ok(link(a, { master }).every(x => x.what === 'already linked'), 'second run changes nothing');
  fs.mkdirSync(path.join(b, 'Assets/FlatKit')); fs.writeFileSync(path.join(b, 'Assets/FlatKit/real.txt'), 'x');
  const rb = link(b, { master });
  ok(state(path.join(b, 'Assets'), master, 'FlatKit') === 'real' && rb.find(x => x.rel === 'FlatKit').what.startsWith('kept the real copy'), 'a real copy is kept');
  link(b, { master, replace: true });
  ok(state(path.join(b, 'Assets'), master, 'FlatKit') === 'link', '--replace swaps it for a link');
  fs.rmSync(path.join(b, 'Assets/_DLNK')); fs.symlinkSync(tmp, path.join(b, 'Assets/_DLNK'));
  ok(state(path.join(b, 'Assets'), master, '_DLNK') === 'wrong-link', 'a link elsewhere is noticed');
  link(b, { master }); ok(state(path.join(b, 'Assets'), master, '_DLNK') === 'link', 'and relinked');
  ok(link(a, { master: path.join(tmp, 'none') }).every(x => x.what.startsWith('not in the master')), 'an empty master links nothing');
  const gi = execFileSync('git', ['check-ignore', '-v', ...ENTRIES.map(e => `unity/Assets/${e}`)], { cwd: path.resolve(import.meta.dirname, '../..'), encoding: 'utf8' });
  for (const e of ENTRIES) ok(gi.includes(`unity/Assets/${e}`), `${e} is git-ignored as a symlink too (no trailing slash in .gitignore)`);
  // build-packs.sh (QA 2026-12-07 Q2): a player build takes the _DLNK link out, copies the baked kit in, and links _DLNK back on exit
  const c = path.join(tmp, 'c/unity'), from = path.join(tmp, 'from/unity'), kit = 'Assets/Hardlight/Resources/NeonAds';
  fs.mkdirSync(path.join(c, 'Assets'), { recursive: true }); fs.mkdirSync(path.join(from, kit), { recursive: true });
  fs.writeFileSync(path.join(from, kit, 'NeonAdKit.asset'), 'kit'); fs.writeFileSync(path.join(from, kit + '.meta'), 'guid');
  link(c, { master });
  const sh = path.resolve(import.meta.dirname, '../../tools/packs/build-packs.sh');
  const bash = (script) => execFileSync('bash', ['-c', script], { encoding: 'utf8', env: { ...process.env, HL_PACKS_DIR: master } });
  const seen = bash(`set -euo pipefail; . '${sh}'; trap restore_packs EXIT; prep_packs '${c}' '${from}'; [ -e '${c}/Assets/_DLNK' ] && echo STILL || echo GONE; cat '${c}/${kit}/NeonAdKit.asset'`);
  ok(seen.includes('GONE'), 'the _DLNK link is out during the build');
  ok(seen.includes('kit'), 'the baked kit is copied in');
  ok(state(path.join(c, 'Assets'), master, '_DLNK') === 'link' && state(path.join(c, 'Assets'), master, '_DLNK.meta') === 'link', 'and _DLNK is linked back on exit');
  ok(state(path.join(c, 'Assets'), master, 'FlatKit') === 'link', 'other packs stay linked');
  fs.rmSync(path.join(c, 'Assets/_DLNK')); fs.mkdirSync(path.join(c, 'Assets/_DLNK'));
  let refused = false; try { bash(`. '${sh}'; prep_packs '${c}' '${from}' 2>/dev/null`); } catch { refused = true; }
  ok(refused && fs.existsSync(path.join(c, 'Assets/_DLNK')), 'a real _DLNK copy stops the build and is never deleted');
  const none = path.join(tmp, 'd/unity'); fs.mkdirSync(path.join(none, 'Assets'), { recursive: true });
  refused = false; try { bash(`. '${sh}'; prep_packs '${none}' '${path.join(tmp, 'nowhere')}' 2>/dev/null`); } catch { refused = true; }
  ok(refused, 'no kit anywhere stops the build with the bake hint');
  console.log(`packs-check: ${n} checks pass`);
} finally { fs.rmSync(tmp, { recursive: true, force: true }); }
