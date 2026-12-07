// npm test: the main-tip gate's pure parts (tools/maintip/gate.mjs): the BOARD section, the line, reading utest and simtest output.
import assert from 'node:assert/strict';
import { withGateLine, gateLine, readUtest, readSim, readCompile, START, END } from '../../tools/maintip/gate.mjs';

let n = 0; const ok = (name, fn) => { fn(); n++; };
const board = '# Metr0niks board\n\n## Goal\n\nx\n\n## In flight\n\ny\n';
ok('the section is created before In flight, newest first, capped', () => {
  let b = withGateLine(board, '- one');
  assert.ok(b.indexOf('## Main-tip gate') < b.indexOf('## In flight') && b.includes(`${START}\n- one\n${END}`));
  for (const l of ['- two', '- three']) b = withGateLine(b, l, 2);
  assert.ok(b.includes(`${START}\n- three\n- two\n${END}`) && !b.includes('- one') && b.split('## Main-tip gate').length === 2);
  assert.ok(b.endsWith('## In flight\n\ny\n'));
});
ok('utest output: pass, fail, void, wait, nothing picked', () => {
  const pass = 'run         Hardlight.Tests.A  [x]  ~1s\ncached pass Hardlight.Tests.B  [y]  (t)\nPASS Hardlight.Tests.A  3/3  1.0s\ntotal wall 80.0s (rsync 1.0s); 1 cached; PASS\n';
  assert.deepEqual(readUtest(pass, 0), { verdict: 'PASS', classes: 2, cached: 1, failed: [], note: '' });
  const fail = 'run         Hardlight.Tests.A  [x]  ~1s\nFAIL Hardlight.Tests.A  1 failed of 3\ntotal wall 80.0s (rsync 1.0s); 0 cached; FAIL\n';
  assert.deepEqual(readUtest(fail, 1).failed, ['A']); assert.equal(readUtest(fail, 1).verdict, 'FAIL');
  assert.equal(readUtest('shard 1 is void: its runner folder was rewritten during the run; run it again', 1).verdict, 'VOID');
  assert.equal(readUtest('shard 1 produced no results (exit -1, no runner folder free in 60 min)', 1).verdict, 'WAIT');
  assert.equal(readUtest('nothing selected for Unity (use --changed, --class, --final or --nightly)\n', 0).verdict, 'NONE');
  assert.equal(readUtest('cached pass Hardlight.Tests.B  [y]  (t)\nall selected classes cached pass\n', 0).verdict, 'PASS');
});
ok('sim output and the line', () => {
  assert.equal(readSim('sim tier: no .cs change under unity/ since abc; nothing to run', 0).verdict, 'none');
  const s = readSim('FAIL RelaySitesTests.Foo\n      msg\nsim tier FAIL: 1 passed, 1 failed', 1);
  assert.deepEqual(s, { verdict: 'FAIL', failed: ['RelaySitesTests'] });
  const line = gateLine({ when: '2026-12-01 23:00 UTC', tip: 'abcdef1234567', since: '0123456789ab', commits: 3, sim: s, unity: { verdict: 'PASS', classes: 12, cached: 4, failed: [] } });
  assert.equal(line, '- 2026-12-01 23:00 UTC `abcdef123` (3 commits since `012345678`): Unity PASS 12 classes (4 cached); sim FAIL, failed: RelaySitesTests');
});
{
  const bad = 'Hardlight.Sim:\n  unity/Assets/Hardlight/Sim/Raid.cs(8,9): error CS0116: A namespace cannot directly contain members\n\nucompile FAIL: working tree, 34 assemblies (1 failed), 3.0s; rsp from x\n';
  const r = readCompile(bad, 1);
  assert.equal(r.verdict, 'COMPILE FAIL'); assert.deepEqual(r.failed, ['Hardlight.Sim']); assert.match(r.note, /Raid\.cs\(8,9\): error CS0116/);
  assert.equal(readCompile('ucompile PASS: working tree\n', 0).verdict, 'PASS');
  assert.equal(readCompile('ucompile: no warm Unity Library', 2).verdict, 'PASS');
  assert.match(gateLine({ when: 'w', tip: 'abcdef1234567', since: '0123456789ab', commits: 1, sim: { verdict: 'PASS', failed: [] }, unity: r }), /Unity COMPILE FAIL, failed: Hardlight\.Sim, first: /);
}

console.log(`maintip-check: ${n} checks passed`);
