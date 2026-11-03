// npm run qa: the headless QA pass. Runs the EditMode runner through the Unity CLI (needs the Editor open on unity/),
// then checks the run files and reports against their schemas. See tools/qa/README.md.
//   npm run qa                      # all personas, seeds 4 to 6, levels 1 and 3
//   HLQA_SEEDS=4 HLQA_LEVELS=1 npm run qa
//   node tools/qa/qa.mjs --check    # only the schema check (no Editor)
import { spawnSync } from 'node:child_process';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
const UNITY_DIR = path.join(ROOT, 'unity');
const LOCK = path.join(ROOT, 'play.lock');
const check = () => spawnSync(process.execPath, [path.join(ROOT, 'tests/qa/qa-report-check.mjs')], { stdio: 'inherit' }).status === 0;

if (process.argv.includes('--check')) process.exit(check() ? 0 : 1);

const candidates = [process.env.UNITY_CLI, path.join(os.homedir(), 'AppData/Local/Unity/bin/unity.exe'), 'unity'].filter(Boolean);
const cli = candidates.find(c => c === 'unity' || fs.existsSync(c));
const env = { ...process.env, UNITY_PROJECT_PATH: process.env.UNITY_PROJECT_PATH || UNITY_DIR };
const unity = (...a) => spawnSync(cli, a, { cwd: UNITY_DIR, env, encoding: 'utf8', shell: cli === 'unity' });

let st = unity('status');
for (let i = 0; i < 12 && (st.error || !/\bready\b/.test(st.stdout || '')); i++) {   // a domain reload or a busy Editor reads as not ready for a moment
  Atomics.wait(new Int32Array(new SharedArrayBuffer(4)), 0, 0, 10000); st = unity('status');
}
if (st.error || !/\bready\b/.test(st.stdout || '')) {
  console.error('npm run qa needs the Unity Editor open on unity/ and ready. Open it with `unity open` (inside unity/), wait for `unity status` to say ready, then run again.');
  console.error((st.stdout || st.stderr || String(st.error || '')).trim());
  process.exit(2);
}

// The Editor is shared: take play.lock (contains "qa") only if absent; otherwise wait 30 s and look again.
let waited = 0;
while (fs.existsSync(LOCK)) {
  if (waited >= 30 * 60) { console.error(`play.lock is still held by ${fs.readFileSync(LOCK, 'utf8').trim()} after 30 minutes`); process.exit(3); }
  console.log(`play.lock held by ${fs.readFileSync(LOCK, 'utf8').trim()}; waiting 30 s`);
  Atomics.wait(new Int32Array(new SharedArrayBuffer(4)), 0, 0, 30000); waited += 30;
}
fs.writeFileSync(LOCK, 'qa', { flag: 'wx' });
let ok = false;
// The Editor is already running, so HLQA_* env vars reach it through a small config file.
const CFG = path.join(ROOT, 'tools/qa/.qa-config.json');
const nums = v => v ? v.split(',').map(x => parseInt(x, 10)).filter(Number.isFinite) : undefined;
fs.writeFileSync(CFG, JSON.stringify({ seeds: nums(process.env.HLQA_SEEDS), levels: nums(process.env.HLQA_LEVELS), outDir: process.env.HLQA_OUT, personas: process.env.HLQA_PERSONAS }));
try {
  const rc = unity('recompile', '--timeout', '600'); if (rc.stdout) process.stdout.write(rc.stdout);
  const t0 = Date.now();
  // A detached job: the client connection drops when the Editor reloads its domain, the job does not.
  const sub = unity('--json', 'command', 'test', 'run', '--mode', 'EditMode', '--filter', 'HardlightQA', '--detach');
  const id = (/"jobId":\s*"([0-9a-f]+)"/.exec(sub.stdout || '') || /([0-9a-f]{32})/.exec(sub.stdout || '') || [])[1];
  if (!id) { console.error('could not start the test job:', sub.stdout || sub.stderr); }
  else {
    let res = null;
    for (let i = 0; i < 40 && !res; i++) {
      const w = unity('--json', 'job', 'wait', id);
      try { const j = JSON.parse(w.stdout); if (j.data && j.data.state && j.data.state !== 'running' && j.data.state !== 'queued') res = j.data; } catch { /* Editor busy; ask again */ }
    }
    const sum = res && res.result && res.result.Summary;
    if (sum) {
      console.log(`QA runner: ${sum.Passed} passed, ${sum.Failed} failed of ${sum.Total}`);
      for (const r of res.result.Results || []) if (r.Status !== 'Passed') console.log(`  ${r.Status} ${r.FullName}: ${r.Message}`);
      ok = sum.Failed === 0 && sum.Total > 0;
    } else console.error('no test summary came back:', JSON.stringify(res).slice(0, 800));
  }
  console.log(`QA runner finished in ${((Date.now() - t0) / 1000).toFixed(0)} s`);
} finally { for (const f of [LOCK, CFG]) try { fs.unlinkSync(f); } catch { /* already gone */ } }
const schemaOk = check();
process.exit(ok && schemaOk ? 0 : 1);
