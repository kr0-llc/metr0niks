// The offline brain: deterministic stand-ins for the three thinking agents, so the crew runs with no API key.
// Same inputs and outputs as the model prompts in agents/*.md. Text is built only from lore entry fields.

const clean = (s) =>
  String(s || '')
    .replace(/\s*\([^)]*\)/g, '')
    .replace(/\s+/g, ' ')
    .trim()
    .replace(/\.$/, '');
const shortName = (n) => String(n).replace(/^The /, '');
const article = (w) => (/^[aeiou]/i.test(w) ? 'an' : 'a');
const ucFirst = (s) => (s ? s[0].toUpperCase() + s.slice(1) : s);
// "The Warden" -> "Warden" for creatures, "the city" for places.
const callName = (e) =>
  e.type === 'place'
    ? String(e.name).replace(/^The /, 'the ')
    : shortName(e.name);

// ---------- architect ----------
export function architect({ brief, candidates }) {
  const targets = candidates.filter((c) => brief.types.includes(c.type));
  const support = candidates.filter((c) =>
    (brief.support || []).includes(c.id),
  );
  const lines = [];
  for (let i = 0; i < brief.count && targets.length; i++) {
    const t = targets[i % targets.length];
    const extra = support
      .filter(
        (s) => s.id !== t.id && (brief.kind === 'item' || s.type === 'faction'),
      )
      .slice(0, 2)
      .map((s) => s.id);
    lines.push({
      target: t.id,
      grounding: [t.id, ...extra],
      angle: `Show ${t.name} through one concrete detail: ${clean(t.summary).slice(0, 90)}`,
    });
  }
  return {
    lines,
    notes: `${lines.length} lines over ${new Set(lines.map((l) => l.target)).size} targets, ranked by lore search.`,
  };
}

// ---------- lore writer ----------
const PARTS = [
  [/shield/i, 'shield plate'],
  [/bomb|blows up|flash/i, 'fuse cap'],
  [/command|platform/i, 'command relay'],
  [/sniper|beam|scope/i, 'scope lens'],
  [/walker|legs?\b/i, 'leg actuator'],
  [/mech/i, 'armour plate'],
];
// The summary decides the part; facts only break a tie.
const partFor = (e) =>
  (PARTS.find(([re]) => re.test(e.summary)) ||
    PARTS.find(([re]) => re.test(e.facts.join(' '))) || [, 'armour plate'])[1];

// What the target is, from its summary: drop a "label: " lead-in. Revision level 2+ cuts it at the first clause.
function whatItIs(e, level) {
  let s = clean(e.summary);
  if (s.includes(': ')) s = s.split(': ').slice(1).join(': ');
  if (level >= 2) s = s.split(/;|,| and /)[0];
  return ucFirst(s.trim());
}

function itemLine(p, lore, level) {
  const e = lore[p.target],
    part = partFor(e),
    name = `${shortName(e.name)} ${part}`;
  const gov =
    p.grounding.includes('faction.government') && level < 1
      ? 'Still in security white and blue. '
      : '';
  const scrap = p.grounding.includes('term.scrap')
    ? 'Banked as Scrap only if you get out.'
    : '';
  const n = shortName(e.name);
  return {
    name,
    text: `${ucFirst(part)} torn from ${article(n)} ${n}. ${whatItIs(e, level)}. ${gov}${scrap}`.trim(),
  };
}

const BARKS = {
  place: [
    (n) => `Lost visual in ${n}. Resume sweep.`,
    (n) => `All units: target dark in ${n}.`,
    (n) => `Seal ${n}. Scan every exit.`,
  ],
  enemy: [
    (n) => `${n} unit, hold. Await thermal.`,
    (n) => `Command to ${n}: report last contact.`,
    (n) => `${n} team, widen the arc.`,
    (n) => `Thermal is cold. ${n}s, fan out.`,
  ],
};
function barkLine(p, lore, i, level) {
  const e = lore[p.target],
    pool = BARKS[e.type] || BARKS.place;
  const n = callName(e);
  return { text: pool[(i + level) % pool.length](n) };
}

export function lore_writer({
  brief,
  plan,
  lore,
  findings = [],
  previous = [],
}) {
  const slug = brief.request_id.replace(/^\d{4}-\d{2}-\d{2}-/, '');
  const fix = new Map(); // line id -> how hard to revise
  for (const f of findings) fix.set(f.line, (fix.get(f.line) || 0) + 1);
  const lines = plan.lines.map((p, i) => {
    const id = `${brief.kind}.${slug}.${i + 1}`;
    const prev = previous.find((l) => l.id === id);
    if (prev && !fix.has(id)) return prev; // keep clean lines word for word
    const level = (prev?._level ?? -1) + 1 + (fix.get(id) > 1 ? 1 : 0);
    const out =
      brief.kind === 'item'
        ? itemLine(p, lore, level)
        : barkLine(p, lore, i, level);
    return {
      id,
      ...(out.name ? { name: out.name } : {}),
      speaker: brief.speaker || '',
      context:
        brief.kind === 'item'
          ? `Salvage card: ${out.name}`
          : brief.context || '',
      text: out.text,
      grounded_in: p.grounding,
      _level: level,
    };
  });
  return { lines };
}

// ---------- narrative check (model part: what the code checks miss) ----------
// Sameness: two lines that open the same way, or end on the same four words, read as one template.
export function narrative_check({ lines }) {
  const findings = [],
    opens = new Map(),
    ends = new Map();
  const words = (t) =>
    t
      .toLowerCase()
      .replace(/[^\w\s]/g, '')
      .split(/\s+/)
      .filter(Boolean);
  for (const l of lines) {
    const w = words(l.text),
      open = w.slice(0, 2).join(' '),
      end = w.slice(-4).join(' ');
    if (opens.has(open))
      findings.push({
        line: l.id,
        severity: 'low',
        kind: 'tone',
        title: `Same opening as ${opens.get(open)}`,
        fix: 'Vary the opening words.',
      });
    else if (w.length > 6 ? false : ends.has(end))
      findings.push({
        line: l.id,
        severity: 'low',
        kind: 'tone',
        title: `Same shape as ${ends.get(end)}`,
        fix: 'Use a different line shape.',
      });
    if (!opens.has(open)) opens.set(open, l.id);
    if (!ends.has(end)) ends.set(end, l.id);
  }
  return { findings };
}
