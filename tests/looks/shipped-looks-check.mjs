// Sandbox slice 5 (design/plans/2026-12-09-sandbox-redesign.md, G4): the shipped looks file the Settings Shader dropdown reads
// (unity/Assets/Hardlight/Resources/Looks/shipped-looks.json, LookProfile.LoadShipped). The same rules as LookProfile.ValidateShipped:
// it parses, version 1, ids unique, a Loc name per entry (in en.json and es.json), a look and style this build has, no two shipped
// entries with one look, the default listed, shipped and equal to the code's DefaultShader and DefaultStyle (kr0's call, GDD-D276), and no
// hidden look that a built-in look profile (LookProfile.Profiles.cs: Standard, Bold comic, Noir rain) puts on. Looks and styles are enum names only
// (no numbers, no comma lists), as LookProfile.ParseName.
import { readFileSync, existsSync } from 'node:fs';
import { join } from 'node:path';

const root = 'unity/Assets/Hardlight';
const file = join(root, 'Resources/Looks/shipped-looks.json');
let bad = 0;
const fail = (m) => { console.error('FAIL shipped-looks: ' + m); bad++; };

const code = readFileSync(join(root, 'Runtime/Dressing/LookProfile.cs'), 'utf8');
const enumOf = (name) => {
  const m = code.match(new RegExp(`public enum ${name} \\{([^}]*)\\}`));
  return m ? m[1].split(',').map((s) => s.trim().split(/\s|=/)[0]).filter(Boolean) : [];
};
const looks = enumOf('ShaderLook'), styles = enumOf('FlatKitStyle');
const menuLooks = ((code.match(/MenuLooks = \{([^}]*)\}/) || [])[1] || '').split(',').map((s) => s.trim().replace('ShaderLook.', '')).filter(Boolean);
const defShader = (code.match(/DefaultShader = ShaderLook\.(\w+)/) || [])[1];
const defStyle = (code.match(/DefaultStyle = FlatKitStyle\.(\w+)/) || [])[1];
if (!looks.length || !styles.length || !menuLooks.length || !defShader || !defStyle) fail('could not read ShaderLook, FlatKitStyle, MenuLooks or the defaults from LookProfile.cs');

// the looks the built-in profiles use (a pick of one must never put on a look Settings does not list)
const profFile = join(root, 'Runtime/Dressing/LookProfile.Profiles.cs');
const prof = existsSync(profFile) ? readFileSync(profFile, 'utf8') : '';
const builtinPairs = [`${defShader}/${defStyle}`];
for (const nm of ['bold', 'noir']) {
  const mm = prof.match(new RegExp(`${nm}\\.Look = ShaderLook\\.(\\w+)(?:; ${nm}\\.Style = FlatKitStyle\\.(\\w+))?`));
  if (!mm) fail(`could not read the ${nm} profile's look from LookProfile.Profiles.cs`); else builtinPairs.push(mm[1] === 'FlatKit' ? `FlatKit/${mm[2]}` : mm[1]);
}

const lang = (n) => JSON.parse(readFileSync(join(root, 'Resources/Text/lang', n + '.json'), 'utf8'));
const en = lang('en'), es = lang('es');

if (!existsSync(file)) fail(`${file} is missing`);
if (!existsSync(file + '.meta')) fail(`${file}.meta is missing (Unity would not import it into the build)`);
let d = null;
try { d = JSON.parse(readFileSync(file, 'utf8')); } catch (e) { fail('does not parse: ' + e.message); }

if (d) {
  if (d.version !== 1) fail(`version ${d.version} (LookProfile reads 1)`);
  if (!Array.isArray(d.looks) || !d.looks.length) fail('no looks');
  const ids = new Set(), pairs = new Set();
  const norm = (s) => String(s ?? '').toLowerCase();
  const find = (list, s) => list.find((x) => norm(x) === norm(s));
  for (const e of d.looks || []) {
    if (!e || typeof e.id !== 'string' || !/^[a-z0-9-]+$/.test(e.id)) { fail(`bad id ${e && e.id}`); continue; }
    if (ids.has(e.id)) fail(`id ${e.id} twice`); ids.add(e.id);
    if (typeof e.name !== 'string' || !e.name) fail(`${e.id}: no Loc name`);
    else { if (!(e.name in en)) fail(`${e.id}: Loc name ${e.name} is not in en.json`); if (!(e.name in es)) fail(`${e.id}: Loc name ${e.name} is not in es.json`); }
    if (typeof e.hidden !== 'boolean') fail(`${e.id}: hidden must be true or false`);
    const look = find(looks, e.look);
    if (!look || !menuLooks.includes(look)) { fail(`${e.id}: look ${e.look} is not a menu look (${menuLooks.join(' ')})`); continue; }
    const style = find(styles, e.style);
    if (look === 'FlatKit' ? !style : (e.style && !style)) { fail(`${e.id}: style ${e.style} is not one of ${styles.join(' ')}`); continue; }
    const pair = look === 'FlatKit' ? `${look}/${style}` : look;
    if (!e.hidden) { if (pairs.has(pair)) fail(`${e.id}: ships ${pair} a second time`); pairs.add(pair); }
    else if (builtinPairs.includes(pair)) fail(`${e.id}: is hidden but a built-in look profile puts ${pair} on`);
  }
  const def = (d.looks || []).find((e) => e && e.id === d.defaultLook);
  if (!def) fail(`the default ${d.defaultLook} is not in the list`);
  else {
    if (def.hidden) fail(`the default ${def.id} is hidden`);
    const l = find(looks, def.look), s = find(styles, def.style);
    if (l !== defShader || (l === 'FlatKit' && s !== defStyle)) fail(`the default ${def.id} is ${def.look}/${def.style}, the game's default is ${defShader}/${defStyle} (kr0's call, GDD-D276)`);
  }
  if (!bad) console.log(`shipped-looks-check ok: ${d.looks.length} looks, ${pairs.size} shipped, default ${d.defaultLook}`);
}
process.exit(bad ? 1 : 0);
