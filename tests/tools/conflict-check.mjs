// npm test (so the pre-push hook): no merge-conflict markers in tracked files, and no decision id used by two rows of a log
// (.gitattributes keeps both rows of a decision-log merge, so a clash shows up here instead of as markers). tools/git/README.md.
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import { resolve, dirname, join } from 'node:path';

const ROOT = resolve(dirname(fileURLToPath(import.meta.url)), '../..');
// Pure: marker lines in a text (a <<<<<<< or >>>>>>> line, or a ======= line between them).
export function markers(text) {
  const out = []; let open = false;
  text.split('\n').forEach((l, i) => {
    if (/^<{7}( |$)/.test(l)) { open = true; out.push(i + 1); } else if (/^>{7}( |$)/.test(l)) { open = false; out.push(i + 1); }
    else if (open && /^={7}$/.test(l)) out.push(i + 1);
  });
  return out;
}
// Pure: ids that start more than one table row.
export function duplicateIds(text) {
  const seen = new Map();
  for (const l of text.split('\n')) { const m = l.match(/^\| *((?:GDD|TDD|LORE)-D\d+) *\|/); if (m) seen.set(m[1], (seen.get(m[1]) || 0) + 1); }
  return [...seen].filter(([, c]) => c > 1).map(([id]) => id);
}

let n = 0; const ok = (name, f) => { f(); n++; };
ok('marker finder', () => {
  assert.deepEqual(markers('a\n<<<<<<< HEAD\nb\n=======\nc\n>>>>>>> x\n'), [2, 4, 6]);
  assert.deepEqual(markers('Title\n=======\n'), []);
  assert.deepEqual(duplicateIds('| GDD-D1 | a |\n| GDD-D2 | b |\n| GDD-D1 | c |\n'), ['GDD-D1']);
});
ok('no conflict markers in tracked files', () => {
  const r = spawnSync('git', ['grep', '-I', '-l', '-E', '^(<{7}|>{7})( |$)', '--', '.', ':!tests/tools/conflict-check.mjs'], { cwd: ROOT, encoding: 'utf8' });
  const bad = r.stdout.split('\n').filter(Boolean).filter((f) => markers(readFileSync(join(ROOT, f), 'utf8')).length);
  assert.deepEqual(bad, [], `merge-conflict markers left in: ${bad.join(', ')} (finish the merge before you push)`);
});
ok('decision ids are unique', () => {
  for (const f of ['decisions/gdd-decisions.md', 'decisions/tdd-decisions.md', 'decisions/lore-decisions.md']) {
    let t = ''; try { t = readFileSync(join(ROOT, f), 'utf8'); } catch { continue; }
    const d = duplicateIds(t);
    assert.deepEqual(d, [], `${f}: ${d.join(', ')} used by two rows (two threads took the same id; give one the next free id: npm run reserve -- gdd)`);
  }
});
console.log(`conflict-check: ${n} checks passed`);
