#!/usr/bin/env node
// Main-tip gate (2026-12-01, kr0: "more testing on main"): after each push to main, one automatic scoped test run on the new tip,
// result recorded on BOARD.md. A systemd timer runs this every 5 minutes on kr0-linux (tools/maintip/README.md).
//
// Each run: fetch origin/main; if the tip is new and the commits since the last gated tip touch unity/, check the tip out in its own
// worktree (~/Developer/Metr0niks-tip), run the sim classes and the Unity classes those commits pick (simtest --changed, utest
// --changed --no-here --jobs 1: one runner, so threads keep the other two), then write one line in BOARD.md's "Main-tip gate" section
// and push it. Tips with no unity/ change are passed over without a line, so the gate's own BOARD commit never triggers it again.
// Many pushes in a row are gated together: the newest tip, scoped to everything since the last gated one.
// The whole suite stays with the Stabilize run; Nightly classes run only on demand.
import { execFileSync, spawnSync } from 'node:child_process';
import fs from 'node:fs'; import os from 'node:os'; import path from 'node:path';
import { fileURLToPath } from 'node:url';

const HOME = os.homedir();
const REPO = process.env.MAINTIP_REPO || path.join(HOME, 'Developer/Metr0niks');
const TIP = process.env.MAINTIP_DIR || path.join(HOME, 'Developer/Metr0niks-tip');
const DATA = process.env.MAINTIP_DATA || path.join(HOME, '.local/share/metr0niks-maintip');
const KEEP = 6;                          // lines kept in the BOARD section
export const START = '<!-- maintip:start -->', END = '<!-- maintip:end -->';

const git = (cwd, ...a) => execFileSync('git', ['-C', cwd, ...a], { encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'], timeout: 300000 }).trim();
const log = (s) => console.log(`${new Date().toISOString()} ${s}`);
const short = (sha) => sha.slice(0, 9);

// Pure: the BOARD text with `line` added as the newest entry of the gate section (created before "## In flight" if missing).
export function withGateLine(board, line, keep = KEEP) {
  const head = '## Main-tip gate\n\nOne scoped test run per new main tip that changes `unity/` (tools/maintip/README.md): the sim and Unity classes the new commits pick. Newest first. The whole suite is the Stabilize run.\n\n';
  let s = board.indexOf(START), e = board.indexOf(END);
  if (s < 0 || e < s) {
    const at = board.indexOf('## In flight');
    const block = `${head}${START}\n${END}\n\n`;
    board = at < 0 ? `${board.trimEnd()}\n\n${block}` : board.slice(0, at) + block + board.slice(at);
    s = board.indexOf(START); e = board.indexOf(END);
  }
  const old = board.slice(s + START.length, e).split('\n').filter((l) => l.startsWith('- '));
  return board.slice(0, s + START.length) + '\n' + [line, ...old].slice(0, keep).join('\n') + '\n' + board.slice(e);
}

// Pure: one BOARD line from the two runs' outputs.
export function gateLine({ when, tip, since, commits, sim, unity }) {
  const parts = [];
  parts.push(`Unity ${unity.verdict}${unity.classes != null ? ` ${unity.classes} classes` : ''}${unity.cached ? ` (${unity.cached} cached)` : ''}${unity.failed.length ? `, failed: ${unity.failed.slice(0, 8).join(', ')}${unity.failed.length > 8 ? ` and ${unity.failed.length - 8} more` : ''}` : ''}${unity.note ? `, ${unity.note}` : ''}`);
  parts.push(`sim ${sim.verdict}${sim.failed.length ? `, failed: ${sim.failed.slice(0, 6).join(', ')}` : ''}`);
  return `- ${when} \`${short(tip)}\` (${commits} commit${commits === 1 ? '' : 's'} since \`${short(since)}\`): ${parts.join('; ')}`;
}

// Pure: read utest's output. verdict PASS, FAIL, VOID (a runner folder was rewritten), NONE (nothing picked), WAIT (no runner came free).
export function readUtest(out, code) {
  const failed = [...new Set([...out.matchAll(/^FAIL (\S+)/gm)].map((m) => m[1].split('.').pop()))];
  const total = out.match(/^total wall [\d.]+s .*?; (\d+) cached/m);
  const picks = out.split('\n').filter((l) => /^(run        |cached pass) /.test(l)).length;
  if (/^nothing selected|^all selected classes cached pass/m.test(out) && code === 0) return { verdict: picks ? 'PASS' : 'NONE', classes: picks || null, cached: picks || 0, failed: [] };
  const voided = /is void: its runner folder was rewritten/.test(out);
  const waited = /no runner folder free in/.test(out);
  return { verdict: code === 0 ? 'PASS' : voided ? 'VOID' : waited && !failed.length ? 'WAIT' : 'FAIL', classes: picks || null, cached: total ? +total[1] : 0, failed, note: code !== 0 && !failed.length && !voided && !waited ? `exit ${code}, see the gate log` : '' };
}
// Pure: read ucompile's output. COMPILE FAIL names the assemblies that failed; anything else (PASS, no warm Library) lets utest run.
export function readCompile(out, code) {
  const m = out.match(/^ucompile FAIL: .*$/m);
  if (code !== 1 || !m) return { verdict: 'PASS', failed: [] };
  const failed = [...out.matchAll(/^(\S+):\n  unity\//gm)].map((x) => x[1]);
  const first = (out.match(/^  (unity\/\S+: error CS\d+)/m) || [])[1];
  return { verdict: 'COMPILE FAIL', classes: null, cached: 0, failed, note: first ? `first: ${first}` : '' };
}
export function readSim(out, code) {
  if (/nothing to run/.test(out)) return { verdict: 'none', failed: [] };
  if (/^pre-push: no dotnet|dotnet not found/m.test(out)) return { verdict: 'skipped (no dotnet)', failed: [] };
  const failed = [...new Set([...out.matchAll(/^FAIL (\S+?)\./gm)].map((m) => m[1]))];
  return { verdict: code === 0 ? 'PASS' : 'FAIL', failed };
}

function lock() {
  fs.mkdirSync(DATA, { recursive: true });
  const f = path.join(DATA, 'gate.lock');
  try { const pid = +fs.readFileSync(f, 'utf8'); if (pid) { try { process.kill(pid, 0); return null; } catch {} } } catch {}
  fs.writeFileSync(f, String(process.pid)); return f;
}
const readState = () => { try { return JSON.parse(fs.readFileSync(path.join(DATA, 'state.json'), 'utf8')); } catch { return {}; } };
const writeState = (s) => fs.writeFileSync(path.join(DATA, 'state.json'), JSON.stringify(s, null, 1));

function run(cmd, args, logFile) {
  const env = { ...process.env, PATH: `${path.join(HOME, '.dotnet')}:${process.env.PATH}` }; delete env.METR0NIKS_AUDIO;
  const r = spawnSync(cmd, args, { cwd: TIP, env, encoding: 'utf8', maxBuffer: 1 << 28 });
  const out = (r.stdout || '') + (r.stderr || '');
  fs.appendFileSync(logFile, `\n$ ${cmd} ${args.join(' ')}\n${out}\nexit ${r.status}\n`);
  return { out, code: r.status ?? -1 };
}

function recordOnBoard(line) {
  for (let i = 0; i < 4; i++) {
    git(TIP, 'fetch', '-q', 'origin', 'main');
    git(TIP, 'checkout', '-q', '--detach', '--force', 'origin/main');
    const p = path.join(TIP, 'BOARD.md');
    fs.writeFileSync(p, withGateLine(fs.readFileSync(p, 'utf8'), line));
    const chk = spawnSync('node', ['tests/tools/boards-check.mjs'], { cwd: TIP, encoding: 'utf8' });
    if (chk.status !== 0) { log(`boards-check refused the line, not pushed:\n${chk.stdout}${chk.stderr}`); git(TIP, 'checkout', '-q', '--', 'BOARD.md'); return false; }
    git(TIP, 'commit', '-q', '-m', `BOARD: main-tip gate ${line.match(/`([0-9a-f]+)`/)[1]} ${line.includes('Unity PASS') && !line.includes('sim FAIL') ? 'pass' : 'needs a look'}`, '--', 'BOARD.md');
    try { git(TIP, 'push', '-q', '--no-verify', 'origin', 'HEAD:main'); return true; }   // BOARD.md only; boards-check ran above
    catch (e) { log(`push rejected (${String(e.stderr || e.message).split('\n')[0]}), retrying`); }
  }
  return false;
}

export function main(argv = []) {
  const dry = argv.includes('--dry');
  const l = lock(); if (!l) { log('another gate run is going'); return; }
  try {
    git(REPO, 'fetch', '-q', 'origin', 'main');
    const tip = git(REPO, 'rev-parse', 'origin/main');
    const st = readState();
    if (!st.last) { st.last = tip; writeState(st); log(`first run: gating starts after ${short(tip)}`); return; }
    if (st.last === tip) return;
    let since = st.last;
    try { git(REPO, 'merge-base', '--is-ancestor', since, tip); } catch { since = git(REPO, 'merge-base', since, tip); }
    const changed = git(REPO, 'diff', '--name-only', since, tip, '--', 'unity').split('\n').filter(Boolean);
    if (!changed.length) { st.last = tip; writeState(st); log(`${short(tip)}: no unity/ change since ${short(since)}, nothing to gate`); return; }
    const commits = +git(REPO, 'rev-list', '--count', `${since}..${tip}`);
    log(`${short(tip)}: ${commits} commit(s), ${changed.length} unity/ file(s) since ${short(since)}`);
    if (dry) return;
    if (!fs.existsSync(path.join(TIP, '.git'))) git(REPO, 'worktree', 'add', '-q', '--detach', TIP, tip);
    git(TIP, 'checkout', '-q', '--detach', '--force', tip); git(TIP, 'clean', '-fdq', '--', 'unity');
    const logFile = path.join(DATA, 'runs', `${new Date().toISOString().replace(/[:.]/g, '-')}-${short(tip)}.log`);
    fs.mkdirSync(path.dirname(logFile), { recursive: true });
    const t0 = Date.now();
    const s = run('node', ['tools/simtest/simtest.mjs', '--changed', '--since', since], logFile);
    // A compile check outside Unity first (tools/ucompile, about 20 s): a tip that does not compile never takes a Unity runner.
    const c = run('node', ['tools/ucompile/ucompile.mjs'], logFile);
    const compile = readCompile(c.out, c.code);
    const u = compile.verdict === 'COMPILE FAIL' ? null : run('nice', ['-n', '5', 'node', 'tools/utest/utest.mjs', '--changed', '--since', since, '--no-here', '--jobs', '1'], logFile);
    const unity = u ? readUtest(u.out, u.code) : compile, sim = readSim(s.out, s.code);
    const line = gateLine({ when: new Date().toISOString().slice(0, 16).replace('T', ' ') + ' UTC', tip, since, commits, sim, unity }) + ` (${Math.round((Date.now() - t0) / 60000)} min)`;
    log(line);
    if (unity.verdict === 'WAIT' || unity.verdict === 'VOID') { log('not recorded: the run will be tried again next tick'); return; }
    st.last = tip; st.history = [{ tip, since, at: new Date().toISOString(), unity: unity.verdict, sim: sim.verdict, log: logFile }, ...(st.history || [])].slice(0, 50); writeState(st);
    if (!recordOnBoard(line)) log('BOARD line not pushed; it is in the gate log and state.json');
  } finally { try { fs.unlinkSync(l); } catch {} }
}

if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  try { main(process.argv.slice(2)); } catch (e) { log(`gate error: ${e.message}`); process.exit(1); }
}
