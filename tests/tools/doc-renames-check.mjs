// Unit test of the pure parts of tools/docs/renames.mjs, fed fake `git diff --name-status` text.
import assert from 'node:assert/strict';
import { parseNameStatus, withParents, namesPath, findHits } from '../../tools/docs/renames.mjs';

let n = 0;
const t = (name, fn) => { fn(); n++; };

const text = ['M\tCLAUDE.md', 'A\tnew/file.md', 'D\told/dir/a.md', 'D\told/dir/b.md', 'R100\ttools/x/run.mjs\ttools/y/run.mjs', 'R087\tdocs/a.md\tdocs/b.md', ''].join('\n');
const gone = parseNameStatus(text);
t('parses deletes and renames, ignores adds and edits', () => {
  assert.deepEqual(gone.map((g) => g.from), ['old/dir/a.md', 'old/dir/b.md', 'tools/x/run.mjs', 'docs/a.md']);
  assert.equal(gone[2].to, 'tools/y/run.mjs');
  assert.equal(gone[0].to, null);
});
t('adds parent folders that no longer exist, with the new folder for a rename', () => {
  const all = withParents(gone, (rel) => rel === 'docs' || rel === 'tools');
  const froms = all.map((g) => g.from);
  assert.ok(froms.includes('old/dir') && froms.includes('old') && froms.includes('tools/x'));
  assert.ok(!froms.includes('docs') && !froms.includes('tools'));
  assert.equal(all.find((g) => g.from === 'tools/x').to, 'tools/y');
});
t('namesPath wants a whole path, not a longer one', () => {
  assert.ok(namesPath('see `tools/x/run.mjs` here', 'tools/x/run.mjs'));
  assert.ok(namesPath('run tools/x/run.mjs.', 'tools/x/run.mjs'));
  assert.ok(namesPath('in tools/x/ now', 'tools/x'));
  assert.ok(!namesPath('tools/x/run.mjs.bak', 'tools/x/run.mjs'));
  assert.ok(!namesPath('tools/xylo/run.mjs', 'tools/x'));
  assert.ok(!namesPath('unity/tools/x/run.mjs', 'tools/x/run.mjs'));
});
t('findHits prints doc, line and the new path', () => {
  const docs = [{ rel: 'CLAUDE.md', lines: [[1, 'fine'], [2, 'run `tools/x/run.mjs`']] }];
  const hits = findHits(docs, [{ from: 'tools/x/run.mjs', to: 'tools/y/run.mjs' }, { from: 'gone/f.md', to: null }]);
  assert.deepEqual(hits, ['CLAUDE.md:2  tools/x/run.mjs  (now: tools/y/run.mjs)']);
});
t('no gone paths, no hits', () => assert.deepEqual(findHits([{ rel: 'a.md', lines: [[1, 'x']] }], []), []));
console.log(`doc-renames-check: ${n} checks pass`);
