#!/usr/bin/env node
// npm run simtest: the sim tier of the test pyramid. Builds Core, Gen, Sim and every engine-free EditMode test file as plain .NET
// (tests/sim) and runs them with `dotnet test`: no Unity Editor, no Editor slot, seconds to minutes. tests/sim/README.md.
import { fileURLToPath } from 'node:url';
import { dirname, join, resolve } from 'node:path';
import { writeFileSync, readFileSync, existsSync, appendFileSync, mkdirSync, rmSync, readdirSync, openSync, closeSync, unlinkSync } from 'node:fs';
import { cpus, homedir } from 'node:os';
import { spawnSync, spawn } from 'node:child_process';
import { simTierFiles, propsXml, failingFiles, EXCLUDE_FILE, NIGHTLY, nightlyClasses as nightlyClassesOf, slotCount, slotFree } from './lib.mjs';
import { testClasses, parseNamespace, lpt, pickChanged } from '../utest/lib/core.mjs';
import { changedFiles, discoverAll } from '../utest/lib/io.mjs';

const ROOT = resolve(dirname(fileURLToPath(import.meta.url)), '../..');
const SIM = join(ROOT, 'tests/sim');
const PROJ = join(SIM, 'Hardlight.Tests.csproj');
const TOOL = dirname(fileURLToPath(import.meta.url));
// Parallel shards (separate processes, so no shared statics): default all cores but one, at most 6 (env SIMTEST_JOBS, flag --jobs).
const defaultJobs = () => Math.max(1, Math.min(6, +process.env.SIMTEST_JOBS || cpus().length - 1));

export function parseArgs(argv) {
  const o = { classes: [], extra: [], jobs: defaultJobs() };
  for (let i = 0; i < argv.length; i++) {
    const a = argv[i];
    if (a === '--nightly') o.nightly = true; else if (a === '--all') o.all = true;
    else if (a === '--class') o.classes.push(...argv[++i].split(',').filter(Boolean));
    else if (a === '--list') o.list = true;
    else if (a === '--changed') o.changed = true; else if (a === '--since') o.since = argv[++i];
    else if (a === '--build-only') o.buildOnly = true; else if (a === '--jobs') o.jobs = Math.max(1, +argv[++i]);
    else if (a === '--') o.extra.push(...argv.slice(i + 1)), (i = argv.length);
    else throw new Error(`unknown flag ${a}`);
  }
  return o;
}

// The dotnet test filter: default every non-Nightly test; --nightly only Nightly; --all both; --class runs exactly the classes it names
// (Nightly or not), as utest's --class does.
export function filterFor(o, shard) {
  const parts = [];
  if (o.classes.length) parts.push('(' + o.classes.map((c) => `FullyQualifiedName~.${c.split('.').pop()}.`).join('|') + ')');
  if (shard) parts.push('(' + shard.map((c) => `FullyQualifiedName~${c}.`).join('|') + ')');
  if (o.nightly) parts.push(`TestCategory=${NIGHTLY}`); else if (!o.all && !o.classes.length) parts.push(`TestCategory!=${NIGHTLY}`);
  return parts.join('&');
}

function dotnet(args, quiet) {
  const r = spawnSync('dotnet', args, { cwd: SIM, encoding: 'utf8', stdio: quiet ? 'pipe' : 'inherit', maxBuffer: 1 << 28 });
  if (r.error) { console.error(`dotnet not found (${r.error.code}). Install the .NET 8 SDK: tests/sim/README.md`); process.exit(3); }
  return r;
}

function writeProps(files, shared) { writeFileSync(join(SIM, 'tier.g.props'), propsXml([...shared, ...files].map((f) => f.path))); }

function build() {
  const r = dotnet(['build', PROJ, '-nologo', '-v', 'q', '-clp:NoSummary;ErrorsOnly'], true);
  return { ok: r.status === 0, out: (r.stdout || '') + (r.stderr || '') };
}

export function main(argv) {
  const o = parseArgs(argv);
  let { files, shared, out } = simTierFiles(ROOT);
  if (o.list) {
    for (const f of files) for (const c of testClasses(f.text)) console.log(`${parseNamespace(f.text)}.${c}`);
    return;
  }
  // --changed (2026-12-01, the pre-push hook): only the sim classes a diff picks (utest's picker: the test file itself, a class naming a
  // changed type or member, the golden and replay guards for Sim/Net/Core), after a full tier build. No unity .cs change: nothing to do.
  if (o.changed) {
    const ch = changedFiles(ROOT, o.since);
    if (!ch.cs.length) { console.log(`sim tier: no .cs change under unity/ since ${ch.base.slice(0, 10)}; nothing to run`); return; }
    const simPaths = new Set(files.map((f) => f.path));
    const tests = discoverAll(ROOT).filter((t) => simPaths.has(t.file) && t.platform === 'EditMode' && !t.explicitOnly);
    const picked = [...pickChanged(ch.cs, tests).keys()].filter((full) => !nightlyOf(tests, full));
    console.log(`sim tier --changed since ${ch.base.slice(0, 10)}: ${ch.cs.length} .cs file(s), ${picked.length} sim class(es)${picked.length ? ': ' + picked.map((c) => c.split('.').pop()).join(', ') : ' (build check only)'}`);
    if (!picked.length) o.buildOnly = true; else o.classes = picked;
  }
  const t0 = Date.now();
  writeProps(files, shared);
  let b = build();
  // A test or shared file that does not compile outside Unity (it leans on the engine or an engine-only helper) is recorded in
  // exclude.txt and left to the Unity tier, then the build runs again. Commit the exclude.txt change with your work.
  for (let round = 0; !b.ok && round < 12; round++) {
    const bad = failingFiles(b.out, ROOT).filter((p) => files.some((f) => f.path === p) || shared.some((f) => f.path === p));
    if (!bad.length) break;
    appendFileSync(join(ROOT, EXCLUDE_FILE), bad.map((p) => `${p}  # does not build outside Unity (${new Date().toISOString().slice(0, 10)})\n`).join(''));
    console.log(`left to the Unity tier (recorded in ${EXCLUDE_FILE}): ${bad.join(', ')}`);
    ({ files, shared, out } = simTierFiles(ROOT)); writeProps(files, shared); b = build();
  }
  if (!b.ok) {
    const bad = failingFiles(b.out, ROOT);
    console.error(b.out.split('\n').filter((l) => / error /.test(l)).slice(0, 30).join('\n'));
    console.error(`\nsim tier build FAILED. ${bad.length ? `Files: ${bad.join(', ')}.` : ''} An error in Core, Gen or Sim is a real compile error: fix it.`);
    process.exit(1);
  }
  const nClasses = files.reduce((a, f) => a + testClasses(f.text).length, 0);
  console.log(`sim tier: ${files.length} files, ${nClasses} test classes built in ${((Date.now() - t0) / 1000).toFixed(1)}s + ${shared.length} shared engine-free sources (${out.length} test files left to Unity)`);
  if (o.buildOnly) return;
  const filter = filterFor(o);
  // Shards by class, balanced by past seconds (tools/simtest/durations.json, then the local overlay in tests/sim/.build).
  const dur = { ...readJson(join(TOOL, 'durations.json')), ...readJson(join(SIM, '.build/durations.json')) };
  const all = files.flatMap((f) => testClasses(f.text).map((c) => `${parseNamespace(f.text)}.${c}`));
  const pick = o.classes.length ? all.filter((c) => o.classes.some((x) => c.endsWith('.' + x.split('.').pop()))) : all;
  const jobs = Math.min(o.jobs, Math.max(1, pick.length));
  const res = join(SIM, '.build/results'); rmSync(res, { recursive: true, force: true }); mkdirSync(res, { recursive: true });
  const shards = jobs > 1 ? lpt(pick.map((n) => ({ name: n, secs: dur[n] ?? 5 })), jobs).map((s) => s.items.map((x) => x.name)) : [null];
  console.log(`running ${pick.length} classes in ${shards.length} process(es)  (filter: ${filter || 'all'})`);
  const SLOTS = slotCount(cpus().length); let waited = false;
  const run = (shard, i) => takeSlot(SLOTS, () => { if (!waited) { waited = true; console.log(`waiting for a free sim slot (${SLOTS} on this machine, env SIMTEST_SLOTS)`); } }).then((slot) => new Promise((done) => {
    const f = filterFor(o, shard);
    const args = ['test', PROJ, '--no-build', '-nologo', ...(f ? ['--filter', f] : []), '--results-directory', join(res, `shard${i + 1}`),
      '--logger', 'trx;LogFileName=r.trx', '--logger', 'console;verbosity=minimal', ...o.extra];
    const p = spawn('dotnet', args, { cwd: SIM, stdio: ['ignore', 'pipe', 'pipe'] });
    let out = ''; p.stdout.on('data', (d) => (out += d)); p.stderr.on('data', (d) => (out += d));
    p.on('exit', (code) => { slot.release(); done({ code, out, i }); });
  }));
  Promise.all(shards.map(run)).then((rs) => {
    let ok = true, pass = 0, fail = 0, skip = 0; const took = {};
    for (const r of rs) {
      const t = readTrx(join(res, `shard${r.i + 1}`, 'r.trx'));
      if (!t) { ok = false; console.log(`shard ${r.i + 1}: no results (exit ${r.code})\n${r.out.split('\n').slice(-20).join('\n')}`); continue; }
      pass += t.pass; fail += t.fail; skip += t.skip; Object.assign(took, t.classes);
      for (const x of t.failures) console.log(`FAIL ${x.cls.split('.').pop()}.${x.name}\n      ${x.msg.split('\n').slice(0, 4).join('\n      ')}`);
      if (r.code !== 0 && !t.fail) { ok = false; console.log(`shard ${r.i + 1}: exit ${r.code}\n${r.out.split('\n').slice(-15).join('\n')}`); }
    }
    if (fail) ok = false;
    if (Object.keys(took).length) writeFileSync(join(SIM, '.build/durations.json'), JSON.stringify({ ...readJson(join(SIM, '.build/durations.json')), ...took }, null, 0));
    console.log(`\nsim tier ${ok ? 'PASS' : 'FAIL'}: ${pass} passed, ${fail} failed, ${skip} skipped or explicit; ${((Date.now() - t0) / 1000).toFixed(1)}s wall, ${shards.length} process(es). trx: tests/sim/.build/results/`);
    process.exit(ok ? 0 : 1);
  });
}

// One machine-wide slot (tools/simtest/lib.mjs, slotCount): the first free slot file in ~/.cache/metr0niks-simtest/slots, taken by an
// exclusive create; a slot whose owner pid is dead is cleared and tried again.
function takeSlot(n, onWait) {
  const dir = join(process.env.SIMTEST_SLOT_DIR || join(homedir(), '.cache/metr0niks-simtest/slots')); mkdirSync(dir, { recursive: true });
  const alive = (pid) => { try { process.kill(pid, 0); return true; } catch (e) { return e.code === 'EPERM'; } };
  const tryAll = () => {
    for (let k = 0; k < n; k++) {
      const p = join(dir, `slot-${k}`);
      try { const fd = openSync(p, 'wx'); writeFileSync(fd, String(process.pid)); closeSync(fd); return { release: () => { try { unlinkSync(p); } catch {} } }; }
      catch { let t = ''; try { t = readFileSync(p, 'utf8'); } catch {} if (t && slotFree(t, alive)) { try { unlinkSync(p); } catch {} } }
    }
    return null;
  };
  return new Promise((res) => { const go = () => { const s = tryAll(); if (s) return res(s); onWait(); setTimeout(go, 2000); }; go(); });
}

function nightlyOf(tests, full) { const t = tests.find((x) => x.full === full); return !!t && nightlyClassesOf(t.text).includes(t.short); }
function readJson(p) { try { return JSON.parse(readFileSync(p, 'utf8')); } catch { return {}; } }

// A trx file -> counts, seconds per class and the failures (class, test, first message lines).
export function parseTrx(x) {
  const cls = {}; for (const m of x.matchAll(/<UnitTest [^>]*id="([^"]+)"[\s\S]*?<TestMethod [^>]*className="([^"]+)"/g)) cls[m[1]] = m[2];
  const out = { pass: 0, fail: 0, skip: 0, classes: {}, failures: [] };
  const unesc = (s) => s.replace(/&lt;/g, '<').replace(/&gt;/g, '>').replace(/&quot;/g, '"').replace(/&apos;/g, "'").replace(/&amp;/g, '&');
  for (const m of x.matchAll(/<UnitTestResult ([^>]*?)(\/>|>([\s\S]*?)<\/UnitTestResult>)/g)) {
    const a = (k) => (m[1].match(new RegExp(`\\b${k}="([^"]*)"`)) || [])[1];
    const c = cls[a('testId')] || '?'; const o = a('outcome');
    const [h, mi, se] = (a('duration') || '0:0:0').split(':'); out.classes[c] = +((out.classes[c] || 0) + h * 3600 + mi * 60 + +se).toFixed(2);
    if (o === 'Passed') out.pass++; else if (o === 'Failed') { out.fail++; out.failures.push({ cls: c, name: unesc(a('testName') || ''), msg: unesc(((m[3] || '').match(/<Message>([\s\S]*?)<\/Message>/) || [])[1] || '').trim() }); }
    else out.skip++;
  }
  return out;
}
function readTrx(p) { if (!existsSync(p)) return null; return parseTrx(readFileSync(p, 'utf8')); }

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  try { main(process.argv.slice(2)); } catch (e) { console.error(e.message); process.exit(2); }
}
