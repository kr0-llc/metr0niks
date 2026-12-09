// tools/tune/apply.mjs: rewrites a literal, keeps the suffix, refuses an expression and a stale old, a dry run writes nothing. Uses temp copies, never the real source.
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { rewrite, run, mask, alsoMoves } from '../../tools/tune/apply.mjs';

let fails = 0;
const ok = (c, m) => { if (!c) { fails++; console.error('FAIL ' + m); } };

const SRC = `namespace X {
  public static class T {
    // Gravity = 99f (a comment, not a declaration)
    public const float DashSpeed = 22f, DashTime = 0.4f, DashHeat = 10f;
    public const float DroneSpeed = 2.4f * SpeedK, Wide = /* c */ 5f;
    public int ComboMax = 4;
    public float Hot = 1.5f; public const float K = 2f;
  }
}
`;

// rewrite a literal, keep the suffix and the rest of the line
let r = rewrite(SRC, 'T.DashSpeed', 22, 25);
ok(r.ok && r.text.includes('DashSpeed = 25f, DashTime = 0.4f'), 'rewrites a literal and keeps the f suffix');
ok(r.ok && r.line === 4, 'reports the line');
r = rewrite(SRC, 'T.DashTime', 0.4, 0.55);
ok(r.ok && r.text.includes('DashTime = 0.55f,') && r.text.includes('DashSpeed = 22f'), 'second declarator on a line, neighbours untouched');
r = rewrite(SRC, 'T.K', 2, 3);
ok(r.ok && r.text.includes('K = 3f;'), 'integer-looking float keeps f');
r = rewrite(SRC, 'T.Hot', 1.5, 2);
ok(r.ok && r.text.includes('Hot = 2.0f;'), 'a decimal literal stays a decimal');
r = rewrite(SRC, 'T.ComboMax', 4, 6);
ok(r.ok && r.text.includes('ComboMax = 6;'), 'int field has no suffix');
r = rewrite(SRC, 'T.ComboMax', 4, 5.5);
ok(!r.ok && !r.manual, 'int field refuses a fraction');
r = rewrite(SRC, 'T.Wide', 5, 6);
ok(r.ok && r.text.includes('Wide = /* c */ 6f'), 'a comment before the literal is kept');

// refuse an expression (listed as manual)
r = rewrite(SRC, 'T.DroneSpeed', 15, 16);
ok(!r.ok && r.manual && /expression/.test(r.reason), 'refuses an expression, marks it manual');
// refuse a stale old
r = rewrite(SRC, 'T.DashSpeed', 20, 25);
ok(!r.ok && !r.manual && /stale/.test(r.reason), 'refuses a stale old');
// a comment is not a declaration
r = rewrite(SRC, 'T.Gravity', 99, 1);
ok(!r.ok && /no declaration/.test(r.reason), 'a commented name is not found');
ok(mask(SRC).length === SRC.length, 'mask keeps offsets');

// a derived constant is listed as "also moves"
const DER = `class T { public const float Scale = 1.2f; public const float Radius = 0.5f * Scale, Tall = Scale * 2f; public const float Other = 3f; public bool B = Scale == 1f; }`;
const am = alsoMoves(DER, 'Scale');
ok(am.join() === 'Radius,Tall,B' || am.join() === 'Radius,Tall', 'alsoMoves lists declarations whose initialiser names the symbol: ' + am.join());
ok(!am.includes('Other') && !am.includes('Scale'), 'alsoMoves skips unrelated constants and itself');
ok(alsoMoves(SRC, 'DashSpeed').length === 0, 'alsoMoves is empty for a leaf constant');
{ const t = fs.mkdtempSync(path.join(os.tmpdir(), 'tune-also-')); try {
  fs.writeFileSync(path.join(t, 'D.cs'), DER);
  const o = run({ name: 'd', changes: [{ key: 'MechScale', file: 'D.cs', symbol: 'T.Scale', old: 1.2, new: 1.5 }] }, { root: t, dry: true });
  ok(o.results[0].status === 'ok' && o.results[0].also.includes('Radius'), 'run reports also-moves on the result');
} finally { fs.rmSync(t, { recursive: true, force: true }); } }

// dry run writes nothing; a real run writes; a refusal blocks the write unless --allow-partial (temp copy only)
const tmp = fs.mkdtempSync(path.join(os.tmpdir(), 'tune-apply-'));
try {
  fs.mkdirSync(path.join(tmp, 'src'));
  const f = path.join(tmp, 'src', 'T.cs'); fs.writeFileSync(f, SRC);
  const req = { name: 't', changes: [{ key: 'DashSpeed', file: 'src/T.cs', symbol: 'T.DashSpeed', old: 22, new: 30 }] };
  let o = run(req, { root: tmp, dry: true });
  ok(o.results[0].status === 'ok' && fs.readFileSync(f, 'utf8') === SRC && o.wrote.length === 0, 'dry run writes nothing');
  const bad = { name: 't', changes: [...req.changes, { key: 'DroneSpeed', file: 'src/T.cs', symbol: 'T.DroneSpeed', old: 15, new: 16 }] };
  o = run(bad, { root: tmp });
  ok(o.failed && fs.readFileSync(f, 'utf8') === SRC, 'a refusal writes nothing');
  o = run(bad, { root: tmp, allowPartial: true });
  ok(fs.readFileSync(f, 'utf8').includes('DashSpeed = 30f') && o.wrote.length === 1, '--allow-partial writes the rewritable ones');
  o = run(req, { root: tmp });
  ok(o.results[0].status === 'refused' && /stale/.test(o.results[0].reason), 'a second apply of the same request is stale');
  o = run({ name: 'm', changes: [{ key: 'Wave1.Drones', file: '', symbol: 'manual', old: 2, new: 3 }] }, { root: tmp, dry: true });
  ok(o.results[0].status === 'manual', 'a manual symbol is listed, not rewritten');
  o = run({ name: 'o', changes: [{ key: 'x', file: '../outside.cs', symbol: 'T.x', old: 1, new: 2 }] }, { root: tmp, dry: true });
  ok(o.results[0].status === 'refused', 'a file outside the root is refused');
  ok(run({ changes: 3 }, { root: tmp }).error, 'a malformed request is an error');
} finally { fs.rmSync(tmp, { recursive: true, force: true }); }

if (fails) { console.error(`apply-check: ${fails} failure(s)`); process.exit(1); }
console.log('apply-check: ok');
