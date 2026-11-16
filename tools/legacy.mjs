// Switch the legacy code (unity/Assets/Legacy: the voxel game, Net PoC, Art Boards, the old labs) on or off.
// Every Legacy assembly carries the define constraint METR0NIKS_LEGACY, so with the symbol unset (the default) none of it
// compiles, none of its tests run and none of it can reach a build. This script sets or clears the symbol in Player Settings
// (Standalone) through the open Editor, waits for the recompile, and for `test` runs the legacy EditMode suites and then
// switches the symbol off again, so the default state is restored even if a suite fails.
//
//   node tools/legacy.mjs status | on | off | test [--keep-on]
//   node tools/legacy.mjs labs status | on | off
//
// `labs` does the same for the five old labs (Metro Lab, Voxel2, FrameMech, ProtofactorMech, CircuitForms), gated by the
// define METR0NIKS_LABS (TDD-D34). Turn it on to open a lab scene or run a lab's tests, off again to keep reloads fast.
//
// Needs the Unity CLI (`unity`, or UNITY_CLI) and an open Editor on this project (UNITY_PROJECT_PATH, default ./unity).
import { execFileSync } from 'node:child_process';
import { existsSync } from 'node:fs';
import { resolve } from 'node:path';

const LEGACY = 'METR0NIKS_LEGACY';
const LABS = 'METR0NIKS_LABS';
const project = process.env.UNITY_PROJECT_PATH || resolve('unity');
const home = process.env.LOCALAPPDATA ? `${process.env.LOCALAPPDATA}/Unity/bin/unity.exe` : '';
const cli = process.env.UNITY_CLI || (home && existsSync(home) ? home : 'unity');
const env = { ...process.env, UNITY_PROJECT_PATH: project };

// The assemblies that hold the legacy tests (the Hardlight, Core and Gen suites are the default run, not this one).
const LEGACY_TEST_ASSEMBLIES = [
  'Metr0niks.Sim.Tests', 'Metr0niks.Micro.Tests', 'Metr0niks.ArtBoards.Tests',
  'NetPoc.Tests', 'Metr0niks.CityLab.Tests', 'Metr0niks.RaidLab.Tests', 'InkPoc.Tests',
];

const run = (args) => execFileSync(cli, ['command', ...args], { env, encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'], maxBuffer: 64 << 20 });
const sleepSync = (ms) => Atomics.wait(new Int32Array(new SharedArrayBuffer(4)), 0, 0, ms);
const sleep = (ms) => new Promise((r) => setTimeout(r, ms));
// The Editor drops the connection during a domain reload ("Network error"); short calls retry through it.
const unity = (...args) => {
  for (let i = 0; ; i++) {
    try { return run(args); }
    catch (e) { if (i >= 40 || !/Network error|not connected|No Unity|No Pipeline instance|ECONN/i.test(String(e.stderr || e.stdout || e.message))) throw e; sleepSync(3000); }
  }
};
const evalCs = (code) => {
  const out = unity('eval', '--code', code, '--timeout', '60', '--result-only');
  try { const j = JSON.parse(out); return String(j.result ?? j.output ?? ''); } catch { return out; }
};

async function waitIdle(label) {
  // Poll until a domain reload is over: the CLI errors while the Editor reloads, so errors just mean "not yet".
  for (let i = 0; i < 240; i++) {
    await sleep(2000);
    try {
      const s = unity('script', 'recompile_status', '--result-only');
      if (/"(idle|completed|up_to_date)"/.test(s)) { if (/"failed":\s*true/.test(s)) console.error('compile errors: ' + s.slice(0, 600)); return; }
    } catch { /* reloading */ }
  }
  throw new Error(`timed out waiting for the Editor after ${label}`);
}

const read = () => evalCs('return UnityEditor.PlayerSettings.GetScriptingDefineSymbols(UnityEditor.Build.NamedBuildTarget.Standalone);');

async function setSymbol(SYMBOL, on) {
  const code = `var t = UnityEditor.Build.NamedBuildTarget.Standalone;
var list = new System.Collections.Generic.List<string>(UnityEditor.PlayerSettings.GetScriptingDefineSymbols(t).Split(new[]{';'}, System.StringSplitOptions.RemoveEmptyEntries));
list.Remove("${SYMBOL}"); if (${on ? 'true' : 'false'}) list.Add("${SYMBOL}");
UnityEditor.PlayerSettings.SetScriptingDefineSymbols(t, string.Join(";", list)); return list.Count;`;
  evalCs(code);
  try { unity('script', 'recompile'); } catch { /* may drop while reloading */ }
  await waitIdle(`switching ${SYMBOL} ${on ? 'on' : 'off'}`);
  console.log(`${SYMBOL} ${on ? 'ON' : 'off'}: define symbols now "${read().replace(/\s+/g, ' ').trim().slice(0, 200)}"`);
}

const setLegacy = (on) => setSymbol(LEGACY, on);
const [cmd = 'status', ...flags] = process.argv.slice(2);
if (cmd === 'status') {
  console.log(read().trim());
} else if (cmd === 'on' || cmd === 'off') {
  await setLegacy(cmd === 'on');
} else if (cmd === 'labs') {
  const sub = flags[0] || 'status';
  if (sub === 'status') console.log(`${LABS} ${read().split(/[;\s]+/).includes(LABS) ? 'ON' : 'off'}: ${read().trim()}`);
  else if (sub === 'on' || sub === 'off') await setSymbol(LABS, sub === 'on');
  else { console.error('usage: node tools/legacy.mjs labs status | on | off'); process.exit(2); }
} else if (cmd === 'test') {
  let failed = false;
  await setLegacy(true);
  try {
    for (const asm of LEGACY_TEST_ASSEMBLIES) {
      let sum = null, out = '';
      try {
        out = unity('test', 'run', '--mode', 'EditMode', '--filter', asm, '--filter_type', 'assembly', '--timeout', '1500', '--result-only');
        const j = JSON.parse(out); sum = j.Summary;
        for (const r of j.Results || []) if (r.Status !== 'Passed' && r.Status !== 'Skipped') console.error(`  ${r.FullName}: ${r.Status} ${(r.Message || '').slice(0, 200)}`);
      } catch (e) { console.error(String(e.stdout || e.stderr || e.message).slice(0, 400)); }
      if (!sum) { failed = true; console.log(`${asm}: no result`); continue; }
      console.log(`${asm}: ${sum.Passed}/${sum.Total} passed${sum.Failed ? `, ${sum.Failed} FAILED` : ''}`);
      if (sum.Failed || sum.Total === 0) failed = true;
    }
  } finally {
    if (!flags.includes('--keep-on')) await setLegacy(false);
  }
  if (failed) { console.error('legacy tests FAILED'); process.exit(1); }
  console.log('legacy tests ok');
} else {
  console.error('usage: node tools/legacy.mjs status | on | off | test [--keep-on] | labs status | on | off');
  process.exit(2);
}
