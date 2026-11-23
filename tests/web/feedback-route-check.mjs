// tools/web/feedback-route.mjs: pending lists unrouted reports with their text, mark records them once, unknown ids are refused.
import fs from 'node:fs'; import os from 'node:os'; import path from 'node:path';
import { pending, mark, readState } from '../../tools/web/feedback-route.mjs';
import { render } from '../../tools/web/feedback-pull.mjs';
let n = 0; const ok = (c, m) => { if (!c) { console.error('feedback-route-check FAIL: ' + m); process.exit(1); } n++; };
const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'fbroute-'));
for (const [id, t] of [['a1', 'pause click error'], ['b2', 'slider looks weird']]) {
  fs.mkdirSync(path.join(dir, id)); fs.writeFileSync(path.join(dir, id, 'report.md'), render({ id, text: t, build: 'b', surface: 'web', level: 1 }));
}
fs.writeFileSync(path.join(dir, 'b2', 'shot.png'), 'x'); fs.writeFileSync(path.join(dir, 'triage.md'), '# t');
let p = pending(dir);
ok(p.length === 2 && p[0].id === 'a1' && p[0].text === 'pause click error' && p[0].surface === 'web' && p[0].level === '1', 'pending lists reports');
ok(p[0].shot === null && p[1].shot === 'b2/shot.png', 'shot path');
ok(mark(dir, '2026-01-01-triage.md', ['a1'], 'T') === 1 && readState(dir).a1.triage === '2026-01-01-triage.md', 'mark');
p = pending(dir); ok(p.length === 1 && p[0].id === 'b2', 'marked report leaves pending');
let threw = false; try { mark(dir, 't.md', ['nope']); } catch { threw = true; } ok(threw, 'unknown id refused');
threw = false; try { mark(dir, 't.md', ['triage.md']); } catch { threw = true; } ok(threw, 'non-report refused');
ok(pending(path.join(dir, 'missing')).length === 0, 'missing dir');
fs.rmSync(dir, { recursive: true, force: true });
console.log(`feedback-route-check: ${n} checks pass`);
