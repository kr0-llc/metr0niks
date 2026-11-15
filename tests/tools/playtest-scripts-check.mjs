// The Ubuntu playtest scripts (tools/playtest/*.sh): they parse (bash -n), and preflight.sh names every budget key of preflight-budgets.json.
import { readFileSync } from 'node:fs';
import { spawnSync } from 'node:child_process';
let bad = 0;
const fail = (m) => { console.error('FAIL ' + m); bad++; };
for (const f of ['build', 'preflight', 'smoke']) {
  const p = `tools/playtest/${f}.sh`;
  const r = spawnSync('bash', ['-n', p], { encoding: 'utf8' });
  if (r.error) { console.log('skip bash -n (no bash)'); break; }
  if (r.status !== 0) fail(`${p} does not parse: ${r.stderr}`);
}
const pre = readFileSync('tools/playtest/preflight.sh', 'utf8');
const bsh = readFileSync('tools/playtest/build.sh', 'utf8');
for (const needle of ['unity_build', 'preflight.sh', '-hlBuildId "$buildId"', 'HL_EXPECT_BUILD="$buildId"', 'push "$pushDir"', 'unity_build MacOS']) if (!bsh.includes(needle)) fail(`build.sh lacks ${needle} (truncated?)`);
const fn = pre.split('\n').find((l) => l.startsWith('build_id()'))?.split('   #')[0];
if (!fn) fail('preflight.sh has no build_id()');
else {
  const r = spawnSync('bash', ['-c', `${fn}; build_id "0.1.0 2026-11-13.abc1234"`], { encoding: 'utf8' });
  if (r.stdout.trim() !== '2026-11-13.abc1234') fail(`build_id gave "${r.stdout.trim()}" for a "<version> <id>" build string`);
}
const budgets = JSON.parse(readFileSync('tools/playtest/preflight-budgets.json', 'utf8'));
for (const k of Object.keys(budgets).filter((k) => !k.startsWith('_'))) if (!pre.includes(k)) fail(`preflight.sh never mentions budget key ${k}`);
// An unrecorded (empty) Windows pin must not break preflight.sh: it reads and records only the Linux pin (the Windows one is preflight.ps1's).
{
  const text = readFileSync('tools/playtest/preflight-budgets.json', 'utf8');
  const empty = text.replace(/("windows": *")\d*/, '$1');
  const b = JSON.parse(empty);
  if (b.hash3600.windows !== '') fail('the Windows pin is not empty in the test copy');
  const re = new RegExp('("hash3600"[^}]*?"linux": *")\\d*');
  if (!re.test(empty)) fail('preflight.sh --record-hash regex cannot find the linux pin when the windows pin is empty');
  if (!/plat=linux/.test(pre) || !/hash3600\.\$plat/.test(pre)) fail('preflight.sh no longer reads its own platform pin');
  if (!/"windows": ""/.test(text) && !/"windows": "\d+"/.test(text)) fail('the windows pin is neither empty nor digits');
}
if (bad) process.exit(1);
console.log('playtest scripts ok');
