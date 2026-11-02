// npm test: the Gemini co-write path keeps lore rules offline (no network).
import assert from 'node:assert/strict';
import { parseYamlList, checkLore, loadLore } from '../../tools/rag/lib.mjs';
import { readBrief, buildContext, buildRequest, toLines, toYaml, MAX_LINES } from '../../tools/gemini/cowrite.mjs';
import { buildPrompt, findSpec } from '../../tools/gemini/image.mjs';
import fs from 'node:fs';

let n = 0; const t = (name, fn) => { fn(); n++; };
const briefText = 'request_id: 2026-11-02-test-barks\nkind: bark\nask: Security loses sight of a crew mech\ncount: 3\ngrounding:\n  - faction.government\n';
const { brief, errors } = readBrief(briefText);

t('brief parses', () => { assert.deepEqual(errors, []); assert.deepEqual(brief.grounding, ['faction.government']); });
t('count is capped', () => assert.equal(readBrief(briefText.replace('count: 3', 'count: 400')).brief.count, MAX_LINES));
t('lore entries are not a Gemini kind', () => assert.ok(readBrief(briefText.replace('kind: bark', 'kind: lore_entry')).errors.length));
const ctx = buildContext(brief);
t('context includes the grounding entry and style', () => { assert.ok(ctx.ids.includes('faction.government')); assert.match(ctx.text, /writing style/); });
t('request asks for JSON with grounded_in', () => { const r = buildRequest(brief, ctx); assert.equal(r.generationConfig.responseMimeType, 'application/json'); assert.match(r.systemInstruction.parts[0].text, /faction\.government/); });

const raw = JSON.stringify([
  { speaker: 'Security', text: 'Lost visual. Sweep the overpass.', grounded_in: ['faction.government'] },
  { speaker: 'Security', text: 'Contact gone in the rain, check every lamp on the block.', grounded_in: ['faction.government'] },
  { speaker: 'Security', text: 'No trace.', grounded_in: ['faction.made-up'] },
  { speaker: 'Security', text: 'Lost visual. Sweep the overpass.', grounded_in: ['faction.government'] },
]);
const { lines, dropped } = toLines({ ...brief, count: 4 }, raw, ctx.ids, 'test-model');
t('lines over the word limit, ungrounded or duplicated are dropped', () => { assert.equal(lines.length, 1); assert.equal(dropped.length, 3); });
t('output is proposed and passes the lore check', () => {
  const parsed = parseYamlList(toYaml(lines)).map(l => ({ path: 'content/text/_proposed/x.yaml', ...l }));
  assert.equal(parsed[0].status, 'proposed'); assert.deepEqual(parsed[0].grounded_in, ['faction.government']);
  assert.deepEqual(checkLore({ entries: loadLore(), content: parsed }).errors, []);
});
t('quotes and colons survive the YAML round trip', () => {
  const l = [{ ...lines[0], text: 'Unit 4: "hold" the line' }];
  assert.equal(parseYamlList(toYaml(l))[0].text.replace(/\\"/g, '"'), 'Unit 4: "hold" the line');
});
t('image prompt carries the bible palette and a no-text rule', () => {
  const p = buildPrompt(findSpec('ASSET-001'), fs.readFileSync(new URL('../../art/bible.md', import.meta.url), 'utf8'));
  assert.match(p, /#ff4f9a/); assert.match(p, /No text/);
});
t('no key is committed', () => { for (const f of ['client.mjs', 'cowrite.mjs', 'image.mjs']) assert.doesNotMatch(fs.readFileSync(new URL(`../../tools/gemini/${f}`, import.meta.url), 'utf8'), /AIza[0-9A-Za-z_-]{20,}/); });
console.log(`gemini check: ${n} checks pass`);
