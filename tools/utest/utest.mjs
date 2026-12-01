#!/usr/bin/env node
// utest: pick the Unity test classes a change needs, skip the ones that already passed, run the rest in a few batchmode Editors.
import { fileURLToPath } from 'node:url';
import { dirname, join, resolve } from 'node:path';
import { mkdirSync, existsSync } from 'node:fs';
import { execFileSync } from 'node:child_process';
import { pickChanged, resolveClass, lpt, predictWall, median, filterArg, classPassed, DEFAULT_SECS, SHARD_OVERHEAD } from './lib/core.mjs';
import * as io from './lib/io.mjs';
import { tryReserve } from '../editors/reserve.mjs';
import { simTierFiles, nightlyClasses } from '../simtest/lib.mjs';
import { limits as capLimits } from '../editors/probe.mjs';

const TOOL = dirname(fileURLToPath(import.meta.url));
const ROOT = resolve(TOOL, '../..');
const f1 = (n) => (+n).toFixed(1);

export function parseArgs(argv) {
  const o = { jobs: +process.env.UTEST_JOBS || 2, here: true, classes: [], dirs: [] };
  for (let i = 0; i < argv.length; i++) {
    const a = argv[i]; const next = () => argv[++i];
    if (a === '--changed') o.changed = true; else if (a === '--since') o.since = next();
    else if (a === '--class') o.classes.push(...next().split(',').filter(Boolean));
    else if (a === '--final') o.final = true; else if (a === '--playmode') o.playmode = true;
    else if (a === '--nightly') o.nightly = true; else if (a === '--with-sim') o.withSim = true;
    else if (a === '--plan') o.plan = true; else if (a === '--no-cache') o.noCache = true;
    else if (a === '--jobs') o.jobs = +next(); else if (a === '--no-here') o.here = false; else if (a === '--here') o.here = true;
    else if (a === '--pool-init') o.poolInit = +next(); else if (a === '--seed') o.seed = next();
    else if (a === '--import-durations') o.importDur = true; else if (a === '--stats') o.stats = true;
    else if (a.startsWith('--')) throw new Error(`unknown flag ${a}`); else o.dirs.push(a);
  }
  return o;
}

function poolInit(o) {
  const t0 = Date.now();
  const seed = resolve(o.seed || join(ROOT, 'unity'));
  if (io.busyProjects().has(seed) || io.isLocked(seed)) throw new Error(`seed folder is busy (an Editor has it open): ${seed}`);
  if (!existsSync(join(seed, 'Library'))) throw new Error(`seed has no Library: ${seed}`);
  const [pre, suf] = io.poolPattern().split('<n>');
  for (let n = 1; n <= o.poolInit; n++) {
    const unity = join(`${pre}${n}${suf}`, 'unity');
    if (existsSync(join(unity, 'Library'))) { console.log(`run-${n}: Library exists, kept`); continue; }
    mkdirSync(unity, { recursive: true });
    const t = Date.now();
    execFileSync('cp', ['-a', join(seed, 'Library'), join(unity, 'Library')]);
    const sz = execFileSync('du', ['-sh', join(unity, 'Library')], { encoding: 'utf8' }).split('\t')[0];
    const r = io.rsyncSources(join(ROOT, 'unity'), unity);
    console.log(`run-${n}: ${unity}  Library ${sz}  copy+rsync ${f1((Date.now() - t) / 1000)}s (rsync ${f1(r)}s)`);
  }
  console.log(`pool-init done in ${f1((Date.now() - t0) / 1000)}s`);
}

function stats() {
  const runs = io.readRuns();
  if (!runs.length) return console.log('no runs yet');
  const walls = runs.map((r) => r.wall).filter((x) => x != null);
  let wall = 0, over = 0, cached = 0, picked = 0;
  for (const r of runs) { for (const s of r.shards || []) { wall += s.wall; over += s.wall - s.test; } cached += (r.cached || []).length; picked += (r.classes || []).length; }
  console.log(`runs ${runs.length}, median wall ${f1(median(walls) ?? 0)}s, overhead share ${wall ? Math.round((100 * over) / wall) : 0}% of shard time, cache hit rate ${picked ? Math.round((100 * cached) / picked) : 0}% (${cached}/${picked} classes)`);
}

export async function main(argv) {
  const o = parseArgs(argv);
  if (o.stats) return stats();
  if (o.importDur) {
    const dirs = o.dirs.length ? o.dirs : ['/tmp/claude-1000', join(io.HOME, 'Developer')];
    const r = io.importDurations(dirs, TOOL); console.log(`imported ${r.classes} classes from ${r.files} result files -> tools/utest/durations.json`); return;
  }
  if (o.poolInit) return poolInit(o);
  // A thread tests what it changed (2026-12-01): with no selector, utest runs --changed. The whole suite runs once per main tip
  // (the main-tip gate and the Stabilize run), so a thread's --final is for a slice set's last check only.
  if (!o.changed && !o.final && !o.nightly && !o.classes.length) { o.changed = true; console.log('no selector: running --changed (use --final only for a slice set\'s last check)'); }

  const platform = o.playmode ? 'PlayMode' : 'EditMode';
  const all = io.discoverAll(ROOT);
  // Test pyramid (CLAUDE.md, tests/sim/README.md): classes in the sim tier run under `npm run simtest` (plain dotnet, no Editor), and
  // [Category("Nightly")] classes run only with --nightly. --final and --changed leave both out; --class always runs what it names.
  const simFiles = new Set(simTierFiles(ROOT).files.map((f) => f.path));
  for (const t of all) { t.sim = simFiles.has(t.file); t.nightly = nightlyClasses(t.text).includes(t.short); }
  const tests = all.filter((t) => t.platform === platform);
  const tierOk = (t) => (!t.sim || o.withSim) && (!t.nightly || o.nightly);
  const leftSim = new Set(), leftNightly = new Set();
  const note = (t) => { if (t.sim && !o.withSim) leftSim.add(t.full); else if (t.nightly && !o.nightly) leftNightly.add(t.full); };
  const picked = new Map(); // full -> reasons
  const add = (full, why) => { if (!picked.has(full)) picked.set(full, []); picked.get(full).push(why); };
  const unknown = [];
  for (const c of o.classes) {
    const hit = resolveClass(c, all);
    if (!hit.length) unknown.push(c);
    for (const t of hit) if (t.platform === platform) add(t.full, '--class'); else console.log(`note: ${t.full} is ${t.platform}; add/remove --playmode`);
  }
  if (unknown.length) { console.error(`unknown class: ${unknown.join(', ')}`); process.exit(2); }
  // Golden and replay pins are .NET 8 values (sim tier); under the Editor's Mono they part after a few hundred ticks, so these
  // classes fail in Unity by design (2026-12-01: 11 minutes spent re-proving it). Say so before a run spends an Editor on them.
  const simNamed = [...picked.keys()].map((f) => all.find((t) => t.full === f)).filter((t) => t && t.sim);
  if (simNamed.length) console.log(`note: ${simNamed.map((t) => t.short).join(', ')} ${simNamed.length === 1 ? 'is' : 'are'} sim tier: \`npm run simtest -- --class …\` is the reference; golden and replay hashes are .NET 8 values and fail under Unity's Mono by design (never record a Mono hash)`);
  // A class whose every test is [Explicit] (measures, probes, sweeps) runs only by --class: a class filter runs its Explicit tests too.
  if (o.final) for (const t of tests) if (!t.explicitOnly) { if (tierOk(t)) add(t.full, '--final'); else note(t); }
  if (o.nightly) for (const t of tests) if (t.nightly && !t.explicitOnly && (!t.sim || o.withSim)) add(t.full, '--nightly');
  if (o.changed) {
    const ch = io.changedFiles(ROOT, o.since);
    console.log(`changed since ${ch.base.slice(0, 10)}: ${ch.cs.length} .cs file(s)`);
    if (ch.other.length) console.log(`warning: ${ch.other.length} non-.cs change(s) under unity/ (assets/shaders/scenes) are not mapped to tests; add --class for them`);
    for (const [full, why] of pickChanged(ch.cs, tests.filter((t) => !t.explicitOnly))) {
      const t = tests.find((x) => x.full === full);
      if (t && !tierOk(t)) { note(t); continue; }
      for (const w of why) add(full, w);
    }
  }
  if (leftSim.size) console.log(`sim tier: ${leftSim.size} class(es) left to \`npm run simtest\` (plain dotnet, no Editor; --with-sim runs them here too)`);
  if (leftNightly.size) console.log(`nightly tier: ${leftNightly.size} class(es) left out (${[...leftNightly].map((f) => f.split('.').pop()).join(', ')}; --nightly runs them)`);
  if (!picked.size) { console.log('nothing selected for Unity (use --changed, --class, --final or --nightly)'); return; }

  const dur = io.loadDurations(TOOL);
  const key = io.liveCacheKey(ROOT);
  const fulls = [...picked.keys()].sort();
  const cached = [], toRun = [];
  for (const full of fulls) {
    const hit = !o.noCache && io.cachedPass(key, full);
    (hit ? cached : toRun).push(full);
    console.log(`${hit ? 'cached pass' : 'run        '} ${full}  [${[...new Set(picked.get(full))].slice(0, 3).join('; ')}]${hit ? `  (${hit.time})` : `  ~${f1(dur[full] ?? DEFAULT_SECS)}s`}`);
  }
  const collide = toRun.filter((f) => all.some((t) => t.full !== f && t.full.startsWith(f)));
  if (collide.length) console.log(`warning: filter prefix collides (extra tests may run): ${collide.join(', ')}; set UTEST_FILTER=anchored to anchor it`);

  // runner folders
  const busy = io.busyProjects();
  const here = join(ROOT, 'unity');
  const cand = [];
  if (o.here) { if (existsSync(join(here, 'Library'))) cand.push(here); else console.log('note: this checkout has no unity/Library; not used as a runner'); }
  for (const p of io.byAffinity(io.poolFolders(), ROOT)) if (p !== here) cand.push(p);
  const free = cand.filter((p) => !busy.has(p) && !io.isLocked(p));
  // Shards are a queue (2026-11-23): o.jobs shards always, each takes the next runner folder that frees up, so a run started
  // while other agents hold folders still splits its work. A shard waits up to UTEST_WAIT_MIN (default 60) for a folder.
  const waitMin = process.env.UTEST_WAIT_MIN === undefined ? 60 : Number(process.env.UTEST_WAIT_MIN);
  const jobs = Math.max(1, Math.min(o.jobs, capLimits().utestMax, Math.max(1, cand.length), toRun.length));
  const items = toRun.map((n) => ({ name: n, secs: dur[n] ?? DEFAULT_SECS }));
  // Shards stay short (UTEST_SHARD_MAX_S, default 1800 s predicted; under load they run about 2x): a long --final shard hit the sentinel's
  // hung limit at 150 min and lost its tail (2026-11-23). More shards than jobs queue; at most `jobs` run at once.
  const shardMax = Number(process.env.UTEST_SHARD_MAX_S) || 1800;
  const totalSecs = items.reduce((a, b) => a + b.secs, 0);
  const shards = toRun.length ? lpt(items, Math.min(toRun.length, Math.max(jobs, Math.ceil(totalSecs / shardMax)))) : [];
  const serialWall = items.reduce((a, b) => a + b.secs, 0) + items.length * SHARD_OVERHEAD;
  console.log(`runners free now: ${free.length}/${cand.length}${cand.length ? '' : ' (none; run --pool-init or open this checkout with a Library)'}  shards ${shards.length}`);
  shards.forEach((s, i) => console.log(`shard ${i + 1}: ~${f1(s.secs + SHARD_OVERHEAD)}s  ${s.items.map((x) => x.name.split('.').pop()).join(', ')}`));
  console.log(`predicted wall ${f1(predictWall(shards) * Math.ceil(shards.length / jobs))}s (rough) with ${jobs} at a time, ${shards.length} shards (serial one-run-per-class would be ~${f1(serialWall)}s); ${cached.length} cached`);
  if (o.plan) return;
  if (!toRun.length) { console.log('all selected classes cached pass'); return; }
  if (!cand.length) { console.error('no runner folder'); process.exit(3); }

  const start = new Date(); const stamp = start.toISOString().replace(/[:.]/g, '-');
  const bin = io.unityBin(); const style = process.env.UTEST_FILTER || 'plain';
  const only = Object.fromEntries(all.filter((t) => t.only).map((t) => [t.full, t.only]));   // a class with both kinds runs only its non-Explicit tests (an all-Explicit class runs whole by --class)
  const locks = new Set(); let rsyncSecs = 0;
  // A run keeps every folder it locked until it ends (2026-12-01): its next shard reuses an idle one of its own before it looks
  // elsewhere, so other runs never sync their tree into a folder between two of our shards. `idle` holds our locked, unused folders.
  const idle = [];
  const unlockAll = () => { locks.forEach(io.unlock); locks.clear(); idle.length = 0; };
  process.on('SIGINT', () => { unlockAll(); process.exit(130); });
  process.on('SIGTERM', () => { unlockAll(); process.exit(143); });
  const sleep = (ms) => new Promise((r) => setTimeout(r, ms));
  async function acquire(i) {
    const until = Date.now() + waitMin * 60000; let said = '';
    for (;;) {
      // Machine-wide Editor cap (tools/editors/README.md, 2026-11-23): a shard starts only with a reservation (tools/editors/reserve.mjs):
      // fewer than HL_EDITOR_CAP Editors open or starting, fewer than UTEST_MAX_RUNNERS test runs, enough memory. The reservation is taken
      // under a machine-wide lock, so shards and agents checking at the same moment can no longer all start. Otherwise it waits.
      const b2 = io.busyProjects(); let gate = { ok: true };
      for (let k = 0; k < idle.length; k++) {
        const mine = idle[k]; if (b2.has(mine.folder)) continue;
        gate = await tryReserve(mine.folder, { utest: true, holder: process.pid, isPool: (q) => cand.includes(q) });
        if (gate.ok) { idle.splice(k, 1); return mine; }
        break;
      }
      if (gate.ok) for (const p of cand) {
        if (locks.has(join(dirname(p), '.utest.lock'))) continue;
        if (b2.has(p)) continue; const lock = io.tryLock(p); if (!lock) continue;
        gate = await tryReserve(p, { utest: true, holder: process.pid, isPool: (q) => cand.includes(q) });
        if (gate.ok) { locks.add(lock); return { folder: p, lock }; }
        io.unlock(lock); break;
      }
      if (Date.now() > until) return null;
      const why = gate.ok ? 'a free runner folder' : `an Editor slot (${gate.reason})`;
      if (said !== why) { console.log(`shard ${i + 1}: waiting for ${why}`); said = why; }
      await sleep(10000 + i * 1000);
    }
  }
  const dir = join(io.cacheRoot(), 'runs', stamp); mkdirSync(dir, { recursive: true });
  let active = 0; const waiters = [];
  const gate = async () => { if (active < jobs) { active++; return; } await new Promise((r) => waiters.push(r)); active++; };
  const ungate = () => { active--; const w = waiters.shift(); if (w) w(); };
  const out = await Promise.all(shards.map(async (s, i) => {
    const base = join(dir, `shard${i + 1}`);
    await gate();
    try {
    const got = await acquire(i);
    if (!got) return { s, i, folder: '(none)', wall: 0, code: -1, error: `no runner folder free in ${waitMin} min`, xml: `${base}.xml`, log: `${base}.log`, res: null };
    try {
      if (got.folder !== here) { rsyncSecs += io.rsyncSources(here, got.folder); io.setOwner(got.folder, ROOT); }
      console.log(`shard ${i + 1}: running in ${got.folder}`);
      const r = await io.runShard({ bin, project: got.folder, platform, filter: filterArg(s.items.map((x) => x.name), style, only), xml: `${base}.xml`, log: `${base}.log` });
      // Did anything rewrite the folder's sources while the Editor ran? Then these results are not this tree's: void, not a failure.
      const drift = got.folder !== here ? io.sourceDrift(here, got.folder) : [];
      if (drift.length) console.log(`shard ${i + 1}: VOID, ${drift.length} source file(s) in ${got.folder} no longer match this checkout after the run (another process wrote there): ${drift.slice(0, 5).join(', ')}`);
      return { s, i, folder: got.folder, ...r, xml: `${base}.xml`, log: `${base}.log`, res: drift.length ? null : io.readResults(`${base}.xml`), drift };
    } finally { idle.push(got); }
    } finally { ungate(); }
  }));
  unlockAll();

  let ok = true; const rec = [];
  for (const r of out) {
    if (r.drift?.length) { ok = false; console.log(`\nshard ${r.i + 1} is void: its runner folder was rewritten during the run; run it again (classes: ${r.s.items.map((x) => x.name.split('.').pop()).join(', ')})`); rec.push({ folder: r.folder, wall: r.wall, test: 0, void: true }); continue; }
    if (!r.res || !Object.keys(r.res.classes).length) { ok = false; console.log(`\nshard ${r.i + 1} produced no results (exit ${r.code}${r.error ? ', ' + r.error : ''}). Log tail:\n${io.tailLog(r.log)}`); rec.push({ folder: r.folder, wall: r.wall, test: 0 }); continue; }
    for (const s of r.s.items) {
      const c = r.res.classes[s.name];
      if (classPassed(c)) { io.storePass(key, s.name, c, ROOT); console.log(`PASS ${s.name}  ${c.passed}/${c.total}  ${f1(c.duration)}s`); }
      else { ok = false; console.log(`FAIL ${s.name}  ${c ? `${c.failed} failed of ${c.total}` : 'no results'}`); }
    }
    for (const f of r.res.failures.filter((f) => r.s.items.some((s) => s.name === f.cls))) console.log(`  - ${f.name}\n${f.message.split('\n').map((l) => '      ' + l).join('\n')}`);
    io.updateOverlay(r.res.classes);
    rec.push({ folder: r.folder, wall: r.wall, test: r.res.duration });
  }
  const end = new Date(); const wall = (end - start) / 1000;
  console.log('\nshard  folder                                  wall    test    overhead');
  rec.forEach((s, i) => console.log(`${String(i + 1).padEnd(6)} ${s.folder.slice(-38).padEnd(38)} ${f1(s.wall).padStart(6)}s ${f1(s.test).padStart(6)}s ${f1(s.wall - s.test).padStart(6)}s`));
  console.log(`total wall ${f1(wall)}s (rsync ${f1(rsyncSecs)}s); ${cached.length} cached; ${ok ? 'PASS' : 'FAIL'}`);
  io.appendRun({ start: start.toISOString(), end: end.toISOString(), wall, mode: platform, key, classes: fulls, cached, rsync: rsyncSecs, shards: rec, result: ok ? 'pass' : 'fail' });
  process.exit(ok ? 0 : 1);
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) main(process.argv.slice(2)).catch((e) => { console.error(e.message); process.exit(2); });
