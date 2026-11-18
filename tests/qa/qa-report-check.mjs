// npm test: QA reports on disk match tools/schemas/qa-report.schema.json, every file they say they read exists,
// and the headless runner run files carry the fields the persona briefs rely on. Anomaly reports (break-it QA, persona anomaly):
// every bug names its oracle, and a repro scenario it names exists. Only *.json is a report (a plan-mode .md stands alone).
// Last, tests/qa/scenario-check.mjs checks every dev scenario and repro file.
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
const schema = JSON.parse(fs.readFileSync(path.join(ROOT, 'tools/schemas/qa-report.schema.json'), 'utf8'));
const QA = path.join(ROOT, 'feedback/synthetic/qa');
const isObj = v => v && typeof v === 'object' && !Array.isArray(v);

function checkEvidence(ev, at, e) {
  if (!Array.isArray(ev) || !ev.length) return e.push(`${at} needs evidence`);
  ev.forEach((x, j) => {
    if (!isObj(x) || typeof x.path !== 'string' || typeof x.quote !== 'string') e.push(`${at}[${j}] needs path and quote`);
    else if (x.quote.length > 200) e.push(`${at}[${j}] quote over 200 chars`);
  });
}

export function validateQaReport(r, file = 'report', { checkFiles = true } = {}) {
  const e = [], P = schema.properties;
  if (!isObj(r)) return [`${file}: not an object`];
  for (const k of schema.required) if (!(k in r)) e.push(`missing ${k}`);
  for (const k of Object.keys(r)) if (!(k in P)) e.push(`unknown field ${k}`);
  if (!P.persona.enum.includes(r.persona)) e.push(`persona ${r.persona}`);
  if (!new RegExp(P.request_id.pattern).test(r.request_id || '') || !new RegExp('-' + r.persona + '(-run[0-9]+)?$').test(String(r.request_id))) e.push('request_id must be YYYY-MM-DD-<persona>');
  if (!new RegExp(P.date.pattern).test(r.date || '') || !String(r.request_id).startsWith(r.date)) e.push('date must be YYYY-MM-DD and match request_id');
  if (!Array.isArray(r.runs_read) || !r.runs_read.length) e.push('runs_read needs at least one path');
  else if (checkFiles) for (const p of [...r.runs_read, ...(r.other_inputs_read || [])]) if (!fs.existsSync(path.join(ROOT, String(p).replace(/\\/g, '/')))) e.push(`read file does not exist: ${p}`);
  const v = r.verdict;
  if (!isObj(v)) e.push('verdict must be an object');
  else {
    for (const k of ['fun', 'clarity']) if (!Number.isInteger(v[k]) || v[k] < 1 || v[k] > 5) e.push(`verdict.${k} must be an integer 1 to 5`);
    if (!P.verdict.properties.overall.enum.includes(v.overall)) e.push(`verdict.overall ${v.overall}`);
    if ('basis' in v && !P.verdict.properties.basis.enum.includes(v.basis)) e.push(`verdict.basis ${v.basis}`);
  }
  if (typeof r.summary !== 'string' || r.summary.length > 400) e.push('summary missing or over 400 chars');
  const list = (k, max, idRe, req) => {
    if (!Array.isArray(r[k])) return e.push(`${k} must be a list`);
    if (r[k].length > max) e.push(`more than ${max} ${k}`);
    const ids = new Set();
    r[k].forEach((x, i) => {
      const at = `${k}[${i}]`;
      if (!isObj(x)) return e.push(`${at} not an object`);
      for (const f of req) if (!(f in x)) e.push(`${at} missing ${f}`);
      if (!idRe.test(x.id || '')) e.push(`${at} id ${x.id}`);
      if (ids.has(x.id)) e.push(`${at} duplicate id ${x.id}`); ids.add(x.id);
      checkEvidence(x.evidence, `${at}.evidence`, e);
      if (k === 'bugs') {
        if (!['high', 'medium', 'low'].includes(x.severity)) e.push(`${at} severity ${x.severity}`);
        if (typeof x.title !== 'string' || x.title.length > 120) e.push(`${at} title missing or too long`);
        if (!Array.isArray(x.repro) || !x.repro.length) e.push(`${at} needs a repro`);
        const B = schema.properties.bugs.items.properties;
        if ('routes_to' in x && !B.routes_to.enum.includes(x.routes_to)) e.push(`${at} routes_to ${x.routes_to}`);
        if ('oracle' in x && !B.oracle.enum.includes(x.oracle)) e.push(`${at} oracle ${x.oracle}`);
        if (r.persona === 'anomaly' && !('oracle' in x)) e.push(`${at} needs an oracle (anomaly report)`);
        if ('repro_scenario' in x) {
          if (!new RegExp(B.repro_scenario.pattern).test(String(x.repro_scenario))) e.push(`${at} repro_scenario must be feedback/synthetic/qa/repro/<date>-QA-n.json`);
          else if (checkFiles && !fs.existsSync(path.join(ROOT, x.repro_scenario))) e.push(`${at} repro_scenario does not exist: ${x.repro_scenario}`);
        }
      }
    });
  };
  list('bugs', 15, /^QA-\d+$/, schema.properties.bugs.items.required);
  list('ux_confusions', 10, /^UX-\d+$/, schema.properties.ux_confusions.items.required);
  for (const k of ['best_moment', 'worst_moment']) {
    if (!isObj(r[k]) || typeof r[k].what !== 'string') e.push(`${k} needs what`); else checkEvidence(r[k].evidence, `${k}.evidence`, e);
  }
  if (!Array.isArray(r.top_fixes) || r.top_fixes.length !== 3) e.push('top_fixes must have exactly 3 items');
  else r.top_fixes.forEach((f, i) => {
    if (!isObj(f) || !f.fix || !f.why) e.push(`top_fixes[${i}] needs fix and why`);
    else if (!['architect', 'implementer', 'juicer', 'kr0'].includes(f.routes_to)) e.push(`top_fixes[${i}] routes_to ${f.routes_to}`);
  });
  if (!Array.isArray(r.not_checked)) e.push('not_checked must be a list');
  return e.map(m => `${file}: ${m}`);
}

let n = 0; const t = (name, fn) => { fn(); n++; };

// Every report on disk is valid, named by request_id, under 50 KB, with a Markdown twin of at most 80 lines.
if (fs.existsSync(QA)) {
  for (const f of fs.readdirSync(QA).filter(f => f.endsWith('.json'))) {
    t(`qa/${f}`, () => {
      const p = path.join(QA, f), raw = fs.readFileSync(p, 'utf8');
      assert.ok(raw.length <= 50 * 1024, `${f} over 50 KB`);
      const r = JSON.parse(raw);
      assert.deepEqual(validateQaReport(r, `qa/${f}`), []);
      assert.equal(`${r.request_id}.json`, f, `${f} must be named by request_id`);
      const md = p.replace(/\.json$/, '.md');
      assert.ok(fs.existsSync(md), `${f} has no Markdown summary`);
      assert.ok(fs.readFileSync(md, 'utf8').split('\n').length <= (r.persona === 'playtester' ? 120 : 80), `${path.basename(md)} over its line limit`);
    });
  }
}

// Every run file from the headless runner has the fields the briefs ask readers to use, and no sim exception.
const RUN_KEYS = ['persona', 'seed', 'level', 'outcome', 'durationSec', 'timeToFirstContactSec', 'longestQuietGapSec', 'deaths', 'damageTakenBySource', 'kills', 'ring', 'scrap',
  'pods', 'bandwidth', 'powers', 'heatLockouts', 'waves', 'events', 'feelTiming', 'stateHash', 'exception'];
const RUNS = path.join(QA, 'runs');
if (fs.existsSync(RUNS)) {
  for (const f of fs.readdirSync(RUNS).filter(f => f.endsWith('.json'))) {
    t(`qa/runs/${f}`, () => {
      const r = JSON.parse(fs.readFileSync(path.join(RUNS, f), 'utf8'));
      for (const k of RUN_KEYS) assert.ok(k in r, `${f} missing ${k}`);
      assert.equal(f, `${r.persona}-${r.seed}-L${r.level}.json`, `${f} must be named persona-seed-Llevel`);
      assert.equal(r.exception, null, `${f}: sim exception ${r.exception}`);
    });
  }
}

// The validator catches what it should.
const good = {
  persona: 'rookie', request_id: '2026-11-02-rookie', date: '2026-11-02', runs_read: ['tools/qa/README.md'], other_inputs_read: [],
  verdict: { fun: 3, clarity: 2, overall: 'concerns', basis: 'numbers' }, summary: 'Slow start.',
  bugs: [{ id: 'QA-1', severity: 'medium', title: 'No first contact for 20 s', repro: ['rookie seed 4 L1'], evidence: [{ path: 'tools/qa/README.md', quote: 'timeToFirstContactSec' }] }],
  ux_confusions: [{ id: 'UX-1', where: 'Extract prompt', what: 'Missed by the timer', evidence: [{ path: 'tools/qa/README.md', quote: 'extractPrompt' }] }],
  best_moment: { what: 'First Perfect', evidence: [{ path: 'tools/qa/README.md', quote: 'perfectRate' }] },
  worst_moment: { what: 'Dying wave 1', evidence: [{ path: 'tools/qa/README.md', quote: 'deaths' }] },
  top_fixes: [1, 2, 3].map(i => ({ fix: `fix ${i}`, why: 'because', routes_to: 'architect' })), not_checked: [],
};
const clone = () => JSON.parse(JSON.stringify(good));
t('a good report passes', () => assert.deepEqual(validateQaReport(good, 'good', { checkFiles: false }), []));
t('fun must be 1 to 5', () => { const r = clone(); r.verdict.fun = 6; assert.match(validateQaReport(r, 'x', { checkFiles: false }).join(), /verdict.fun/); });
t('exactly three top fixes', () => { const r = clone(); r.top_fixes.pop(); assert.match(validateQaReport(r, 'x', { checkFiles: false }).join(), /exactly 3/); });
t('a bug needs a repro and evidence', () => { const r = clone(); r.bugs[0].repro = []; r.bugs[0].evidence = []; assert.match(validateQaReport(r, 'x', { checkFiles: false }).join(), /needs evidence[\s\S]*needs a repro/); });
t('a file it says it read must exist', () => { const r = clone(); r.runs_read = ['feedback/synthetic/qa/runs/none.json']; assert.match(validateQaReport(r).join(), /does not exist/); });
t('request_id carries the date and persona', () => { const r = clone(); r.request_id = '2026-11-02-coop'; assert.match(validateQaReport(r, 'x', { checkFiles: false }).join(), /request_id/); });
const anomaly = () => { const r = clone(); r.persona = 'anomaly'; r.request_id = '2026-11-18-anomaly'; r.date = '2026-11-18'; r.bugs[0].oracle = 'softlock'; r.bugs[0].routes_to = 'exploit-hunter'; return r; };
t('an anomaly report with an oracle passes', () => assert.deepEqual(validateQaReport(anomaly(), 'x', { checkFiles: false }), []));
t('an anomaly bug needs an oracle', () => { const r = anomaly(); delete r.bugs[0].oracle; assert.match(validateQaReport(r, 'x', { checkFiles: false }).join(), /needs an oracle/); });
t('an oracle is one of the six', () => { const r = anomaly(); r.bugs[0].oracle = 'vibes'; assert.match(validateQaReport(r, 'x', { checkFiles: false }).join(), /oracle vibes/); });
t('a repro scenario lives in qa/repro and exists', () => {
  const r = anomaly(); r.bugs[0].repro_scenario = 'tmp/x.json'; assert.match(validateQaReport(r, 'x', { checkFiles: false }).join(), /repro_scenario must be/);
  r.bugs[0].repro_scenario = 'feedback/synthetic/qa/repro/2026-11-18-QA-999.json'; assert.match(validateQaReport(r, 'x', { checkFiles: true, }).join(), /repro_scenario does not exist/);
});
console.log(`qa-report-check: ${n} checks pass`);

await import('./scenario-check.mjs');
