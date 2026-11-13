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
const bsh = readFileSync('tools/playtest/build.sh', 'utf8');
for (const needle of ['unity_build', 'preflight.sh', '-hlBuildId "$buildId"', 'HL_EXPECT_BUILD="$buildId"', 'push "$winDir"']) if (!bsh.includes(needle)) fail(`build.sh lacks ${needle} (truncated?)`);
const budgets = JSON.parse(readFileSync('tools/playtest/preflight-budgets.json', 'utf8'));
const pre = readFileSync('tools/playtest/preflight.sh', 'utf8');
for (const k of Object.keys(budgets).filter((k) => !k.startsWith('_'))) if (!pre.includes(k)) fail(`preflight.sh never mentions budget key ${k}`);
if (bad) process.exit(1);
console.log('playtest scripts ok');
