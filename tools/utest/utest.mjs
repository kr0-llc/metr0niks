#!/usr/bin/env node
// utest: pick the Unity test classes a change needs, skip the ones that already passed, run the rest in a few batchmode Editors.
import { fileURLToPath } from 'node:url';
import { dirname, join, resolve } from 'node:path';
import { mkdirSync, existsSync } from 'node:fs';
import { execFileSync } from 'node:child_process';
import { pickChanged, resolveClass, lpt, predictWall, median, filterArg, classPassed, DEFAULT_SECS, SHARD_OVERHEAD } from './lib/core.mjs';
import * as io from './lib/io.mjs';

const TOOL = dirname(fileURLToPath(import.meta.url));
const ROOT = resolve(TOOL, '../..');
const f1 = (n) => (+n).toFixed(1);

export function parseArgs(argv) {
  const o = { jobs: +process.env.UTEST_JOBS || 3, here: true, classes: [], dirs: [] };
  for (let i = 0; i < argv.length; i++) {
    const a = argv[i]; const next = () => argv[++i];
    if (a === '--changed') o.changed = true; else if (a === '--since') o.since = next();
    else if (a === '--class') o.classes.push(...next().split(',').filter(Boolean));
    else if (a === '--final') o.final = true; else if (a === '--playmode') o.playmode = true;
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

  const platform = o.playmode ? 'PlayMode' : 'EditMode';
  const all = io.discoverAll(ROOT);
  const tests = all.filter((t) => t.platform === platform);
  const picked = new Map(); // full -> reasons
  const add = (full, why) => { if (!picked.has(full)) picked.set(full, []); picked.get(full).push(why); };
  const unknown = [];
  for (const c of o.classes) {
    const hit = resolveClass(c, all);
    if (!hit.length) unknown.push(c);
    for (const t of hit) if (t.platform === platform) add(t.full, '--class'); else console.log(`note: ${t.full} is ${t.platform}; add/remove --playmode`);
  }
  if (unknown.length) { console.error(`unknown class: ${unknown.join(', ')}`); process.exit(2); }
  if (o.final) for (const t of tests) add(t.full, '--final');
  if (o.changed) {
    const ch = io.changedFiles(ROOT, o.since);
    console.log(`changed since ${ch.base.slice(0, 10)}: ${ch.cs.length} .cs file(s)`);
    if (ch.other.length) console.log(`warning: ${ch.other.length} non-.cs change(s) under unity/ (assets/shaders/scenes) are not mapped to tests; add --class for them`);
    for (const [full, why] of pickChanged(ch.cs, tests)) for (const w of why) add(full, w);
  }
  if (!picked.size) { console.log('nothing selected (use --changed, --class or --final)'); return; }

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
  for (const p of io.poolFolders()) if (p !== here) cand.push(p);
  let free = cand.filter((p) => !busy.has(p) && !io.isLocked(p));
  // Every runner busy (other agents' shards): wait for one instead of failing (UTEST_WAIT_MIN, default 30; 0 fails at once).
  const waitMin = process.env.UTEST_WAIT_MIN === undefined ? 30 : Number(process.env.UTEST_WAIT_MIN);
  if (!o.plan && toRun.length && cand.length && !free.length && waitMin > 0) {
    console.log(`all ${cand.length} runner folders busy; waiting up to ${waitMin} min for one`);
    const until = Date.now() + waitMin * 60000; const nap = new Int32Array(new SharedArrayBuffer(4));
    while (!free.length && Date.now() < until) {
      Atomics.wait(nap, 0, 0, 15000);
      const b2 = io.busyProjects(); free = cand.filter((p) => !b2.has(p) && !io.isLocked(p));
    }
    if (free.length) console.log(`runner free after ${f1((Date.now() - (until - waitMin * 60000)) / 1000)}s`);
  }
  const jobs = Math.min(o.jobs, o.plan && !free.length ? o.jobs : free.length, toRun.length);
  const items = toRun.map((n) => ({ name: n, secs: dur[n] ?? DEFAULT_SECS }));
  const shards = toRun.length ? lpt(items, Math.max(1, jobs)) : [];
  const serialWall = items.reduce((a, b) => a + b.secs, 0) + items.length * SHARD_OVERHEAD;
  console.log(`runners free: ${free.length}/${cand.length}${cand.length ? '' : ' (none; run --pool-init or open this checkout with a Library)'}  jobs ${shards.length}`);
  shards.forEach((s, i) => console.log(`shard ${i + 1}: ~${f1(s.secs + SHARD_OVERHEAD)}s  ${s.items.map((x) => x.name.split('.').pop()).join(', ')}`));
  console.log(`predicted wall ${f1(predictWall(shards))}s (serial one-run-per-class would be ~${f1(serialWall)}s); ${cached.length} cached`);
  if (o.plan) return;
  if (!toRun.length) { console.log('all selected classes cached pass'); return; }
  if (!shards.length || jobs < 1) { console.error('no free runner folder'); process.exit(3); }

  const start = new Date(); const stamp = start.toISOString().replace(/[:.]/g, '-');
  const bin = io.unityBin(ROOT); const style = process.env.UTEST_FILTER || 'plain';
  const locks = []; let rsyncSecs = 0;
  const jobsRun = shards.map((s, i) => ({ s, i, folder: free[i] }));
  for (const j of jobsRun) {
    const lock = io.tryLock(j.folder);
    if (!lock) { console.error(`folder got busy: ${j.folder}`); process.exit(3); }
    locks.push(lock);
    if (j.folder !== here) rsyncSecs += io.rsyncSources(here, j.folder);
  }
  const unlockAll = () => locks.forEach(io.unlock);
  process.on('SIGINT', () => { unlockAll(); process.exit(130); });
  const dir = join(io.cacheRoot(), 'runs', stamp); mkdirSync(dir, { recursive: true });
  const out = await Promise.all(jobsRun.map(async (j) => {
    const base = join(dir, `shard${j.i + 1}`);
    const r = await io.runShard({ bin, project: j.folder, platform, filter: filterArg(j.s.items.map((x) => x.name), style), xml: `${base}.xml`, log: `${base}.log` });
    return { ...j, ...r, xml: `${base}.xml`, log: `${base}.log`, res: io.readResults(`${base}.xml`) };
  }));
  unlockAll();

  let ok = true; const rec = [];
  for (const r of out) {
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
