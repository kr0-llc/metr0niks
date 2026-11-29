#!/usr/bin/env node
// The gap agent: a goal-oriented coding agent for Metr0niks.
//
//   sense   read design/gdd.md (what the game does) and design/backlog.md (designed, not built),
//           scan the Unity code for evidence of each, and read who holds which files (BOARD.md claims,
//           other worktrees' branches)
//   decide  score every gap with priority_score() and pick the top one that is not blocked
//   act     write a brief and hand it to a builder (Claude Code headless, or none: stop and hand to the crew)
//   check   re-scan for the feature's probes, run its Unity EditMode tests headless (audio off), and loop
//           with the failures in the next brief until the goal is met or the iteration budget runs out
//
// Usage (repo root):
//   npm run gap                                   scan only: the gap table and the pick, nothing written to the game
//   npm run gap -- --build claude [--target <id>] [--max-iter 3] [--goal 1] [--verify unity|none] [--model sonnet]
//   npm run gap -- --avoid 'Hardlight/Sim,Hardlight/Gen'   treat these as held by another thread (prefixes under unity/Assets)
//   npm run gap -- --check-claims 'Runtime/HlInput.cs,Ui/X.cs'   who holds these files now (the architect's claim check)
//   npm run gap -- --build crew           write the brief, stop (exit 3) for a crew implementer; then:
//   npm run gap -- --resume <run dir>     check its work (probes, Unity tests) and loop: next brief (exit 3), done (0) or out of tries (1)
//   npm run gap -- --json                         the scan as JSON (for other agents)
// Every run writes tools/gap/runs/<stamp>/{gaps.json,gaps.md,run-log.md,brief-<n>.md}.
import { readFileSync, writeFileSync, mkdirSync, existsSync, rmSync } from 'node:fs';
import { spawnSync } from 'node:child_process';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { loadRequirements } from './lib/requirements.mjs';
import { indexCode, probe } from './lib/scan.mjs';
import { loadClaims, normalise, collides } from './lib/claims.mjs';
import { priority_score } from './lib/score.mjs';

const HERE = dirname(fileURLToPath(import.meta.url));
export const ROOT = resolve(HERE, '../..');

export function parseArgs(argv) {
  const a = { build: null, target: null, maxIter: 3, goal: 1, verify: 'unity', model: 'sonnet', json: false, worktrees: true, avoid: [], checkClaims: null, resume: null, out: null, root: ROOT };
  for (let i = 0; i < argv.length; i++) {
    const k = argv[i]; const v = () => argv[++i];
    if (k === '--build') a.build = v();
    else if (k === '--target') a.target = v();
    else if (k === '--max-iter') a.maxIter = +v();
    else if (k === '--goal') { const g = v(); a.goal = g === 'all' ? 1e9 : +g; }   // all: until every buildable gap is met
    else if (k === '--verify') a.verify = v();
    else if (k === '--model') a.model = v();
    else if (k === '--json') a.json = true;
    else if (k === '--no-worktrees') a.worktrees = false;
    else if (k === '--avoid') a.avoid.push(...v().split(',').map((x) => x.trim()).filter(Boolean));
    else if (k === '--check-claims') a.checkClaims = v().split(',').map((x) => x.trim()).filter(Boolean);
    else if (k === '--out') a.out = v();
    else if (k === '--resume') a.resume = v();
    else if (k === '--root') a.root = resolve(v());
    else throw new Error(`unknown option ${k}`);
  }
  return a;
}

// sense + decide: one full scan, every requirement with its status and score, gaps sorted best first.
export function scan(root, { worktrees = true, avoid = [] } = {}) {
  const curated = JSON.parse(readFileSync(join(HERE, 'probes.json'), 'utf8'));
  const reqs = loadRequirements(root);
  const files = indexCode(root);
  const claims = loadClaims(root, { worktrees });
  for (const a of avoid) claims.inFlight.set(normalise(a), 'held (--avoid)');   // a person said another thread holds it
  const rows = reqs.map((r) => ({ ...r, meta: curated[r.id] || {}, ...probe(r, files, curated[r.id]) }));
  const statusOf = (id) => rows.find((r) => r.id === id)?.status;
  for (const r of rows) {
    if (r.source === 'gdd') { r.score = 0; r.why = r.status === 'present' || r.guessed ? '' : 'GDD says it plays; the code shows no evidence'; continue; }
    const s = priority_score(r, { statusOf, ...claims });
    r.score = s.score; r.parts = s.parts; r.why = s.why;
  }
  const gaps = rows.filter((r) => r.source === 'backlog' && r.status !== 'present').sort((x, y) => y.score - x.score);
  const stale = rows.filter((r) => r.source === 'backlog' && r.status === 'present');
  const regressions = rows.filter((r) => r.source === 'gdd' && !r.guessed && r.status !== 'present');
  return { rows, gaps, stale, regressions, files: files.size, inFlight: claims.inFlight.size, claimed: claims.claimed.size };
}

export function renderTable(res) {
  const L = [];
  L.push(`Scanned ${res.files} C# files; ${res.claimed} paths claimed on BOARD.md, ${res.inFlight} changed on other branches.`, '');
  L.push('| # | Gap | Status | Score | Why |', '| --- | --- | --- | --- | --- |');
  res.gaps.forEach((g, i) => L.push(`| ${i + 1} | ${g.title} (\`${g.id}\`) | ${g.status}${g.guessed ? ' (guessed)' : ''} | ${g.score} | ${g.why} |`));
  if (res.stale.length) {
    L.push('', '**Backlog rows the code already has** (move them back into the GDD):');
    for (const s of res.stale) L.push(`- ${s.title}: ${s.evidence.map((e) => e.hits[0]).filter(Boolean).join(', ')}`);
  }
  if (res.regressions.length) {
    L.push('', '**GDD sections with no evidence in the code** (check the probe or the build):');
    for (const s of res.regressions) L.push(`- ${s.title} (${s.docRef})`);
  }
  return L.join('\n');
}

export function writeBrief(gap, iter, feedback) {
  const m = gap.meta;
  return [
    `# Build: ${gap.title}`,
    '',
    `You are the implementer for Metr0niks (Unity 6, C#). The gap agent picked this backlog item (${gap.docRef}, score ${gap.score}). Iteration ${iter}.`,
    '',
    `**Designed rule:** ${gap.rule}`,
    '',
    `**What to build:** ${m.brief || 'Build the designed rule in the smallest way that runs in the game, with an EditMode test.'}`,
    '',
    `**Files you may change (nothing else):** ${(m.touches || []).map((t) => `unity/Assets/${t}`).join(', ')}. New C# files need no .meta (Unity writes it).`,
    '',
    `**Done means:** every probe below finds its pattern, and the EditMode test filter \`${m.test || '(none)'}\` passes.`,
    ...gap.evidence.map((e) => `- ${e.hits.length ? 'met' : 'NOT MET'}: ${e.probe}`),
    '',
    'Rules: read CLAUDE.md first. Never touch Hardlight/Sim, Hardlight/Gen or Core. Use the existing code style (short comments that say why). Do not run Unity; the agent runs the tests after you.',
    ...(feedback ? ['', '## What failed last time', '', feedback] : []),
  ].join('\n');
}

function build(args, brief, log) {
  const r = spawnSync('claude', ['-p', brief, '--model', args.model, '--permission-mode', 'acceptEdits', '--allowedTools', 'Read,Grep,Glob,Edit,Write', '--output-format', 'text'],
    { cwd: args.root, encoding: 'utf8', timeout: 45 * 60 * 1000, maxBuffer: 32 << 20 });
  log(`Builder (claude -p, ${args.model}) exit ${r.status}. Its report:\n\n${(r.stdout || r.stderr || '').trim().slice(0, 4000)}`);
  return { ok: r.status === 0, noLogin: /Not logged in|\/login/.test(r.stdout + r.stderr) };
}

const UNITY = process.env.UNITY_CLI || 'unity';   // the Unity CLI; it reads the Editor version from the project

// Headless EditMode tests for one filter. Batchmode runs are muted by the game (no METR0NIKS_AUDIO), and the Editor
// quits when the run ends, so no Editor is left open.
export function unityTest(root, filter, outDir) {
  const xml = resolve(outDir, 'unity-tests.xml'); const logf = resolve(outDir, 'unity-tests.log');   // absolute: Unity reads relative paths from unity/
  if (existsSync(xml)) rmSync(xml);
  const env = { ...process.env }; delete env.METR0NIKS_AUDIO;
  const r = spawnSync(UNITY, ['test', join(root, 'unity'), '--mode', 'EditMode', '--filter', filter, '--output', xml, '--non-interactive', '--no-banner', '--quiet', '--', '-nographics', '-logFile', logf],
    { env, encoding: 'utf8', timeout: 90 * 60 * 1000 });
  if (!existsSync(xml)) {
    const tail = existsSync(logf) ? readFileSync(logf, 'utf8').split('\n').filter((l) => /error CS|Exception|Aborting/.test(l)).slice(0, 30).join('\n') : '';
    return { ok: false, summary: `no results (exit ${r.status}); compile errors or a held project`, detail: tail };
  }
  const x = readFileSync(xml, 'utf8');
  const run = x.match(/<test-run[^>]*>/)?.[0] || '';
  const n = (k) => +(run.match(new RegExp(`${k}="(\\d+)"`))?.[1] || 0);
  const fails = [...x.matchAll(/<test-case[^>]*name="([^"]+)"[^>]*result="Failed"[\s\S]*?<message><!\[CDATA\[([\s\S]*?)\]\]>/g)].map((m) => `- ${m[1]}: ${m[2].trim().split('\n')[0]}`);
  const ok = n('total') > 0 && n('failed') === 0;
  return { ok, summary: `${n('total')} tests: ${n('passed')} passed, ${n('failed')} failed, ${n('skipped')} skipped`, detail: fails.join('\n') };
}

// The crew's claim check: before a plan claims files, say who already holds each one (live branches, then BOARD.md).
export function checkClaims(root, paths, { worktrees = true } = {}) {
  const { claimed, inFlight } = loadClaims(root, { worktrees });
  return paths.map((p) => {
    const flight = [...inFlight].filter(([h]) => collides(p, h)).map(([h, br]) => `${h} on ${br}`);
    const board = [...claimed].filter((h) => collides(p, h));
    return { path: normalise(p), free: !flight.length, inFlight: flight, board };
  });
}

export async function main(argv = process.argv.slice(2)) {
  const args = parseArgs(argv);
  if (args.checkClaims) {
    const r = checkClaims(args.root, args.checkClaims, args);
    for (const c of r) console.log(`${c.free ? 'free' : 'HELD'}  ${c.path}${c.inFlight.length ? `  in flight: ${c.inFlight.join(', ')}` : ''}${c.board.length ? `  (BOARD.md claims: ${c.board.join(', ')})` : ''}`);
    return r.every((c) => c.free) ? 0 : 1;
  }
  const stamp = new Date().toISOString().replace(/[:.]/g, '-').slice(0, 19);
  const out = args.resume ? resolve(args.resume) : args.out || join(HERE, 'runs', stamp);
  mkdirSync(out, { recursive: true });
  const logPath = join(out, 'run-log.md'); const statePath = join(out, 'state.json');
  const logLines = args.resume && existsSync(logPath) ? [readFileSync(logPath, 'utf8').trimEnd(), ''] : [`# Gap agent run ${stamp}`, ''];
  const log = (s) => { logLines.push(s, ''); if (!args.json) console.log(s + '\n'); };
  const save = (state) => { writeFileSync(logPath, logLines.join('\n')); if (state) writeFileSync(statePath, JSON.stringify(state, null, 2)); };

  // A resumed run carries its options from state.json (the builder was a person or a crew subagent in between).
  let st = args.resume ? JSON.parse(readFileSync(statePath, 'utf8')) : null;
  if (st) Object.assign(args, st.args, { resume: args.resume });
  let res = scan(args.root, args);
  if (!st) {
    writeFileSync(join(out, 'gaps.json'), JSON.stringify(res.rows.map(({ meta, ...r }) => r), null, 2));
    writeFileSync(join(out, 'gaps.md'), renderTable(res));
    if (args.json) { console.log(JSON.stringify({ gaps: res.gaps.map(({ meta, ...g }) => g), stale: res.stale.map((s) => s.id), regressions: res.regressions.map((s) => s.id) }, null, 2)); return 0; }
    log(`## Scan 0\n\n${renderTable(res)}`);
    if (!args.build) { log(`Top gap: **${res.gaps[0]?.title}**. Run with \`--build claude\` or \`--build crew\` to build it.`); save(); return 0; }
    const { root, ...keep } = args;
    st = { args: keep, built: [], gap: null, iter: 0, feedback: null };
  }

  // One step of the goal loop: pick (when no gap is open), brief, build, check. Returns an exit code when it stops.
  const pick = () => {
    const gap = args.target && !st.built.length ? res.gaps.find((g) => g.id === args.target) : res.gaps.find((g) => g.score > 0 && !st.built.includes(g.id));
    if (!gap) { log('No buildable gap left (every remaining one is blocked, held or present).'); return false; }
    log(`## Goal ${st.built.length + 1}: ${gap.title}\n\nPicked \`${gap.id}\` at score ${gap.score} (${JSON.stringify(gap.parts)}): ${gap.why}.`);
    st.gap = gap.id; st.iter = 0; st.feedback = null; return true;
  };
  const check = () => {
    const now = res.rows.find((r) => r.id === st.gap);
    const unmet = now.evidence.filter((e) => !e.hits.length).map((e) => e.probe);
    let t = { ok: true, summary: 'not run (--verify none)', detail: '' };
    if (args.verify === 'unity' && now.meta.test) t = unityTest(args.root, now.meta.test, out);
    log(`### Check ${st.iter}\n\nProbes: ${now.status}${unmet.length ? ` (not met: ${unmet.join('; ')})` : ''}. Unity: ${t.summary}.${t.detail ? `\n\n${t.detail}` : ''}`);
    const met = now.status === 'present' && t.ok;
    st.feedback = met ? null : [unmet.length ? `Probes not met: ${unmet.join('; ')}` : '', `Unity: ${t.summary}`, t.detail].filter(Boolean).join('\n\n');
    return met;
  };

  for (;;) {
    if (args.resume && st.gap) {
      // back from the builder: check what it did
      args.resume = null;
      if (check()) { st.built.push(st.gap); log(`Goal met: \`${st.gap}\` is in the game and its tests pass.`); st.gap = null; }
      else if (st.iter >= args.maxIter) { log(`Goal not met after ${args.maxIter} iterations. Stop: a person (or the crew reviewer) takes it from here.`); save(st); return 1; }
      save(st);
    }
    if (!st.gap) {
      if (st.built.length >= args.goal) { log(`## Final scan\n\n${renderTable(res)}`); save(st); return 0; }
      if (!pick()) { log(`## Final scan\n\n${renderTable(res)}`); save(st); return st.built.length ? 0 : 1; }
    }
    st.iter++;
    const gap = res.gaps.find((g) => g.id === st.gap) || res.rows.find((r) => r.id === st.gap);
    const brief = writeBrief(gap, st.iter, st.feedback); const briefPath = join(out, `brief-${gap.id}-${st.iter}.md`);
    writeFileSync(briefPath, brief);
    if (args.build === 'crew' || args.build === 'none') {
      log(`Builder: the crew implementer. Brief: \`${briefPath}\`. When it is done: \`npm run gap -- --resume ${out}\`.`);
      save(st); return 3;
    }
    const b = build(args, brief, log);
    if (!b.ok && b.noLogin) { log('The claude CLI is not logged in here: hand the brief to the crew implementer instead.'); args.build = 'crew'; st.args.build = 'crew'; st.iter--; continue; }
    save(st);
    res = scan(args.root, args);
    args.resume = 'in-process';
  }
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  main().then((c) => process.exit(c)).catch((e) => { console.error(e.message); process.exit(2); });
}
