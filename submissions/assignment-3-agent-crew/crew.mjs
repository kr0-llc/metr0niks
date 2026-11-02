// Metr0niks agent crew, Assignment #3: four agents turn a brief into lore-grounded game text.
//
//   node submissions/assignment-3-agent-crew/crew.mjs --brief <brief.yaml> [--brain auto|claude|gemini|offline] [--out dir] [--publish]
//
// architect -> lore-writer -> narrative-check -> (revise, at most 3 rounds) -> verifier
// Every hand-off goes through one shared board (the run log). Grounding comes from the repo's lore bible
// and its BM25 search (tools/rag). Outputs: <request_id>.yaml (content/text format), plan.json,
// narrative-check.json + .md (the specialist report schema), run-log.md.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import {
  ROOT,
  parseYamlMap,
  loadLore,
  loadContent,
  buildChunks,
  buildIndex,
  search,
  checkLore,
} from '../../tools/rag/lib.mjs';
import { pickBrain, offlineBrain } from './lib/brains.mjs';

const HERE = path.dirname(fileURLToPath(import.meta.url));
const rel = (p) => path.relative(ROOT, p).split(path.sep).join('/');
export const MAX_WORDS = {
  bark: 8,
  dialogue: 25,
  item: 30,
  quest: 60,
  codex: 150,
};
export const MAX_ROUNDS = 3;

// ---------- the shared board ----------
function makeBoard(quiet) {
  const log = [];
  return {
    log,
    post(from, to, what, data) {
      log.push({ from, to, what, data });
      if (!quiet) console.log(`[${from} -> ${to}] ${what}`);
    },
  };
}

// Calls a thinking agent; a failed model call falls back to the offline brain for that call only.
async function think(brain, board, role, input) {
  try {
    return await brain.think(role, input);
  } catch (e) {
    board.post(
      role,
      'board',
      `model call failed (${e.message.slice(0, 120)}); offline brain used for this step`,
    );
    return offlineBrain.think(role, input);
  }
}

// ---------- lore helpers ----------
function loreView(entries) {
  const out = {};
  for (const e of entries) {
    if (!e.fm.id || e.fm.status === 'retired') continue;
    const facts = (e.body.split('## Facts')[1] || '')
      .split('\n## ')[0]
      .split('\n')
      .filter((l) => l.startsWith('- '))
      .map((l) => l.slice(2).trim());
    out[e.fm.id] = {
      id: e.fm.id,
      type: e.fm.type,
      name: e.fm.name,
      status: e.fm.status,
      aliases: e.fm.aliases || [],
      summary: e.fm.summary || '',
      facts,
      path: e.path,
    };
  }
  return out;
}

// Words that may be capitalised mid-sentence: every lore name and alias, plus the brand.
function knownWords(lore) {
  const w = new Set(['kr0', 'Metr0niks', 'I']);
  for (const e of Object.values(lore))
    for (const n of [e.name, ...e.aliases])
      for (const t of String(n).split(/[\s-]+/)) w.add(t.replace(/[^\w]/g, ''));
  return w;
}

// ---------- agent 1: architect ----------
async function architect(brain, board, brief, lore) {
  const idx = buildIndex(buildChunks());
  const hits = search(idx, `${brief.ask} ${brief.types.join(' ')}`, {
    k: 40,
    kinds: ['lore'],
  });
  const ids = [...new Set(hits.map((h) => h.chunk.lore_id))].filter(
    (id) => lore[id],
  );
  for (const s of brief.support || [])
    if (lore[s] && !ids.includes(s)) ids.push(s);
  const candidates = ids.map((id) => lore[id]);
  board.post(
    'architect',
    'board',
    `lore search found ${candidates.length} entries for "${brief.ask}"`,
    ids,
  );
  const plan = await think(brain, board, 'architect', { brief, candidates });
  // Hard limit: targets and grounding must be real ids of the right type.
  plan.lines = (plan.lines || [])
    .filter((l) => lore[l.target] && brief.types.includes(lore[l.target].type))
    .slice(0, brief.count)
    .map((l) => ({
      ...l,
      grounding: [...new Set([l.target, ...(l.grounding || [])])].filter(
        (id) => lore[id],
      ),
    }));
  if (!plan.lines.length)
    throw new Error('architect: no plan lines on real lore ids');
  board.post(
    'architect',
    'lore-writer',
    `plan: ${plan.lines.length} ${brief.kind} lines on ${[...new Set(plan.lines.map((l) => l.target))].join(', ')}`,
    plan,
  );
  return plan;
}

// ---------- agent 2: lore writer ----------
async function loreWriter(
  brain,
  board,
  { brief, plan, lore, style, findings, previous, round },
) {
  const grounded = Object.fromEntries(
    [...new Set(plan.lines.flatMap((l) => l.grounding))].map((id) => [
      id,
      lore[id],
    ]),
  );
  const out = await think(brain, board, 'lore-writer', {
    brief,
    plan,
    lore: grounded,
    style,
    findings,
    previous,
  });
  const slug = brief.request_id.replace(/^\d{4}-\d{2}-\d{2}-/, '');
  const lines = (out.lines || []).slice(0, plan.lines.length).map((l, i) => ({
    ...l,
    id: `${brief.kind}.${slug}.${i + 1}`,
    text: String(l.text || '')
      .replace(/\s+/g, ' ')
      .trim(),
    grounded_in: (l.grounded_in || []).filter((id) =>
      plan.lines[i]?.grounding.includes(id),
    ),
  }));
  board.post(
    'lore-writer',
    'narrative-check',
    round
      ? `revision ${round}: ${findings.length} findings addressed`
      : `draft: ${lines.length} lines`,
    lines.map((l) => `${l.id}: ${l.text}`),
  );
  return lines;
}

// ---------- agent 3: narrative check (code checks + the model's read) ----------
const BANNED = [/lorem ipsum/i, /chosen one/i, /\bmetroniks\b/i, /\bkro\b/];
export function hardChecks(lines, brief, lore) {
  const known = knownWords(lore),
    f = [],
    seen = new Map();
  for (const l of lines) {
    const words = l.text.split(/\s+/).filter(Boolean);
    if (!l.text)
      f.push({
        line: l.id,
        severity: 'high',
        kind: 'tone',
        title: 'Empty line',
        fix: 'Write the line.',
      });
    if (words.length > MAX_WORDS[brief.kind])
      f.push({
        line: l.id,
        severity: 'medium',
        kind: 'tone',
        title: `${words.length} words, style allows ${MAX_WORDS[brief.kind]}`,
        fix: 'Cut it to length.',
        rule: `| ${brief.kind === 'item' ? 'Item description' : 'Bark'} |`,
      });
    if (!l.grounded_in.length)
      f.push({
        line: l.id,
        severity: 'high',
        kind: 'uncited_fact',
        title: 'No valid lore id in grounded_in',
        fix: "Cite the plan's grounding ids.",
      });
    for (const re of BANNED)
      if (re.test(l.text))
        f.push({
          line: l.id,
          severity: 'high',
          kind: 'tone',
          title: `Banned or misspelled: ${re}`,
          fix: 'Follow lore/style.md.',
          rule: '## Banned',
        });
    // A capitalised word mid-sentence must be a lore name (style: a new proper noun needs a lore entry).
    for (const sentence of l.text.split(/(?<=[.!?:])\s+/)) {
      sentence
        .split(/\s+/)
        .slice(1)
        .forEach((w) => {
          const t = w.replace(/[^\w-]/g, '').replace(/'s$/, '');
          if (
            /^[A-Z]/.test(t) &&
            !known.has(t) &&
            !known.has(t.replace(/s$/, ''))
          )
            f.push({
              line: l.id,
              severity: 'high',
              kind: 'uncited_fact',
              title: `Unknown name "${t}"`,
              fix: `Remove "${t}" or add a proposed lore entry for it first.`,
              rule: 'A new proper noun needs a lore entry',
            });
        });
    }
    const key = l.text.toLowerCase();
    if (seen.has(key))
      f.push({
        line: l.id,
        severity: 'medium',
        kind: 'tone',
        title: `Duplicate of ${seen.get(key)}`,
        fix: 'Write a different line.',
      });
    seen.set(key, l.id);
  }
  return f;
}

async function narrativeCheck(
  brain,
  board,
  { brief, lines, lore, style, round },
) {
  const hard = hardChecks(lines, brief, lore);
  const grounded = Object.fromEntries(
    [...new Set(lines.flatMap((l) => l.grounded_in))].map((id) => [
      id,
      lore[id],
    ]),
  );
  const soft = (
    (
      await think(brain, board, 'narrative-check', {
        lines,
        lore: grounded,
        style,
        hard_findings: hard,
      })
    ).findings || []
  ).filter((x) => lines.some((l) => l.id === x.line));
  const findings = [...hard, ...soft];
  const verdict = findings.some((x) => x.severity === 'high')
    ? 'block'
    : findings.length
      ? 'concerns'
      : 'pass';
  board.post(
    'narrative-check',
    findings.length ? 'lore-writer' : 'verifier',
    `round ${round}: ${verdict}, ${findings.length} findings`,
    findings.map((x) => `${x.line} [${x.severity}] ${x.title}`),
  );
  return { verdict, findings };
}

// Turns findings into the crew's specialist report (tools/schemas/specialist-report.schema.json).
export function toReport({ brief, lines, check, rounds, outYaml, date }) {
  const byId = new Map(lines.map((l) => [l.id, l]));
  return {
    agent: 'narrative-consistency',
    request_id: brief.request_id,
    date,
    mode: 'build',
    brief,
    inputs_read: [
      { path: outYaml },
      { path: 'lore/style.md' },
      ...[...new Set(lines.flatMap((l) => l.grounded_in))].map((id) => ({
        path: `lore id ${id}`,
      })),
    ],
    verdict: check.verdict,
    summary:
      `${lines.length} ${brief.kind} lines after ${rounds} round(s); ${check.findings.length} open findings. All grounding is proposed lore, so every line stays proposed until kr0 accepts it.`.slice(
        0,
        400,
      ),
    findings: check.findings.slice(0, 20).map((x, i) => ({
      id: `NC-${i + 1}`,
      severity: x.severity,
      title: x.title.slice(0, 120),
      evidence: [
        {
          path: outYaml,
          quote: (byId.get(x.line)?.text || x.line).slice(0, 200),
        },
      ],
      recommendation: x.fix,
      routes_to: 'architect',
      details: {
        kind: x.kind,
        a: {
          line: x.line,
          quote: (byId.get(x.line)?.text || '').slice(0, 200),
        },
        b: { path: 'lore/style.md', quote: x.rule || 'Voice and naming rules' },
        canon_status: 'proposed',
        options: [x.fix, 'Drop the line'],
        blast_radius: 'one line',
      },
    })),
    not_checked: [
      'Voice against a speaker Voice section (no speaker entry has one yet)',
      'Lines already in content/text/',
    ],
  };
}

// ---------- agent 4: verifier ----------
function verifier(board, { brief, lines, check, lore }) {
  const asContent = lines.map((l) => ({
    path: `content/text/_proposed/${brief.request_id}.yaml`,
    id: l.id,
    kind: brief.kind,
    speaker: l.speaker || '',
    context: l.context || '',
    text: l.text,
    grounded_in: l.grounded_in,
    status: 'proposed',
  }));
  const { errors } = checkLore({
    entries: loadLore(),
    content: [
      ...loadContent().filter(
        (c) => !c.path.endsWith(`${brief.request_id}.yaml`),
      ),
      ...asContent,
    ],
  });
  const mine = errors.filter(
    (e) =>
      e.includes(brief.request_id) || asContent.some((c) => e.includes(c.id)),
  );
  const ok = !mine.length && check.verdict !== 'block' && lines.length > 0;
  board.post(
    'verifier',
    'board',
    ok
      ? `lore lint clean, narrative check ${check.verdict}: publishable`
      : `stopped: ${mine.length} lint errors, narrative check ${check.verdict}`,
    mine,
  );
  return { ok, errors: mine };
}

// ---------- output ----------
const q = (s) => JSON.stringify(String(s));
export const toYaml = (lines, kind, source) =>
  lines
    .map((l) =>
      [
        `- id: ${l.id}`,
        `  kind: ${kind}`,
        `  speaker: ${q(l.speaker || '')}`,
        `  context: ${q(l.context || '')}`,
        `  text: ${q(l.text)}`,
        `  grounded_in: [${l.grounded_in.join(', ')}]`,
        '  status: proposed',
        `  source: ${q(source)}`,
      ].join('\n'),
    )
    .join('\n') + '\n';

function reportMd(r) {
  return [
    `# Narrative check: ${r.request_id}`,
    '',
    `**Verdict: ${r.verdict}.** ${r.summary}`,
    '',
    ...(r.findings.length
      ? r.findings.map(
          (f) =>
            `- **${f.id}** (${f.severity}) ${f.title}. Quote: "${f.evidence[0].quote}". Fix: ${f.recommendation}`,
        )
      : ['No open findings.']),
    '',
  ].join('\n');
}

function runLogMd(brief, brainName, log, rounds, ok) {
  const out = [
    `# Crew run: ${brief.request_id}`,
    '',
    `Brain: ${brainName}. Rounds: ${rounds}. Result: ${ok ? 'published' : 'stopped'}.`,
    '',
    '| # | From | To | What |',
    '| --- | --- | --- | --- |',
  ];
  log.forEach((m, i) =>
    out.push(
      `| ${i + 1} | ${m.from} | ${m.to} | ${m.what.replace(/\|/g, '/')} |`,
    ),
  );
  out.push('', '## Hand-off details', '');
  log.forEach((m, i) => {
    if (Array.isArray(m.data) && m.data.length)
      out.push(
        `**${i + 1}. ${m.from}**`,
        '',
        ...m.data.map(
          (d) => `- ${typeof d === 'string' ? d : JSON.stringify(d)}`,
        ),
        '',
      );
  });
  return out.join('\n');
}

export async function runCrew({
  briefPath,
  brainName = 'auto',
  outDir,
  publish = false,
  quiet = false,
  brain: given,
  date = new Date().toISOString().slice(0, 10),
}) {
  // Windows checkouts (core.autocrlf) give CRLF; parse as LF or request_id keeps a trailing \r.
  const brief = parseYamlMap(
    fs.readFileSync(briefPath, 'utf8').replace(/\r\n?/g, '\n'),
  );
  brief.types = [].concat(brief.types || []);
  brief.support = [].concat(brief.support || []);
  brief.count = Math.min(Number(brief.count) || 5, 40);
  if (
    !/^\d{4}-\d{2}-\d{2}-[a-z0-9-]+$/.test(brief.request_id || '') ||
    !MAX_WORDS[brief.kind] ||
    !brief.ask ||
    !brief.types.length
  )
    throw new Error(
      'brief needs request_id (YYYY-MM-DD-slug), kind (item, bark, dialogue, quest, codex), ask and types',
    );
  const brain = given || (await pickBrain(brainName));
  const board = makeBoard(quiet);
  board.post(
    'crew',
    'architect',
    `brief ${brief.request_id} (${brief.count} ${brief.kind} lines), brain: ${brain.name}`,
  );
  const lore = loreView(loadLore()),
    style = fs.readFileSync(path.join(ROOT, 'lore/style.md'), 'utf8');

  const plan = await architect(brain, board, brief, lore);
  let lines = await loreWriter(brain, board, {
    brief,
    plan,
    lore,
    style,
    findings: [],
    previous: [],
    round: 0,
  });
  let check = await narrativeCheck(brain, board, {
    brief,
    lines,
    lore,
    style,
    round: 1,
  });
  let rounds = 1;
  while (check.findings.length && rounds < MAX_ROUNDS) {
    lines = await loreWriter(brain, board, {
      brief,
      plan,
      lore,
      style,
      findings: check.findings,
      previous: lines,
      round: rounds,
    });
    rounds++;
    check = await narrativeCheck(brain, board, {
      brief,
      lines,
      lore,
      style,
      round: rounds,
    });
  }
  const verdict = verifier(board, { brief, lines, check, lore });

  outDir = outDir || path.join(HERE, 'runs', brief.request_id);
  fs.mkdirSync(outDir, { recursive: true });
  const clean = lines.map(({ _level, ...l }) => l);
  const yamlPath = path.join(outDir, `${brief.request_id}.yaml`);
  const report = toReport({
    brief,
    lines: clean,
    check,
    rounds,
    outYaml: rel(yamlPath),
    date,
  });
  fs.writeFileSync(
    yamlPath,
    toYaml(
      clean,
      brief.kind,
      `metr0niks crew (${brain.name}), ${brief.request_id}`,
    ),
  );
  fs.writeFileSync(
    path.join(outDir, 'plan.json'),
    JSON.stringify(plan, null, 2) + '\n',
  );
  fs.writeFileSync(
    path.join(outDir, 'narrative-check.json'),
    JSON.stringify(report, null, 2) + '\n',
  );
  fs.writeFileSync(path.join(outDir, 'narrative-check.md'), reportMd(report));
  fs.writeFileSync(
    path.join(outDir, 'run-log.md'),
    runLogMd(brief, brain.name, board.log, rounds, verdict.ok),
  );
  if (publish && verdict.ok) {
    const dest = path.join(
      ROOT,
      'content/text/_proposed',
      `${brief.request_id}.yaml`,
    );
    if (fs.existsSync(dest))
      board.post('verifier', 'board', `${rel(dest)} exists; not overwritten`);
    else {
      fs.copyFileSync(yamlPath, dest);
      board.post(
        'verifier',
        'board',
        `published to ${rel(dest)} (status: proposed)`,
      );
    }
  }
  return {
    ok: verdict.ok,
    brief,
    plan,
    lines: clean,
    check,
    rounds,
    report,
    outDir,
    log: board.log,
  };
}

async function main() {
  const a = process.argv.slice(2),
    opt = (n) => {
      const i = a.indexOf(n);
      return i >= 0 ? a[i + 1] : null;
    };
  const briefPath = opt('--brief');
  if (!briefPath) {
    console.error(
      'usage: node crew.mjs --brief <brief.yaml> [--brain auto|claude|gemini|offline] [--out dir] [--publish]',
    );
    process.exit(2);
  }
  const r = await runCrew({
    briefPath,
    brainName: opt('--brain') || 'auto',
    outDir: opt('--out'),
    publish: a.includes('--publish'),
  });
  console.log(
    `\n${r.ok ? 'Done' : 'Stopped'}: ${r.lines.length} lines, ${r.rounds} round(s), narrative check ${r.check.verdict}. Output in ${rel(r.outDir)}/`,
  );
  for (const l of r.lines) console.log(`  ${l.id}: ${l.text}`);
  process.exit(r.ok ? 0 : 1);
}
if (
  process.argv[1] &&
  fileURLToPath(import.meta.url) === path.resolve(process.argv[1])
)
  main().catch((e) => {
    console.error(`crew error: ${e.message}`);
    process.exit(1);
  });
