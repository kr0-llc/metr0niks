// npm test: art/spend.md rows are well formed and each week from cap_starts stays under weekly_cap_cu.
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { ROOT } from '../../tools/rag/lib.mjs';

const SPEC = /^(ASSET-\d{3}|bakeoff|soundtrack|backfill)$/;

export function parseLedger(text) {
  const t = text.replace(/\r\n/g, '\n');
  const capStarts = (t.match(/^cap_starts:\s*(\d{4}-\d{2}-\d{2})\s*$/m) || [])[1];
  const cap = Number((t.match(/^weekly_cap_cu:\s*(\d+)\s*$/m) || [])[1]);
  const rows = t.split('\n').filter(l => /^\|\s*\d{4}-\d{2}-\d{2}\s*\|/.test(l)).map(l => {
    const c = l.split('|').slice(1, -1).map(x => x.trim());
    return { date: c[0], thread: c[1], spec: c[2], model: c[3], cu: Number(c[4]), note: c[5] || '' };
  });
  return { capStarts, cap, rows };
}

export function weekOf(date) { // Monday of the UTC week, as YYYY-MM-DD
  const d = new Date(date + 'T00:00:00Z'); d.setUTCDate(d.getUTCDate() - ((d.getUTCDay() + 6) % 7));
  return d.toISOString().slice(0, 10);
}

export function checkLedger(text, specExists = () => true) {
  const { capStarts, cap, rows } = parseLedger(text), e = [];
  if (!capStarts) e.push('cap_starts: YYYY-MM-DD line missing');
  if (!(cap > 0)) e.push('weekly_cap_cu line missing');
  const weeks = {}, overridden = new Set();
  for (const r of rows) {
    const where = `${r.date} ${r.thread}`;
    if (!Number.isFinite(r.cu) || r.cu < 0) e.push(`${where}: CU is not a number`);
    if (!r.thread || !r.model) e.push(`${where}: thread and model are required`);
    if (!SPEC.test(r.spec)) e.push(`${where}: spec must be ASSET-NNN, bakeoff, soundtrack or backfill`);
    else if (r.spec.startsWith('ASSET') && !specExists(r.spec)) e.push(`${where}: no spec file for ${r.spec}`);
    if (capStarts && r.date >= capStarts) {
      const w = weekOf(r.date); weeks[w] = (weeks[w] || 0) + (r.cu || 0);
      if (/^kr0-ok:/i.test(r.note)) overridden.add(w);
    }
  }
  for (const [w, cu] of Object.entries(weeks)) if (cu > cap && !overridden.has(w)) e.push(`week of ${w}: ${cu} CU is over the ${cap} CU cap (needs a row noted "kr0-ok: ...")`);
  return e;
}

let n = 0; const t = (name, fn) => { fn(); n++; };
const specNames = fs.readdirSync(path.join(ROOT, 'art/specs'));
const ledger = fs.readFileSync(path.join(ROOT, 'art/spend.md'), 'utf8');
t('the ledger on disk is valid', () => assert.deepEqual(checkLedger(ledger, id => specNames.some(f => f.startsWith(id + '-'))), []));
const head = 'cap_starts: 2026-11-07\nweekly_cap_cu: 2000\n';
const row = (d, cu, note = '') => `| ${d} | t | ASSET-001 | m | ${cu} | ${note} |\n`;
t('a week over the cap is refused', () => assert.match(checkLedger(head + row('2026-11-09', 1500) + row('2026-11-12', 600)).join(), /over the 2000 CU cap/));
t('weeks are counted separately and Monday starts a week', () => assert.deepEqual(checkLedger(head + row('2026-11-09', 1500) + row('2026-11-15', 400) + row('2026-11-16', 1900)), []));
t('a kr0-ok note lifts the cap for that week', () => assert.deepEqual(checkLedger(head + row('2026-11-09', 3000, 'kr0-ok: thread msg')), []));
t('history before cap_starts is not capped', () => assert.deepEqual(checkLedger(head + row('2026-11-02', 5862)), []));
t('a bad spec id or CU is refused', () => assert.equal(checkLedger(head + '| 2026-11-09 | t | nope | m | x | |\n').length, 2));
console.log(`spend-check: ${n} passed`);
