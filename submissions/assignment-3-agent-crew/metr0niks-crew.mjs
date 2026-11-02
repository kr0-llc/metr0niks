// Metr0niks agent crew: one-file version for Assignment #3. Node 18+, no installs.
//   node metr0niks-crew.mjs            -> writes salvage-items.json and prints the run
// Four agents (architect, lore writer, narrative check, verifier) turn a brief into item cards
// grounded in the Metr0niks lore bible. With ANTHROPIC_API_KEY set, the writer and the checker
// think with Claude; without it (or if a call fails) they use offline rules, so the run never crashes.
import fs from 'node:fs';

// ---------- Lore bible (excerpt of lore/ in the game repo) ----------
const LORE = {
  'enemy.scuttler': {
    name: 'Scuttler',
    summary:
      'A small crawling bomb that comes in packs of four and blows up next to mechs.',
    part: 'Fuse cap',
  },
  'enemy.bulwark': {
    name: 'Bulwark',
    summary:
      'A slow walker behind a riot shield that blocks hits from the front and bashes mechs back.',
    part: 'Shield plate',
  },
  'enemy.enforcer': {
    name: 'Enforcer',
    summary:
      "Government mechs that mirror the crew's own; in solo story, a rival Enforcer is a set-piece duel.",
    part: 'Armour plate',
  },
  'enemy.bounty-sniper': {
    name: 'Bounty sniper',
    summary:
      'A sniper boss that fights from roof edges; the Hardlight recast puts it on a rooftop pad with a red tell beam.',
    part: 'Scope lens',
  },
  'enemy.warden': {
    name: 'Warden',
    summary:
      'A four-legged command walker carrying three Bounty snipers on its back.',
    part: 'Command relay',
  },
  'term.scrap': {
    name: 'Scrap',
    summary:
      'What mechs tear out of the city; banked only on extraction. "Scrap only counts if you get out."',
  },
  'faction.government': {
    name: 'Government',
    summary:
      'The dystopian government the crew fights; its forces are called security. Colours: clinical white, blue, sodium orange.',
  },
};
const STYLE = {
  maxWords: 30,
  rule: 'Item text at most 30 words. Every proper noun needs a lore entry. Write Metr0niks and kr0 with a zero.',
};
const BRIEF = {
  id: 'salvage-items',
  ask: 'Salvage cards for parts a crew mech tears out of security enemies',
  count: 5,
  types: 'enemy',
};

// ---------- Brain: Claude if a key is set, else offline rules ----------
const KEY = process.env.ANTHROPIC_API_KEY;
async function claude(system, input) {
  const res = await fetch('https://api.anthropic.com/v1/messages', {
    method: 'POST',
    headers: {
      'x-api-key': KEY,
      'anthropic-version': '2023-06-01',
      'content-type': 'application/json',
    },
    body: JSON.stringify({
      model: process.env.CREW_MODEL || 'claude-sonnet-5-5',
      max_tokens: 2000,
      system: system + '\nReply with one JSON object only.',
      messages: [{ role: 'user', content: JSON.stringify(input) }],
    }),
  });
  const body = await res.json();
  if (!res.ok) throw new Error(body.error?.message || res.status);
  const text = body.content.map((b) => b.text || '').join('');
  return JSON.parse(text.slice(text.indexOf('{'), text.lastIndexOf('}') + 1));
}
async function think(log, agent, system, input, offline) {
  if (KEY)
    try {
      return await claude(system, input);
    } catch (e) {
      log(
        agent,
        'board',
        `Claude call failed (${e.message}); offline rules used`,
      );
    }
  return offline(input);
}

// ---------- Agent 1: Architect (plans which lore entry each card is about) ----------
function architect(log) {
  const targets = Object.keys(LORE)
    .filter((id) => id.startsWith(BRIEF.types))
    .slice(0, BRIEF.count);
  const plan = targets.map((id, i) => ({
    line: `item.${BRIEF.id}.${i + 1}`,
    target: id,
    grounding: [id, 'term.scrap', 'faction.government'],
  }));
  log(
    'architect',
    'lore-writer',
    `plan: ${plan.length} cards on ${targets.join(', ')}`,
  );
  return plan;
}

// ---------- Agent 2: Lore writer (drafts, then revises flagged lines) ----------
const WRITER = `You are the Metr0niks lore writer. Write one salvage item card per plan line from the given lore only.
${STYLE.rule} Fix exactly the lines named in findings and keep the others word for word.
Return {"lines":[{"line":"...","name":"...","text":"...","grounded_in":["lore id"]}]}`;
function writerOffline({ plan, previous = [], findings = [] }) {
  return {
    lines: plan.map((p) => {
      const prev = previous.find((l) => l.line === p.line),
        flagged = findings.filter((f) => f.line === p.line).length;
      if (prev && !flagged) return prev;
      const level = (prev?.level ?? -1) + 1 + (flagged > 1 ? 1 : 0),
        e = LORE[p.target];
      let what = e.summary.replace(/\.$/, '');
      if (level >= 2) what = what.split(/;|,| and /)[0]; // round 3: cut to the first clause
      const colour = level === 0 ? ' Still in security white and blue.' : ''; // round 2: drop the extra sentence
      return {
        line: p.line,
        name: `${e.name} ${e.part.toLowerCase()}`,
        level,
        grounded_in: p.grounding,
        text: `${e.part} torn from ${/^[AEIOU]/.test(e.name) ? 'an' : 'a'} ${e.name}. ${what}.${colour} Banked as Scrap only if you get out.`,
      };
    }),
  };
}
async function loreWriter(log, plan, previous, findings, round) {
  const out = await think(
    log,
    'lore-writer',
    WRITER,
    { plan, lore: LORE, previous, findings },
    writerOffline,
  );
  const lines = plan.map((p, i) => ({
    ...out.lines[i],
    line: p.line,
    grounded_in: (out.lines[i]?.grounded_in || []).filter((id) =>
      p.grounding.includes(id),
    ),
  }));
  log(
    'lore-writer',
    'narrative-check',
    round
      ? `revision ${round}: fixed ${findings.length} findings`
      : `draft: ${lines.length} cards`,
    lines.map((l) => l.text),
  );
  return lines;
}

// ---------- Agent 3: Narrative check (read-only auditor: code rules + a model read) ----------
const KNOWN = new Set(
  Object.values(LORE)
    .flatMap((e) => e.name.split(' '))
    .concat(['Metr0niks', 'kr0']),
);
function hardChecks(lines) {
  const f = [];
  for (const l of lines) {
    const words = l.text.split(/\s+/).length;
    if (words > STYLE.maxWords)
      f.push({
        line: l.line,
        severity: 'medium',
        issue: `${words} words, style allows ${STYLE.maxWords}`,
      });
    if (!l.grounded_in.length)
      f.push({ line: l.line, severity: 'high', issue: 'cites no lore id' });
    for (const s of l.text.split(/(?<=[.!?])\s+/))
      for (const w of s.split(/\s+/).slice(1)) {
        const t = w.replace(/[^\w-]/g, '').replace(/s$/, '');
        if (/^[A-Z]/.test(t) && !KNOWN.has(t))
          f.push({
            line: l.line,
            severity: 'high',
            issue: `unknown name "${t}" (no lore entry)`,
          });
      }
  }
  return f;
}
const CHECKER = `You are the Metr0niks narrative check, a read-only auditor. Given draft lines, lore and the code's findings,
add only what the code missed: facts no cited entry supports, voice breaks, two lines with the same shape. Never rewrite.
Return {"findings":[{"line":"...","severity":"high|medium|low","issue":"..."}]}`;
async function narrativeCheck(log, lines, round) {
  const hard = hardChecks(lines);
  const soft =
    (
      await think(
        log,
        'narrative-check',
        CHECKER,
        { lines, lore: LORE, hard },
        () => ({ findings: [] }),
      )
    ).findings || [];
  const findings = [...hard, ...soft];
  const verdict = findings.some((f) => f.severity === 'high')
    ? 'block'
    : findings.length
      ? 'concerns'
      : 'pass';
  log(
    'narrative-check',
    findings.length ? 'lore-writer' : 'verifier',
    `round ${round}: ${verdict}, ${findings.length} findings`,
    findings.map((f) => `${f.line}: ${f.issue}`),
  );
  return { verdict, findings };
}

// ---------- Agent 4: Verifier (last gate, then writes the game-ready file) ----------
function verifier(log, lines, check) {
  const ok =
    check.verdict !== 'block' &&
    lines.every(
      (l) => l.grounded_in.length && !/metroniks|\bkro\b/i.test(l.text),
    );
  log(
    'verifier',
    'board',
    ok
      ? `gate passed (${check.verdict}): writing ${BRIEF.id}.json`
      : 'gate failed: nothing written',
  );
  if (ok)
    fs.writeFileSync(
      `${BRIEF.id}.json`,
      JSON.stringify(
        lines.map(({ level, ...l }) => ({
          ...l,
          kind: 'item',
          status: 'proposed',
        })),
        null,
        2,
      ),
    );
  return ok;
}

// ---------- Orchestrator ----------
const board = [];
const log = (from, to, what, detail = []) => {
  board.push({ from, to, what });
  console.log(`[${from} -> ${to}] ${what}`);
  detail.forEach((d) => console.log(`    ${d}`));
};
log(
  'crew',
  'architect',
  `brief: ${BRIEF.ask} (brain: ${KEY ? 'Claude' : 'offline rules'})`,
);
const plan = architect(log);
let lines = await loreWriter(log, plan, [], [], 0),
  check = await narrativeCheck(log, lines, 1),
  round = 1;
while (check.findings.length && round < 3) {
  lines = await loreWriter(log, plan, lines, check.findings, round);
  check = await narrativeCheck(log, lines, ++round);
}
process.exit(verifier(log, lines, check) ? 0 : 1);
