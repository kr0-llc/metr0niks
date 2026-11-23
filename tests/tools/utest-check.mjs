// npm test: utest pure functions (discovery parsing, platform, type picker, LPT sharding, cache key). No Unity, no git.
import assert from 'node:assert/strict';
import { parseNamespace, testClasses, declaredTypes, platformFor, discover, pickChanged, lpt, predictWall, cacheKey, parseResults, filterArg, hasTests } from '../../tools/utest/lib/core.mjs';
import { parseArgs } from '../../tools/utest/utest.mjs';

let n = 0; const ok = (name, fn) => { fn(); n++; };

ok('block namespace', () => assert.equal(parseNamespace('using X;\nnamespace Hardlight.Tests\n{\n class A {}\n}'), 'Hardlight.Tests'));
ok('file-scoped namespace', () => assert.equal(parseNamespace('namespace Foo.Bar;\npublic class A {}'), 'Foo.Bar'));
ok('test classes by nearest class', () => {
  const t = 'namespace N;\nclass Helper { void X(){} }\n[TestFixture] class FooTests {\n [Test] public void A(){}\n [TestCase(1)] public void B(int x){}\n}\nclass Other { // [Test]\n}';
  assert.deepEqual(testClasses(t), ['FooTests']);
  assert.ok(hasTests(t)); assert.ok(!hasTests('class A { // [Test]\n }'));
});
ok('nested helper classes do not own tests', () => assert.deepEqual(testClasses('class Outer { [Test] void A(){ var s = "{"; } class Rig { } [Test] void B(){} }'), ['Outer']));
ok('explicit-only classes', () => {
  const t = 'class Probe {\n [Test, Explicit]\n public void Sweep(){}\n [Test]\n [Explicit("slow")]\n public void Trace(){}\n}\n[Explicit] class Measure { [Test] public void A(){} }\nclass Mixed { [Test, Explicit] public void S(){} [Test] public void A(){} }';
  assert.deepEqual(testClasses(t), ['Probe', 'Measure', 'Mixed']);
  assert.deepEqual(testClasses(t, { explicitOnly: true }), ['Probe', 'Measure']);  assert.deepEqual(testClasses(t, { liveMethods: true }), { Mixed: ['A'] });
  assert.equal(filterArg(['N.Mixed', 'N.B'], 'plain', { 'N.Mixed': ['A', 'C'] }), '^N\\.Mixed\\.A(\\(.*)?$;^N\\.Mixed\\.C(\\(.*)?$;N.B');
});
ok('declared types', () => assert.deepEqual(declaredTypes('public enum Mood {A} public struct Pt {} record Rec(int x); interface IThing {}'), ['Mood', 'Pt', 'Rec', 'IThing']));
ok('platform from asmdef', () => {
  const defs = { 'u/Assets/A/Tests': { includePlatforms: ['Editor'] }, 'u/Assets/B/Tests': { includePlatforms: [] } };
  const at = (d) => defs[d] || null;
  assert.equal(platformFor('u/Assets/A/Tests/Sub/X.cs', (d) => (d === 'u/Assets/A/Tests' ? defs[d] : null)), 'EditMode');
  assert.equal(platformFor('u/Assets/B/Tests/X.cs', at), 'PlayMode');
  assert.equal(platformFor('u/Assets/None/X.cs', at), 'PlayMode');
});
const files = [
  { path: 'unity/Assets/Hardlight/Tests/FooTests.cs', text: 'namespace Hardlight.Tests { class FooTests { [Test] void A(){ var x = new WidgetMaker(); } } }' },
  { path: 'unity/Assets/Hardlight/Tests/BarTests.cs', text: 'namespace Hardlight.Tests { class BarTests { [Test] void A(){ int Tests = 1; } } }' },
  { path: 'unity/Assets/Hardlight/Tests/NetCoreTests.cs', text: 'namespace Hardlight.Tests { class NetCoreTests { [Test] void A(){} } }' },
  { path: 'unity/Assets/Hardlight/Tests/HardlightGoldenHashTests.cs', text: 'namespace Hardlight.Tests { class HardlightGoldenHashTests { [Test] void A(){} } }' },
  { path: 'unity/Assets/Hardlight/Tests/HardlightCoopReplayTests.cs', text: 'namespace Hardlight.Tests { class HardlightCoopReplayTests { [Test] void A(){} } }' },
];
const tests = discover(files, () => ({ includePlatforms: ['Editor'] }));
ok('discover full names', () => { assert.equal(tests.length, 5); assert.equal(tests[0].full, 'Hardlight.Tests.FooTests'); assert.equal(tests[0].platform, 'EditMode'); });
ok('picker: test file, type reference, ignores common and short names, sim guard', () => {
  let p = pickChanged([{ path: 'unity/Assets/Hardlight/Runtime/WidgetMaker.cs', text: 'class WidgetMaker {} class Tests {} enum Ab {}' }], tests);
  assert.deepEqual([...p.keys()], ['Hardlight.Tests.FooTests']);
  p = pickChanged([{ path: 'unity/Assets/Hardlight/Tests/BarTests.cs', text: files[1].text }], tests);
  assert.deepEqual([...p.keys()], ['Hardlight.Tests.BarTests']);
  p = pickChanged([{ path: 'unity/Assets/Hardlight/Sim/Rules.cs', text: 'class Rules {}' }], tests);
  assert.deepEqual([...p.keys()].sort(), ['Hardlight.Tests.HardlightCoopReplayTests', 'Hardlight.Tests.HardlightGoldenHashTests', 'Hardlight.Tests.NetCoreTests']);
  p = pickChanged([{ path: 'unity/Assets/Core/Det.cs', text: null }], tests);
  assert.equal(p.size, 3);
});
ok('LPT sharding', () => {
  const s = lpt([{ name: 'a', secs: 500 }, { name: 'b', secs: 300 }, { name: 'c', secs: 200 }, { name: 'd', secs: 100 }, { name: 'e', secs: 100 }], 2);
  assert.deepEqual(s.map((x) => x.secs), [600, 600]);
  assert.equal(predictWall(s), 622);
  assert.equal(lpt([{ name: 'a', secs: 5 }], 4).length, 1);
});
ok('cache key follows unity inputs only', () => {
  const base = { trees: ['t1', 't2', 't3'], diffSha: 'd0', untracked: [] };
  const k = cacheKey(base);
  assert.equal(cacheKey({ ...base }), k); // docs-only commit: trees unchanged
  assert.notEqual(cacheKey({ ...base, trees: ['t9', 't2', 't3'] }), k);
  assert.notEqual(cacheKey({ ...base, diffSha: 'd1' }), k);
  assert.notEqual(cacheKey({ ...base, untracked: [{ path: 'a.cs', content: 'x' }] }), k);
});
ok('results parse', () => {
  const xml = '<test-run duration="3.5"><test-suite type="TestFixture" fullname="N.A" total="2" passed="1" failed="1" result="Failed" duration="2.0"><test-case classname="N.A" fullname="N.A.T1" result="Failed"><failure><message><![CDATA[boom\nl2\nl3\nl4]]></message></failure></test-case></test-suite></test-run>';
  const r = parseResults(xml);
  assert.equal(r.classes['N.A'].failed, 1); assert.equal(r.failures[0].message, 'boom\nl2\nl3'); assert.equal(r.duration, 3.5);
});
ok('filter and args', () => {
  assert.equal(filterArg(['A.B', 'C.D']), 'A.B;C.D');
  assert.equal(filterArg(['A.B'], 'anchored'), '^A\\.B\\.');
  const o = parseArgs(['--changed', '--since', 'HEAD~2', '--class', 'X,Y', '--jobs', '2', '--plan']);
  assert.deepEqual([o.changed, o.since, o.classes, o.jobs, o.plan], [true, 'HEAD~2', ['X', 'Y'], 2, true]);
});

console.log(`utest-check: ${n} checks passed`);
