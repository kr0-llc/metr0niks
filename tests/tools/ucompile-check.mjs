// npm test: the pure parts of the velocity tools (tools/ucompile, tools/git, tools/reserve). No Unity, no dotnet.
import assert from 'node:assert/strict';
import { parseRsp, ownerOf, diagnostics, parseArgs } from '../../tools/ucompile/ucompile.mjs';
import { slug, todo } from '../../tools/ucompile/watch.mjs';
import { settle } from '../../tools/git/merge-protocol.mjs';
import { highest } from '../../tools/reserve/reserve.mjs';

let n = 0; const ok = (name, f) => { f(); n++; };
ok('rsp split', () => {
  const r = parseRsp('-target:library\n-out:"Library/Bee/artifacts/x.dag/A.dll"\n-r:"Library/Bee/artifacts/x.dag/B.ref.dll"\n-r:"Library/PackageCache/p/C.dll"\n"Assets/A/One.cs"\n', new Set(['A', 'B']));
  assert.deepEqual(r.sources, ['Assets/A/One.cs']); assert.deepEqual(r.deps, ['B']);
  assert.equal(r.opts.length, 4); assert.deepEqual(r.opts[2], { dep: 'B' });
});
ok('owner of a new file', () => {
  const tree = new Map([['Assets/H', { asmdef: 'H' }], ['Assets/H/Ext', { asmref: 'GUID:abc' }], ['Assets/H/Ext2', { asmref: 'H.Other' }]]);
  const g = new Map([['abc', 'H.Runtime']]);
  assert.equal(ownerOf('Assets/H/Deep/X.cs', tree, g), 'H');
  assert.equal(ownerOf('Assets/H/Ext/X.cs', tree, g), 'H.Runtime');
  assert.equal(ownerOf('Assets/H/Ext2/X.cs', tree, g), 'H.Other');
  assert.equal(ownerOf('Assets/Loose/Editor/X.cs', tree, g), 'Assembly-CSharp-Editor');
  assert.equal(ownerOf('Assets/Loose/X.cs', tree, g), 'Assembly-CSharp');
});
ok('diagnostics', () => {
  const out = '/w/unity/Assets/A.cs(1,2): error CS0103: nope\n/w/unity/Assets/A.cs(3,2): warning CS0168: unused\nAssets/B.cs(4,1): error CS1002: ; expected\n';
  assert.deepEqual(diagnostics(out, '/w/unity', false), ['unity/Assets/A.cs(1,2): error CS0103: nope', 'unity/Assets/B.cs(4,1): error CS1002: ; expected']);
  assert.equal(diagnostics(out, '/w/unity', true).length, 3);
  assert.equal(parseArgs(['--ref', 'origin/x', '--only', 'A,B']).only.length, 2);
});
ok('watch', () => {
  assert.equal(slug('refs/heads/claude/a-b'), 'claude_a-b');
  assert.deepEqual(todo([{ sha: '1' }, { sha: '2' }], { 1: {} }), [{ sha: '2' }]);
});
ok('protocol driver', () => {
  const t = 'x\n<<<<<<< ours\n  public const int Protocol = 146; // a\n=======\n  public const int Protocol = 147; // b\n>>>>>>> theirs\ny\n';
  assert.deepEqual(settle(t), { text: 'x\n  public const int Protocol = 147; // b\ny\n', left: 0 });
  assert.equal(settle('<<<<<<< o\na\n=======\nb\n>>>>>>> t\n').left, 1);
});
ok('reserve', () => {
  assert.equal(highest('gdd', '| ID |\n| GDD-D279 | amends GDD-D300 |\n| GDD-D12 | x |\n'), 279);
  assert.equal(highest('protocol', 'public const int Protocol = 145;          // bump'), 145);
});
console.log(`ucompile-check: ${n} checks passed`);
