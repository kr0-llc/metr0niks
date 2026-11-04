// npm test: the deterministic critic (generate 5, keep 3), NPC profiles, relationship flags and the context pack.
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { ROOT, checkLore, npcProfile, relationsOf } from '../../tools/rag/lib.mjs';
import { check, select, loreDb, lengthLimits, toYaml } from '../../tools/rag/critic.mjs';
import { parseYamlList } from '../../tools/rag/lib.mjs';
import { contextPack } from '../../tools/rag/context.mjs';

let n = 0;
const t = (name, fn) => { try { fn(); n++; } catch (e) { e.message = `${name}: ${e.message}`; throw e; } };
const db = loreDb();
const line = (o = {}) => ({ id: 'bark.t.1', slot: 's', kind: 'bark', speaker: 'Security', text: 'Contact gone. Widen the sweep.', grounded_in: ['faction.government', 'enemy.riot-drone'], ...o });

t('a clean line passes with the shape kr0 asked for', () => assert.equal(check(line(), db).status, 'pass'));
t('lengths come from lore/style.md', () => { const l = lengthLimits(); assert.equal(l.bark, 8); assert.equal(l.dialogue, 25); });
t('too long fails', () => assert.match(check(line({ text: 'one two three four five six seven eight nine' }), db).reason.join(), /at most 8/));
t('ungrounded and unknown ids fail', () => {
  assert.match(check(line({ grounded_in: [] }), db).reason.join(), /grounded_in is empty/);
  assert.match(check(line({ grounded_in: ['enemy.nope'] }), db).reason.join(), /unknown id enemy.nope/);
});
t('a new proper noun fails; known names and sentence starts do not', () => {
  assert.match(check(line({ text: 'Drone Zorbax wants backup.' }), db).reason.join(), /Zorbax/);
  assert.equal(check(line({ text: 'Lost them. Dao is not answering.', grounded_in: ['char.dao-mandela'] }), db).status, 'pass');
  assert.match(check(line({ text: 'Kx77 is online.' }), db).reason.join(), /Kx77/);
  assert.match(check(line({ text: "Ask Zorbax's crew." }), db).reason.join(), /Zorbax/);
  assert.equal(check(line({ text: 'Contact, 50 m north.' }), db).status, 'pass', 'a distance is not a size');
  assert.equal(check(line({ kind: 'codex', text: "Samples: 'Breathe, pilot.' 'Hush now.'" }), db).status, 'pass', 'quoted sample lines start sentences');
});
t('a size that contradicts the facts fails; the old value does not count', () => {
  const r = check(line({ kind: 'codex', text: 'A 6.6 m hull with four rotors.', grounded_in: ['enemy.riot-drone'] }), db);
  assert.match(r.reason.join(), /states 6.6 m/);
  assert.equal(check(line({ kind: 'codex', text: 'A 5.3 m hull with four rotors.', grounded_in: ['enemy.riot-drone'] }), db).status, 'pass');
});
t('banned phrases and spelling fail', () => {
  assert.match(check(line({ text: 'You are the chosen one.' }), db).reason.join(), /banned/);
  assert.match(check(line({ text: 'Welcome to metroniks.' }), db).reason.join(), /zero/);
});
t('flags must be known and must not clash with the bible', () => {
  assert.match(check(line({ flags: [{ with: 'char.dz33', flag: 'bestie' }] }), db).reason.join(), /not one of/);
  const fake = { ...db, entries: [...db.entries, { path: 'x', fm: { id: 'char.a', type: 'character', relations: [{ rel: 'knows', id: 'char.dz33', flag: 'enemy' }] }, body: '' }] };
  fake.byId = new Map([...db.byId, ['char.a', fake.entries.at(-1)]]);
  assert.match(check(line({ npc: 'char.a', flags: [{ with: 'char.dz33', flag: 'ally' }] }), fake).warnings.join(), /bible has enemy/);
});
t('npc_profile candidates need all four parts', () => assert.match(check(line({ kind: 'npc_profile', text: 'Personality: calm. Speech: slow.', grounded_in: ['char.dz33'] }), db).reason.join(), /needs Behavior/));
t('generate 5, keep 3: fails drop, best 3 per slot, same openings lose', () => {
  const c = [line({ id: 'a' }), line({ id: 'b', text: 'Contact gone. Hold position.' }), line({ id: 'c', text: 'Sweep east. Report.' }),
    line({ id: 'd', text: 'Drone Zorbax sees nothing.' }), line({ id: 'e', text: 'Visual lost. Grid search.' }), line({ id: 'f', slot: 'other' })];
  const rows = select(c, { keep: 3, db });
  const kept = rows.filter(r => r.kept).map(r => r.id);
  assert.deepEqual(kept.sort(), ['a', 'c', 'e', 'f']);
  assert.equal(rows.find(r => r.id === 'd').status, 'fail');
});
t('the critic agent can fail a line the check passed', () => {
  const rows = select([line({ id: 'a' }), line({ id: 'b', text: 'Sweep east. Report.' })], { keep: 3, db, verdicts: [{ id: 'a', status: 'fail', reason: ['contradicts x'] }] });
  assert.equal(rows.find(r => r.id === 'a').kept, false); assert.match(rows.find(r => r.id === 'a').reason.join(), /critic agent: contradicts x/);
});
t('with verdicts, an unreviewed candidate cannot outrank a reviewed one', () => {
  const rows = select([line({ id: 'a' }), line({ id: 'b', text: 'Sweep east. Report.' })], { keep: 1, db, verdicts: [{ id: 'b', status: 'pass', score: 0.2 }] });
  assert.equal(rows.find(r => r.kept).id, 'b');
});
t('kept lines round-trip through YAML', () => {
  assert.equal(parseYamlList(toYaml([line({ text: 'She said "hold" twice.' })]))[0].text, 'She said "hold" twice.');
  const back = parseYamlList(toYaml([{ ...line(), status: 'proposed' }]));
  assert.deepEqual(back[0].grounded_in, ['faction.government', 'enemy.riot-drone']); assert.equal(back[0].text, 'Contact gone. Widen the sweep.');
});
t('candidate batches are not content and not in the RAG', () => {
  const p = path.join(ROOT, 'content/text/_proposed/zz-test.candidates.yaml');
  fs.writeFileSync(p, toYaml([line({ grounded_in: ['enemy.nope'] })]));
  try { assert.equal(checkLore().errors.length, 0); } finally { fs.rmSync(p); }
});

// NPCs
t('voice profile parses labelled bullets and sample lines', () => {
  const p = npcProfile({ fm: { id: 'char.x', name: 'X' }, body: '## Voice\n\n- Personality: calm\n- Speech: slow\n- Behaviour: waits\n- "One."\n\n## Backstory\n\nBorn here.\n' });
  assert.deepEqual([p.personality, p.speech, p.behavior, p.samples.length, p.missing.length], ['calm', 'slow', 'waits', 1, 0]);
});
t('unknown flags are lint errors; incomplete NPCs are warnings', () => {
  const e = { path: 'lore/characters/char.x.md', fm: { id: 'char.x', type: 'character', name: 'X', status: 'proposed', summary: 's', updated: '2026-11-04', relations: [{ rel: 'knows', id: 'char.x', flag: 'bestie' }] }, body: '', bodyLine: 1, hasFrontMatter: true };
  const r = checkLore({ entries: [e], content: [] });
  assert.match(r.errors.join(), /flag bestie/); assert.match(r.warnings.join(), /NPC profile missing/);
});
t('relations are listed both ways', () => {
  const rel = relationsOf('faction.megacorps');
  assert.ok(rel.some(r => r.dir === 'in' && r.other === 'char.dz33'));
});

// Context pack
t('context pack loads world rules, answering sections, art paths and NPC cards', () => {
  const s = contextPack('bark lines for Dz33 when a riot drone loses the crew', { agent: 'lore-writer' });
  for (const re of [/World rules/, /\*\*Banned\*\*/, /enemy\.riot-drone/, /### Art/, /NPC cards/, /Dz33 \(`char\.dz33`/]) assert.match(s, re);
  assert.equal(s, contextPack('bark lines for Dz33 when a riot drone loses the crew', { agent: 'lore-writer' }), 'deterministic');
});
t('visual agents also get the ink palette', () => assert.match(contextPack('police walker sheet', { agent: 'art-director' }), /Ink palette/));
t('the context pack respects --max', () => assert.ok(contextPack('Warden boss fight', { max: 2000 }).length <= 2100));

// Crew wiring
const read = p => fs.readFileSync(path.join(ROOT, p), 'utf8');
t('critic is read-only and routed', () => {
  const f = read('.claude/agents/critic.md'); assert.match(f, /^tools: Read, Grep, Glob, Write, Bash$/m); assert.match(f, /feedback\/synthetic\/critic/);
  assert.match(read('.claude/skills/metr0niks-crew/SKILL.md'), /Generate 5, keep 3/); assert.match(read('.claude/skills/metr0niks-crew/SKILL.md'), /rag:context/);
});
t('npm scripts exist', () => { const s = JSON.parse(read('package.json')).scripts; for (const k of ['rag:context', 'rag:eval', 'lore:npc', 'lore:critic']) assert.ok(s[k], k); });
console.log(`critic-check: ${n} checks pass`);
