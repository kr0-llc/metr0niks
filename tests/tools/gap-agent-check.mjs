// npm test: the gap agent (tools/gap) parses the docs, probes code, scores and reads claims as designed.
// Offline and deterministic: no builder, no Unity, no other worktrees.
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { parseBacklog, parseGdd, loadRequirements } from '../../tools/gap/lib/requirements.mjs';
import { probe, derivedProbes } from '../../tools/gap/lib/scan.mjs';
import { expandBraces, normalise, boardClaims, collides } from '../../tools/gap/lib/claims.mjs';
import { priority_score } from '../../tools/gap/lib/score.mjs';
import { scan, parseArgs, writeBrief, ROOT } from '../../tools/gap/gap-agent.mjs';

let n = 0; const ok = (name, fn) => { fn(); n++; };

ok('backlog rows and the split Settings row', () => {
  const md = '## Parts\n\n| Part | Rule | Archive |\n| --- | --- | --- |\n| Arc caster (Arm-R) | Chains | Parts |\n\n## Players and interface\n\n| Item | Rule |\n| --- | --- |\n| Settings | Reduced effects, remappable keys |\n';
  const r = parseBacklog(md, 'b.md');
  assert.deepEqual(r.map((x) => x.id), ['parts-arc-caster', 'players-and-interface-settings-reduced-effects', 'players-and-interface-settings-remappable-keys']);
  assert.equal(r[0].docRef, 'b.md:5'); assert.equal(r[0].expect, 'missing');
  assert.deepEqual(parseGdd('## Overview\n## Combat\n### Heat\n').map((x) => x.id), ['gdd-combat', 'gdd-heat']);
});

ok('probes: present, partial, missing, tests skipped unless asked', () => {
  const files = new Map([['unity/Assets/Hardlight/Runtime/KeyMap.cs', 'class KeyMap {}'], ['unity/Assets/Hardlight/Tests/T.cs', 'class KeyMapTests {}']]);
  const req = { title: 'Remappable keys' };
  assert.equal(probe(req, files, { probes: [{ re: 'class\\s+KeyMap\\b' }] }).status, 'present');
  assert.equal(probe(req, files, { probes: [{ re: 'class\\s+KeyMap\\b' }, { re: 'Nope' }] }).status, 'partial');
  assert.equal(probe(req, files, { probes: [{ re: 'KeyMapTests' }] }).status, 'missing');
  assert.equal(probe(req, files, { probes: [{ re: 'KeyMapTests', tests: true }] }).status, 'present');
  assert.equal(probe(req, files, { probes: [{ re: 'class', path: 'Sim/' }] }).status, 'missing');
  assert.equal(probe(req, files, undefined).guessed, true);
  assert.deepEqual(derivedProbes({ title: 'The Warden' }).map((p) => p.re), ['\\bWarden\\b']);
});

ok('claims: braces, short paths, the shared Tests folder', () => {
  assert.deepEqual(expandBraces('Hardlight/Sim/{Raid,HlTune}.cs'), ['Hardlight/Sim/Raid.cs', 'Hardlight/Sim/HlTune.cs']);
  assert.equal(normalise('Runtime/Ui/X.cs'), 'Hardlight/Runtime/Ui/X.cs');
  assert.equal(normalise('Ui/X.cs'), 'Hardlight/Runtime/Ui/X.cs');
  const c = boardClaims('**Claims.** Implementer: `Hardlight/Sim/{Raid,HlTune}.cs`, `Runtime/Diag/**` (new), `Hardlight/Tests/**`.\nother `Hardlight/Runtime/HlInput.cs`');
  assert.ok(c.has('Hardlight/Sim/Raid.cs') && c.has('Hardlight/Runtime/Diag') && !c.has('Hardlight/Runtime/HlInput.cs'));
  assert.ok(collides('Hardlight/Runtime/Diag/A.cs', 'Hardlight/Runtime/Diag'));
  assert.ok(!collides('Hardlight/Tests/New.cs', 'Hardlight/Tests'));
  assert.ok(collides('Hardlight/Sim/Raid.cs', 'Hardlight/Sim'));
});

ok('priority_score: the order the weights promise', () => {
  const g = (meta, status = 'missing') => ({ status, area: 'Parts', meta });
  const clear = priority_score(g({ value: 3, effort: 'S', touches: ['Hardlight/Runtime/A.cs'] })).score;
  assert.equal(clear, 30);
  assert.equal(priority_score(g({ value: 3, effort: 'S' }, 'present')).score, 0);
  assert.ok(priority_score(g({ value: 3, effort: 'S', touches: ['Hardlight/Runtime/A.cs'] }), { inFlight: new Map([['Hardlight/Runtime/A.cs', 'x']]) }).score < clear / 10);
  assert.equal(priority_score(g({ value: 5, effort: 'S', needs: ['other'], touches: ['a'] }), { statusOf: () => 'missing' }).score, 0);
  assert.ok(priority_score(g({ value: 3, effort: 'S', touches: ['Hardlight/Sim/R.cs'] })).score < clear);
  assert.ok(priority_score(g({ value: 3, effort: 'S', touches: ['Hardlight/Runtime/A.cs'] }, 'partial')).score > clear);
  assert.ok(priority_score(g({ value: 3, effort: 'L', touches: ['Hardlight/Runtime/A.cs'] })).score < clear);
  assert.ok(priority_score(g({ value: 3, effort: 'S' })).score < clear);   // no file plan
});

ok('probes.json only names real requirements and valid regexes', () => {
  const ids = new Set(loadRequirements(ROOT).map((r) => r.id));
  const curated = JSON.parse(readFileSync(new URL('../../tools/gap/probes.json', import.meta.url), 'utf8'));
  for (const [id, c] of Object.entries(curated)) {
    if (id.startsWith('_')) continue;
    assert.ok(ids.has(id), `probes.json: ${id} is not a requirement in the GDD or backlog`);
    for (const p of c.probes || []) new RegExp(p.re);
  }
});

ok('a full scan of the repo runs, sorts and explains', () => {
  const res = scan(ROOT, { worktrees: false, avoid: ['Hardlight/Sim'] });
  assert.ok(res.files > 100 && res.gaps.length > 5);
  for (let i = 1; i < res.gaps.length; i++) assert.ok(res.gaps[i - 1].score >= res.gaps[i].score);
  assert.ok(res.gaps.every((x) => typeof x.why === 'string'));
  assert.ok(writeBrief(res.gaps[0], 1, 'x failed').includes('What failed last time'));
  assert.deepEqual(parseArgs(['--build', 'none', '--avoid', 'a,b']).avoid, ['a', 'b']);
});

console.log(`gap-agent-check: ${n} checks passed`);
