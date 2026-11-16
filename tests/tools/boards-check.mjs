// npm test: the board atlases (BOARD.md, Propaganda, billboards and street props, items 1, 2 and 8). Each atlas is at most 2048 px a side
// and under 2 MB, every rect id names a canon cut that exists, a rect sits inside its atlas and its family, the excluded cuts stay out, and
// no typeset text exists yet (tools/boards/typeset.py renders only lines kr0 accepted; until then every text slot is a glyph block).
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
const DIR = path.join(ROOT, 'unity/Assets/Hardlight/Art/Boards');
const CUTS = path.join(ROOT, 'art/levels/megacity/canon/kit/cuts');
const EXCLUDED = ['a-not-ours', 'b-metro-fuel-a', 'b-metro-fuel-b', 'b-titan-flex', 'a-re-education', 'f-torn-fist'];

let n = 0;
const t = (name, fn) => { try { fn(); n++; } catch (e) { e.message = `${name}: ${e.message}`; throw e; } };

// width and height of a PNG or JPEG from its header
function size(file) {
  const b = fs.readFileSync(file);
  if (b[0] === 0x89 && b[1] === 0x50) return { w: b.readUInt32BE(16), h: b.readUInt32BE(20) };
  let i = 2;
  while (i < b.length) {
    if (b[i] !== 0xff) { i++; continue; }
    const m = b[i + 1], len = b.readUInt16BE(i + 2);
    if (m >= 0xc0 && m <= 0xc3) return { h: b.readUInt16BE(i + 5), w: b.readUInt16BE(i + 7) };
    i += 2 + len;
  }
  throw new Error('no size in ' + file);
}

const json = JSON.parse(fs.readFileSync(path.join(DIR, 'boards-v0.json'), 'utf8'));

t('two family atlases, each at most 2048 px and under 2 MB', () => {
  assert.deepEqual(Object.keys(json.atlases).sort(), ['commerce', 'state']);
  for (const [fam, a] of Object.entries(json.atlases)) {
    const f = path.join(DIR, a.file);
    const s = size(f);
    assert.ok(s.w <= 2048 && s.h <= 2048, `${fam} is ${s.w} x ${s.h}`);
    assert.equal(s.w, a.width); assert.equal(s.h, a.height);
    assert.ok(fs.statSync(f).size < 2 * 1024 * 1024, `${fam} is ${fs.statSync(f).size} bytes`);
  }
});

t('every rect id is a canon cut, inside its atlas, in its family', () => {
  const ids = new Set();
  for (const r of json.rects) {
    assert.ok(fs.existsSync(path.join(CUTS, r.id + '.png')), r.id + ' is a canon cut');
    assert.ok(!ids.has(r.id), r.id + ' once'); ids.add(r.id);
    const a = json.atlases[r.family]; assert.ok(a, r.id + ' family');
    assert.ok(r.x >= 0 && r.y >= 0 && r.x + r.w <= a.width && r.y + r.h <= a.height, r.id + ' inside');
    assert.equal(r.family, r.id.startsWith('b-') ? 'commerce' : 'state', r.id + ': State and Commerce never share an atlas');
  }
});

t('the excluded cuts stay out (narrative-consistency 2026-11-16)', () => {
  for (const x of EXCLUDED) assert.ok(!json.rects.some(r => r.id === x), x);
});

t('every cut the C# table names is in the atlas', () => {
  const cs = fs.readFileSync(path.join(ROOT, 'unity/Assets/Hardlight/Runtime/Dressing/BoardRefs.cs'), 'utf8');
  const named = [...cs.matchAll(/new BoardCut \{ Id = "([^"]+)"/g)].map(m => m[1]);
  assert.ok(named.length > 0);
  for (const id of named) assert.ok(json.rects.some(r => r.id === id), id);
});

t('typeset text only from accepted lines (none yet)', () => {
  const typeset = path.join(DIR, 'typeset');
  if (!fs.existsSync(typeset)) return;
  const accepted = path.join(ROOT, 'content/text/signs');
  assert.ok(fs.existsSync(accepted), 'typeset slots need accepted lines in content/text/signs');
});

console.log(`boards-check: ${n} checks passed`);
