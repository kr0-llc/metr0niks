// npm test: the sim tier's pure functions (tools/simtest/lib.mjs) and utest's tier flags. No dotnet, no Unity.
import assert from 'node:assert/strict';
import { hardEngine, parseExclude, failingFiles, nightlyClasses, propsXml, slotCount, slotFree } from '../../tools/simtest/lib.mjs';
import { parseArgs as simArgs, filterFor, parseTrx } from '../../tools/simtest/simtest.mjs';
import { parseArgs as utestArgs } from '../../tools/utest/utest.mjs';

let n = 0; const ok = (name, fn) => { fn(); n++; };

ok('hard engine markers', () => {
  assert.ok(hardEngine('using UnityEditor; class A {}'));
  assert.ok(hardEngine('var g = new GameObject("x");'));
  assert.ok(hardEngine('float a = Mathf.Abs(b);'));
  assert.ok(!hardEngine('using UnityEngine; class A { void F(){ Debug.Log("x"); } }'), 'a bare UnityEngine is tried: the shim covers Debug.Log');
  assert.ok(hardEngine('using UnityEngine; class A {}', true), 'shared sources may not touch UnityEngine at all');
  assert.ok(!hardEngine('// GameObject in a comment\nclass A {}'));
  assert.ok(!hardEngine('using Hardlight.Runtime; class A {}'), 'Runtime is tried: its engine-free files are shared');
});
ok('exclude list', () => {
  const m = parseExclude('# head\nunity/Assets/A.cs  # needs HlHud\n\nunity/Assets/B.cs\n');
  assert.equal(m.size, 2); assert.equal(m.get('unity/Assets/A.cs'), 'needs HlHud'); assert.equal(m.get('unity/Assets/B.cs'), '');
});
ok('failing files from dotnet build output', () => {
  const out = '/r/tests/sim/../../unity/Assets/Hardlight/Tests/X.cs(5,9): error CS0246: The type ... [/r/tests/sim/Hardlight.Tests.csproj]\n' +
    '/r/unity/Assets/Hardlight/Tests/Y.cs(1,1): error CS0103: nope\n/r/unity/Assets/Hardlight/Tests/Y.cs(2,1): error CS0103: again\n/r/unity/Assets/Z.cs(1,1): warning CS0168: w\n';
  assert.deepEqual(failingFiles(out, '/r'), ['unity/Assets/Hardlight/Tests/X.cs', 'unity/Assets/Hardlight/Tests/Y.cs']);
});
ok('nightly classes are class-level only', () => {
  const t = '[TestFixture, Category("Nightly")]\npublic class SlowTests { [Test] public void A(){} }\n[Category("Fast")] class FastTests {}\nclass M { [Test, Category("Nightly")] public void X(){} }\n// [Category("Nightly")] class Commented {}';
  assert.deepEqual(nightlyClasses(t), ['SlowTests']);
  assert.deepEqual(nightlyClasses('[Category("Nightly")]\n[Explicit]\ninternal sealed class Two {}'), ['Two']);
});
ok('props', () => assert.match(propsXml(['unity/Assets/A.cs']), /Include="\$\(MSBuildThisFileDirectory\)\.\.\/\.\.\/unity\/Assets\/A\.cs"/));
ok('machine-wide slots', () => {
  const env = process.env.SIMTEST_SLOTS; delete process.env.SIMTEST_SLOTS;
  assert.equal(slotCount(16), 5); assert.equal(slotCount(4), 2);
  process.env.SIMTEST_SLOTS = '3'; assert.equal(slotCount(16), 3); if (env === undefined) delete process.env.SIMTEST_SLOTS; else process.env.SIMTEST_SLOTS = env;
  assert.equal(slotFree('', () => true), true); assert.equal(slotFree('123', () => false), true); assert.equal(slotFree('123', () => true), false);
});
ok('simtest filters', () => {
  assert.equal(filterFor(simArgs([])), 'TestCategory!=Nightly');
  assert.equal(filterFor(simArgs(['--nightly'])), 'TestCategory=Nightly');
  assert.equal(filterFor(simArgs(['--all'])), '');
  assert.equal(filterFor(simArgs(['--class', 'Hardlight.Tests.FooTests,BarTests'])), '(FullyQualifiedName~.FooTests.|FullyQualifiedName~.BarTests.)');
});
ok('utest tier flags', () => {
  const o = utestArgs(['--final', '--nightly', '--with-sim']);
  assert.ok(o.final && o.nightly && o.withSim);
  assert.ok(!utestArgs(['--final']).withSim);
});
ok('trx results', () => {
  const x = '<TestDefinitions><UnitTest name="A" id="u1"><TestMethod className="N.FooTests" name="A" /></UnitTest><UnitTest name="B" id="u2"><TestMethod className="N.FooTests" name="B" /></UnitTest></TestDefinitions>' +
    '<Results><UnitTestResult testId="u1" testName="A" duration="00:00:01.5000000" outcome="Passed" />' +
    '<UnitTestResult testId="u2" testName="B" duration="00:01:00.0000000" outcome="Failed"><Output><ErrorInfo><Message>Expected: 1 &amp; 2</Message></ErrorInfo></Output></UnitTestResult></Results>';
  const t = parseTrx(x);
  assert.equal(t.pass, 1); assert.equal(t.fail, 1); assert.equal(t.classes['N.FooTests'], 61.5);
  assert.deepEqual(t.failures, [{ cls: 'N.FooTests', name: 'B', msg: 'Expected: 1 & 2' }]);
  assert.equal(filterFor(simArgs([]), ['N.FooTests']), '(FullyQualifiedName~N.FooTests.)&TestCategory!=Nightly');
});
console.log(`simtest-check: ${n} checks passed`);
