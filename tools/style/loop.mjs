#!/usr/bin/env node
// Metr0niks Style Guide Agent: Generator -> Evaluator -> Refiner, with no human in the loop.
//
//   npm run style:loop -- --kind comms --brief "Dz33 when the Uplink hack starts" [--backend api|cli|agent] [--run DIR]
//
// The control logic (scores, threshold, rounds, stop rules) lives here. The three model roles go
// through one of three backends:
//   api    ANTHROPIC_API_KEY set: the Claude Messages API (model STYLE_MODEL, default claude-sonnet-5-5)
//   cli    `claude -p` (Claude Code headless), when the CLI is logged in
//   agent  file exchange: the runner writes RUN/exchange/<step>.prompt.md and exits 3; a Claude Code
//          subagent writes <step>.out; re-running the same command resumes. Nothing else changes.
// Exit codes: 0 pass, 1 stopped without a pass, 2 bad args, 3 waiting on an agent response.
import fs from 'node:fs';
import path from 'node:path';
import os from 'node:os';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import '../env.mjs';
import { RULES, KINDS, applies, autoReport, merge } from './rules.mjs';

const HERE = path.dirname(fileURLToPath(import.meta.url));
const GUIDE = fs.readFileSync(path.join(HERE, 'guide.md'), 'utf8');
const LIMITS = { maxRounds: 4, threshold: 90, floor: 7, minGain: 2 };

const args = Object.fromEntries(process.argv.slice(2).reduce((acc, a, i, all) => (a.startsWith('--') ? [...acc, [a.slice(2), all[i + 1]?.startsWith('--') || all[i + 1] === undefined ? true : all[i + 1]]] : acc), []));
const backend = args.backend || (process.env.ANTHROPIC_API_KEY ? 'api' : 'cli');
const runDir = path.resolve(args.run || path.join('submissions/assignment-6-style-guide-agent/runs', `${new Date().toISOString().slice(0, 16).replace(/[:T]/g, '')}-${args.kind || 'run'}`));
const statePath = path.join(runDir, 'state.json');

let state;
if (fs.existsSync(statePath)) state = JSON.parse(fs.readFileSync(statePath, 'utf8'));
else {
  if (!args.kind || !KINDS[args.kind] || !args.brief) {
    console.error(`usage: --kind ${Object.keys(KINDS).join('|')} --brief "..." [--backend api|cli|agent] [--run DIR] [--warm]`);
    process.exit(2);
  }
  fs.mkdirSync(runDir, { recursive: true });
  state = { kind: args.kind, brief: args.brief, warm: !!args.warm, backend, limits: LIMITS, round: 0, phase: 'generate', drafts: [], evals: [], log: [] };
}
const save = () => fs.writeFileSync(statePath, JSON.stringify(state, null, 2));
const log = (role, data) => { const e = { t: new Date().toISOString(), round: state.round, role, ...data }; state.log.push(e); fs.appendFileSync(path.join(runDir, 'transcript.jsonl'), JSON.stringify(e) + '\n'); };

// ---------- the model call ----------
function llm(step, system, user) {
  const exDir = path.join(runDir, 'exchange');
  if (state.backend === 'agent') {
    const out = path.join(exDir, `${step}.out`);
    if (fs.existsSync(out)) return fs.readFileSync(out, 'utf8');
    fs.mkdirSync(exDir, { recursive: true });
    fs.writeFileSync(path.join(exDir, `${step}.prompt.md`), `# SYSTEM\n\n${system}\n\n# USER\n\n${user}\n\n# OUTPUT\n\nWrite only the answer to ${out}\n`);
    save();
    console.log(`WAITING ${step}: answer ${path.join(exDir, `${step}.prompt.md`)} into ${out}, then re-run.`);
    process.exit(3);
  }
  if (state.backend === 'cli') {
    const r = spawnSync('claude', ['-p', '--model', process.env.STYLE_MODEL || 'sonnet', '--append-system-prompt', system], { input: user, encoding: 'utf8', cwd: os.tmpdir(), maxBuffer: 1 << 24 });
    if (r.status !== 0 || /Not logged in/.test(r.stdout)) throw new Error(`claude -p failed: ${(r.stdout + r.stderr).slice(0, 300)}`);
    return r.stdout;
  }
  return apiCall(system, user);
}
function apiCall(system, user) {
  // Synchronous wrapper so the step machine stays simple: a child node does the fetch.
  const body = JSON.stringify({ model: process.env.STYLE_MODEL || 'claude-sonnet-5-5', max_tokens: 2000, system, messages: [{ role: 'user', content: user }] });
  const js = `const r=await fetch('https://api.anthropic.com/v1/messages',{method:'POST',headers:{'content-type':'application/json','x-api-key':process.env.ANTHROPIC_API_KEY,'anthropic-version':'2023-06-01'},body:process.argv[1]});const j=await r.json();if(!r.ok){console.error(JSON.stringify(j));process.exit(1)}process.stdout.write(j.content.map(c=>c.text||'').join(''))`;
  const r = spawnSync(process.execPath, ['--input-type=module', '-e', js, body], { encoding: 'utf8', maxBuffer: 1 << 24 });
  if (r.status !== 0) throw new Error(`API call failed: ${r.stderr.slice(0, 300)}`);
  return r.stdout;
}
const json = (s) => { const m = s.match(/\{[\s\S]*\}/); if (!m) throw new Error(`no JSON in: ${s.slice(0, 200)}`); return JSON.parse(m[0]); };

// ---------- the three roles ----------
const KIND_HELP = { bark: 'a one-line combat bark', comms: 'one Krew radio comms line, with its speaker', item: 'an item description', quest: 'a short mission briefing', codex: 'a codex entry', art: 'an image-generation prompt for concept art' };

function generate() {
  // Cold by default: the generator gets the brief, not the guide, like any off-the-shelf writer.
  // That is what the loop is for: the evaluator and refiner hold the rules. --warm gives it the guide.
  const system = state.warm
    ? `You write content for the video game Metr0niks. Follow this style guide.\n\n${GUIDE}`
    : 'You are a game writer. Write vivid, punchy content for a cyberpunk mech game called Metr0niks.';
  const user = `Write ${KIND_HELP[state.kind]}.\nBrief: ${state.brief}\nReturn only the text, nothing else.`;
  const text = llm('r0-generate', system, user).trim();
  state.drafts.push(text); log('generator', { draft: text });
}

function evaluate() {
  const draft = state.drafts[state.round];
  const auto = autoReport(state.kind, draft);
  const judgeIds = RULES.filter((r) => applies(r, state.kind) && r.check !== 'auto').map((r) => r.id);
  const system = `You are the Metr0niks style evaluator. Score a draft against the style guide below, one rule at a time. Be strict and specific; cite the words that break a rule. Never pass or fail: give numbers.\n\n${GUIDE}`;
  const user = [
    `Kind: ${state.kind} (${KIND_HELP[state.kind]}). Brief: ${state.brief}`,
    `Draft:\n<<<\n${draft}\n>>>`,
    `Code-check findings (already scored; use them as evidence):\n${Object.entries(auto).map(([id, a]) => `- ${id}: ${a.score}/10. ${a.reason}`).join('\n')}`,
    `Score these rules 0-10 (10 = fully follows the rule, 0 = flatly breaks it): ${judgeIds.join(', ')}.`,
    'If a rule has nothing to apply to in this draft, give "score": null. Return only JSON: {"SG-nn": {"score": n|null, "reason": "one or two sentences", "quote": "offending words or empty"}, ...}',
  ].join('\n\n');
  const judge = json(llm(`r${state.round}-evaluate`, system, user));
  const ev = merge(state.kind, auto, judge, LIMITS);
  state.evals.push(ev); log('evaluator', { overall: ev.overall, pass: ev.pass, reason: ev.reason, rules: ev.rules.map(({ id, score, reason }) => ({ id, score, reason })) });
  return ev;
}

function refine(ev) {
  const draft = state.drafts[state.round];
  const fix = ev.rules.filter((r) => r.score < 10).sort((a, b) => a.score - b.score);
  const system = `You are the Metr0niks style refiner. Rewrite a draft so it follows the style guide below, fixing every reason the evaluator gave, while keeping the brief's intent. Do not invent names, places or facts that are not in the guide.\n\n${GUIDE}`;
  const user = [
    `Kind: ${state.kind} (${KIND_HELP[state.kind]}), at most ${KINDS[state.kind].max} words. Brief: ${state.brief}`,
    `Draft (overall ${ev.overall}/100):\n<<<\n${draft}\n>>>`,
    `Evaluator reasons, worst first:\n${fix.map((r) => `- ${r.id} ${r.name} (${r.score}/10): ${r.reason}`).join('\n')}`,
    'Return only the rewritten text, nothing else.',
  ].join('\n\n');
  const text = llm(`r${state.round + 1}-refine`, system, user).trim().replace(/^<<<\s*|\s*>>>$/g, '');
  state.round += 1; state.drafts.push(text); log('refiner', { draft: text, fixed: fix.map((r) => r.id) });
}

// ---------- the loop ----------
for (;;) {
  if (state.phase === 'generate') { generate(); state.phase = 'evaluate'; save(); continue; }
  if (state.phase === 'evaluate') {
    const ev = evaluate();
    const gains = state.evals.slice(-3).map((e, i, a) => (i ? e.overall - a[i - 1].overall : null)).filter((g) => g !== null);
    if (ev.pass) { state.phase = 'done'; state.stop = `PASS at round ${state.round}: ${ev.reason}`; }
    else if (state.round >= LIMITS.maxRounds) { state.phase = 'done'; state.stop = `STOPPED: ${LIMITS.maxRounds} refine rounds used. ${ev.reason}`; }
    else if (gains.length === 2 && gains.every((g) => g < LIMITS.minGain)) { state.phase = 'done'; state.stop = `STOPPED: two rounds gained under ${LIMITS.minGain} points. ${ev.reason}`; }
    else state.phase = 'refine';
    save(); continue;
  }
  if (state.phase === 'refine') { refine(state.evals.at(-1)); state.phase = 'evaluate'; save(); continue; }
  break;
}
log('runner', { stop: state.stop });
fs.writeFileSync(path.join(runDir, 'transcript.md'), report());
save();
console.log(state.stop);
console.log(`Transcript: ${path.join(runDir, 'transcript.md')}`);
process.exit(state.evals.at(-1).pass ? 0 : 1);

function report() {
  const link = (s) => s.replace(/\b(GDD|TDD|LORE)-D(\d+)\b/g, (m, k) => `[${m}](../../../../decisions/${k.toLowerCase()}-decisions.md)`).replace('[GDD-D151](../../../../decisions/gdd-decisions.md)', '[GDD-D151](../../../../archive/gdd-decisions-2026-11-22.md)');
  const L = [`# Style loop run: ${state.kind}`, '', `- **Brief:** ${state.brief}`, `- **Backend:** ${state.backend}${state.backend === 'agent' ? ' (each model role played by a separate Claude Code subagent through the file exchange)' : ''}; generator ${state.warm ? 'warm (given the guide)' : 'cold (given only the brief)'}`, `- **Limits:** pass at overall ≥ ${LIMITS.threshold} with every rule ≥ ${LIMITS.floor}; at most ${LIMITS.maxRounds} refine rounds; stop if two rounds gain < ${LIMITS.minGain}`, `- **Result:** ${state.stop}`, '', '## Score by round', '', '| Round | Overall | Pass | Reason |', '| --- | --- | --- | --- |'];
  state.evals.forEach((e, i) => L.push(`| ${i} | ${e.overall} | ${e.pass ? 'yes' : 'no'} | ${e.reason} |`));
  state.evals.forEach((e, i) => {
    L.push('', `## Round ${i}${i === 0 ? ' (generator draft)' : ' (refined draft)'}`, '', '```text', state.drafts[i], '```', '', `**Overall ${e.overall}/100.** ${e.reason}`, '', '| Rule | Score | Reason | Source |', '| --- | --- | --- | --- |');
    for (const r of e.rules) L.push(`| ${r.id} ${r.name} | ${r.score} | ${r.reason.replace(/\|/g, '/').replace(/\n/g, ' ')} | ${link(r.cite)} |`);
  });
  return L.join('\n') + '\n';
}
