// npm test: specialist reports match tools/schemas/specialist-report.schema.json,
// and the agent files keep the tool limits their hard rules depend on.
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
const schema = JSON.parse(fs.readFileSync(path.join(ROOT, 'tools/schemas/specialist-report.schema.json'), 'utf8'));
const AGENTS = schema.properties.agent.enum;
const PREFIX = { 'exploit-hunter': 'EX', 'narrative-consistency': 'NC', 'game-feel': 'GF' };

export function validateReport(r, file = 'report') {
  const e = [], P = schema.properties, F = P.findings.items.properties;
  const isObj = v => v && typeof v === 'object' && !Array.isArray(v);
  if (!isObj(r)) return [`${file}: not an object`];
  for (const k of schema.required) if (!(k in r)) e.push(`missing ${k}`);
  for (const k of Object.keys(r)) if (!(k in P)) e.push(`unknown field ${k}`);
  if (!AGENTS.includes(r.agent)) e.push(`agent ${r.agent}`);
  if (!new RegExp(P.request_id.pattern).test(r.request_id || '')) e.push('request_id must be YYYY-MM-DD-slug');
  if (!new RegExp(P.date.pattern).test(r.date || '')) e.push('date must be YYYY-MM-DD');
  if (!P.mode.enum.includes(r.mode)) e.push(`mode ${r.mode}`);
  if (!P.verdict.enum.includes(r.verdict)) e.push(`verdict ${r.verdict}`);
  if (typeof r.summary !== 'string' || r.summary.length > P.summary.maxLength) e.push('summary missing or over 400 chars');
  if (!Array.isArray(r.inputs_read) || !r.inputs_read.length || r.inputs_read.some(i => !i || typeof i.path !== 'string')) e.push('inputs_read needs at least one {path}');
  if (!Array.isArray(r.not_checked)) e.push('not_checked must be a list');
  const findings = Array.isArray(r.findings) ? r.findings : (e.push('findings must be a list'), []);
  if (findings.length > P.findings.maxItems) e.push(`more than ${P.findings.maxItems} findings`);
  const ids = new Set(), det = schema['x-details'][r.agent];
  findings.forEach((f, i) => {
    const at = `findings[${i}]`;
    if (!isObj(f)) { e.push(`${at} not an object`); return; }
    for (const k of P.findings.items.required) if (!(k in f)) e.push(`${at} missing ${k}`);
    for (const k of Object.keys(f)) if (!(k in F)) e.push(`${at} unknown field ${k}`);
    if (!new RegExp(F.id.pattern).test(f.id || '') || (PREFIX[r.agent] && !String(f.id).startsWith(PREFIX[r.agent] + '-'))) e.push(`${at} id ${f.id} must be ${PREFIX[r.agent]}-n`);
    if (ids.has(f.id)) e.push(`${at} duplicate id ${f.id}`); ids.add(f.id);
    if (!F.severity.enum.includes(f.severity)) e.push(`${at} severity ${f.severity}`);
    if (!F.routes_to.enum.includes(f.routes_to)) e.push(`${at} routes_to ${f.routes_to}`);
    if (typeof f.title !== 'string' || f.title.length > F.title.maxLength) e.push(`${at} title missing or too long`);
    if (!Array.isArray(f.evidence) || !f.evidence.length) e.push(`${at} needs evidence`);
    else f.evidence.forEach((ev, j) => {
      if (!ev || typeof ev.path !== 'string' || typeof ev.quote !== 'string') e.push(`${at}.evidence[${j}] needs path and quote`);
      else if (ev.quote.length > 200) e.push(`${at}.evidence[${j}] quote over 200 chars`);
    });
    if (det && isObj(f.details)) {
      for (const k of det.required) if (!(k in f.details)) e.push(`${at}.details missing ${k}`);
      for (const [k, allowed] of Object.entries(det.enums)) if (k in f.details && !allowed.includes(f.details[k])) e.push(`${at}.details.${k} ${f.details[k]}`);
    } else if (!isObj(f.details)) e.push(`${at} details must be an object`);
  });
  if (r.agent === 'exploit-hunter' && findings.length) {
    const spec = findings.filter(f => f.details && f.details.confidence === 'speculative').length;
    if (spec * 3 > findings.length) e.push('speculative findings over a third of the report');
  }
  if (r.agent === 'game-feel' && r.mode === 'build' && r.verdict === 'pass' && findings.every(f => f.details && f.details.basis === 'on_paper') && findings.length) e.push('an on_paper build report cannot pass');
  return e.map(m => `${file}: ${m}`);
}

let n = 0; const t = (name, fn) => { fn(); n++; };

// Every report on disk is valid, is under 50 KB, and has its Markdown twin under 80 lines.
for (const agent of AGENTS) {
  const dir = path.join(ROOT, 'feedback/synthetic', agent);
  if (!fs.existsSync(dir)) continue;
  for (const f of fs.readdirSync(dir).filter(f => f.endsWith('.json'))) {
    t(`${agent}/${f}`, () => {
      const p = path.join(dir, f), raw = fs.readFileSync(p, 'utf8');
      assert.ok(raw.length <= 50 * 1024, `${f} over 50 KB`);
      const r = JSON.parse(raw);
      assert.deepEqual(validateReport(r, `${agent}/${f}`), []);
      assert.equal(r.agent, agent, `${f} is in the wrong folder`);
      assert.equal(`${r.request_id}.json`, f, `${f} must be named by request_id`);
      const md = p.replace(/\.json$/, '.md');
      assert.ok(fs.existsSync(md), `${f} has no Markdown summary`);
      assert.ok(fs.readFileSync(md, 'utf8').split('\n').length <= 80, `${path.basename(md)} over 80 lines`);
    });
  }
}

// The validator catches what it should.
const good = {
  agent: 'exploit-hunter', request_id: '2026-11-02-sample', date: '2026-11-02', mode: 'plan',
  inputs_read: [{ path: 'design/gdd.md' }], verdict: 'concerns', summary: 'One loop.', not_checked: [],
  findings: [{ id: 'EX-1', severity: 'high', title: 'Overtime scrap loop', routes_to: 'architect', recommendation: 'Cap it.',
    evidence: [{ path: 'design/gdd.md', line: 33, quote: 'push into Overtime for more' }],
    details: { exploit_class: 'resource_loop', rule_refs: ['GDD-D37'], repro: ['1. Clear wave 5'], payoff: { metric: 'scrap_per_min', intended: 40, exploit: 90 }, proof: 'on_paper', confidence: 'likely', counterplay: 'none' } }],
};
const clone = () => JSON.parse(JSON.stringify(good));
t('a good report passes', () => assert.deepEqual(validateReport(good), []));
t('a finding needs evidence', () => { const r = clone(); r.findings[0].evidence = []; assert.match(validateReport(r).join(), /needs evidence/); });
t('quotes are at most 200 chars', () => { const r = clone(); r.findings[0].evidence[0].quote = 'x'.repeat(201); assert.match(validateReport(r).join(), /quote over 200/); });
t('ids carry the agent prefix', () => { const r = clone(); r.findings[0].id = 'GF-1'; assert.match(validateReport(r).join(), /must be EX-n/); });
t('agent detail fields are required', () => { const r = clone(); delete r.findings[0].details.payoff; assert.match(validateReport(r).join(), /details missing payoff/); });
t('at most 20 findings', () => { const r = clone(); r.findings = Array.from({ length: 21 }, (_, i) => ({ ...good.findings[0], id: `EX-${i + 1}` })); assert.match(validateReport(r).join(), /more than 20/); });
t('speculative at most a third', () => { const r = clone(); r.findings[0].details.confidence = 'speculative'; assert.match(validateReport(r).join(), /speculative/); });
t('unknown verdict fails', () => { const r = clone(); r.verdict = 'ok'; assert.match(validateReport(r).join(), /verdict ok/); });

// Agent files keep the limits the hard rules rely on.
const front = f => {
  const m = fs.readFileSync(path.join(ROOT, '.claude/agents', f), 'utf8').replace(/\r\n/g, '\n').match(/^---\n([\s\S]*?)\n---/);
  return Object.fromEntries(m[1].split('\n').map(l => l.match(/^(\w+):\s*(.*)$/)).filter(Boolean).map(x => [x[1], x[2]]));
};
const tools = f => (front(f).tools || '').split(',').map(s => s.trim()).filter(Boolean);
for (const f of fs.readdirSync(path.join(ROOT, '.claude/agents')).filter(f => f.endsWith('.md'))) {
  t(`${f} name matches file`, () => assert.equal(front(f).name, f.replace(/\.md$/, '')));
}
for (const a of [...AGENTS, 'lore-writer']) {
  t(`${a} cannot Edit and has a tool list`, () => { const tl = tools(`${a}.md`); assert.ok(tl.length, `${a} must list tools`); assert.ok(!tl.includes('Edit') && !tl.includes('NotebookEdit') && !tl.includes('Agent'), tl.join()); });
}
t('juicer may edit views but is barred from Sim/', () => { assert.ok(tools('juicer.md').includes('Edit')); const b = fs.readFileSync(path.join(ROOT, '.claude/agents/juicer.md'), 'utf8'); assert.match(b, /git diff -- unity\/Assets\/Hardlight\/Sim unity\/Assets\/Core \| sha1sum/); assert.ok(!tools('juicer.md').includes('Agent')); });
t('game-feel has no Bash', () => assert.ok(!tools('game-feel.md').includes('Bash')));
// The crew runbook, CLAUDE.md and the agent files stay in step.
const read = p => fs.readFileSync(path.join(ROOT, p), 'utf8').replace(/\r\n/g, '\n');
const agentNames = fs.readdirSync(path.join(ROOT, '.claude/agents')).filter(f => f.endsWith('.md')).map(f => f.replace(/\.md$/, ''));
const crew = read('.claude/skills/metr0niks-crew/SKILL.md'), claude = read('CLAUDE.md');
t('crew skill has front matter named metr0niks-crew', () => assert.match(crew, /^---\nname: metr0niks-crew\n/));
t('CLAUDE.md makes the crew the default and stays under 100 lines', () => { assert.match(claude, /metr0niks-crew/); assert.ok(claude.split('\n').length <= 100); });
for (const a of agentNames) {
  t(`${a} is in the CLAUDE.md team table`, () => assert.match(claude, new RegExp(`^\\| ${a} \\|`, 'm')));
  t(`${a} is routed by the crew skill`, () => assert.ok(crew.includes(a), `${a} missing from the crew skill`));
  t(`${a} points to the crew skill and keeps its tool limit in the cloud`, () => { const b = read(`.claude/agents/${a}.md`); assert.match(b, /## Crew/); assert.match(b, /metr0niks-crew/); });
}
t('crew skill says how to launch agents in cloud threads', () => { assert.match(crew, /general-purpose/); assert.match(crew, /tools are limited to/); });
console.log(`report-check: ${n} checks pass`);
