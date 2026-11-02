// npm run lore:cowrite -- --brief content/text/_proposed/briefs/<id>.yaml [--dry-run] [--model m]
// Gemini drafts lines from a lore-writer brief, grounded in the RAG; output is always proposed.
// Writes content/text/_proposed/<request_id>.yaml, then runs the lore check on it.
import fs from 'node:fs';
import path from 'node:path';
import { ROOT, parseYamlMap, loadLore, buildChunks, buildIndex, search, checkLore, loadContent } from '../rag/lib.mjs';
import { TEXT_MODEL, generate, textOf } from './client.mjs';

export const KINDS = ['dialogue', 'bark', 'quest', 'item', 'codex', 'npc_backstory'];
export const MAX_WORDS = { bark: 8, dialogue: 25, item: 30, quest: 60, codex: 150, npc_backstory: 150 };
export const MAX_LINES = 40;

export function readBrief(text) {
  const b = parseYamlMap(text);
  const errs = [];
  if (!/^\d{4}-\d{2}-\d{2}-[a-z0-9-]+$/.test(b.request_id || '')) errs.push('request_id must be YYYY-MM-DD-slug');
  if (!KINDS.includes(b.kind)) errs.push(`kind must be one of ${KINDS.join(', ')} (lore entries are written by the lore-writer, not Gemini)`);
  if (!b.ask) errs.push('ask is required');
  b.count = Math.min(Number(b.count) || 8, MAX_LINES);
  b.grounding = Array.isArray(b.grounding) ? b.grounding : (b.grounding ? [b.grounding] : []);
  return { brief: b, errors: errs };
}

export function buildContext(brief, entries = loadLore()) {
  const byId = new Map(entries.map(e => [e.fm.id, e]));
  const ids = brief.grounding.filter(g => byId.has(g));
  const queries = brief.grounding.filter(g => !byId.has(g)).concat(brief.ask);
  const idx = buildIndex(buildChunks());
  const hits = queries.flatMap(q => search(idx, q, { k: 5, kinds: ['lore', 'lore-doc', 'rule'] }));
  for (const h of hits) if (h.chunk.lore_id) ids.push(h.chunk.lore_id);
  const uniq = [...new Set(ids)].slice(0, 12);
  const docs = uniq.map(id => { const e = byId.get(id); return `### ${id} (${e.fm.status})\n${e.fm.name}: ${e.fm.summary}\n${e.body.trim()}`; });
  const style = fs.readFileSync(path.join(ROOT, 'lore/style.md'), 'utf8');
  return { ids: uniq, text: `${style}\n\n## Lore entries you may use\n\n${docs.join('\n\n')}` };
}

export function buildRequest(brief, ctx) {
  const rules = [
    'You co-write text for Metr0niks, a co-op mech game. Use only the lore below. Do not invent proper nouns.',
    `Write exactly ${brief.count} ${brief.kind} lines. Each at most ${MAX_WORDS[brief.kind]} words.`,
    'Every line cites the lore ids it relies on in grounded_in, chosen only from: ' + ctx.ids.join(', ') + '.',
    'Avoid sameness: vary openings, rhythm and the concrete detail in each line. No generic filler ("the oatmeal problem").',
    'Write kr0 and Metr0niks with a zero. No real brands, people or cities.',
  ];
  return {
    systemInstruction: { parts: [{ text: rules.join('\n') + '\n\n' + ctx.text }] },
    contents: [{ role: 'user', parts: [{ text: `Ask: ${brief.ask}\nSpeaker: ${brief.speaker || 'any fitting'}\nContext: ${brief.context || 'unspecified'}\nConstraints: ${brief.constraints || 'none'}` }] }],
    generationConfig: {
      temperature: 0.9,
      responseMimeType: 'application/json',
      responseSchema: { type: 'ARRAY', items: { type: 'OBJECT', required: ['speaker', 'text', 'grounded_in'], properties: {
        speaker: { type: 'STRING' }, context: { type: 'STRING' }, text: { type: 'STRING' }, grounded_in: { type: 'ARRAY', items: { type: 'STRING' } } } } },
    },
  };
}

// Turns the model's JSON into proposed lines; drops what breaks a hard rule and says why.
export function toLines(brief, raw, allowedIds, model) {
  let arr; try { arr = JSON.parse(raw); } catch { return { lines: [], dropped: ['response was not JSON'] }; }
  const lines = [], dropped = [], seen = new Set();
  for (const [i, r] of (Array.isArray(arr) ? arr : []).slice(0, brief.count).entries()) {
    const text = String(r.text || '').replace(/\s+/g, ' ').trim();
    const g = (r.grounded_in || []).filter(id => allowedIds.includes(id));
    const words = text.split(' ').filter(Boolean).length;
    if (!text) { dropped.push(`#${i + 1} empty`); continue; }
    if (!g.length) { dropped.push(`#${i + 1} no valid grounded_in`); continue; }
    if (words > MAX_WORDS[brief.kind]) { dropped.push(`#${i + 1} ${words} words`); continue; }
    if (seen.has(text.toLowerCase())) { dropped.push(`#${i + 1} duplicate`); continue; }
    seen.add(text.toLowerCase());
    const slug = brief.request_id.replace(/^\d{4}-\d{2}-\d{2}-/, '');
    lines.push({ id: `${brief.kind}.${slug}.${lines.length + 1}`, kind: brief.kind, speaker: String(r.speaker || brief.speaker || ''),
      context: String(r.context || brief.context || ''), text, grounded_in: g, status: 'proposed', source: `gemini ${model}, ${brief.request_id}` });
  }
  return { lines, dropped };
}

const q = s => JSON.stringify(String(s));
export function toYaml(lines) {
  return lines.map(l => [`- id: ${l.id}`, `  kind: ${l.kind}`, `  speaker: ${q(l.speaker)}`, `  context: ${q(l.context)}`, `  text: ${q(l.text)}`,
    `  grounded_in: [${l.grounded_in.join(', ')}]`, `  status: proposed`, `  source: ${q(l.source)}`].join('\n')).join('\n') + '\n';
}

async function main() {
  const a = process.argv.slice(2), opt = n => { const i = a.indexOf(n); return i >= 0 ? a[i + 1] : null; };
  const briefPath = opt('--brief'), model = opt('--model') || TEXT_MODEL;
  if (!briefPath) { console.error('usage: npm run lore:cowrite -- --brief <file.yaml> [--dry-run] [--model name]'); process.exit(2); }
  const { brief, errors } = readBrief(fs.readFileSync(briefPath, 'utf8'));
  if (errors.length) { console.error(errors.join('\n')); process.exit(2); }
  const ctx = buildContext(brief), req = buildRequest(brief, ctx);
  if (a.includes('--dry-run')) { console.log(JSON.stringify({ model, grounding: ctx.ids, request: req }, null, 2)); return; }
  const out = path.join(ROOT, 'content/text/_proposed', `${brief.request_id}.yaml`);
  if (fs.existsSync(out)) { console.error(`${path.relative(ROOT, out)} exists; pick a new request_id`); process.exit(2); }
  const { lines, dropped } = toLines(brief, textOf(await generate(model, req)), ctx.ids, model);
  if (!lines.length) { console.error('no usable lines:', dropped.join('; ')); process.exit(1); }
  fs.writeFileSync(out, toYaml(lines));
  const { errors: lint } = checkLore({ content: loadContent() });
  console.log(`wrote ${lines.length} lines to ${path.relative(ROOT, out)} (model ${model})`);
  if (dropped.length) console.log('dropped:', dropped.join('; '));
  if (lint.length) { console.log('lore check:\n' + lint.join('\n')); process.exit(1); }
}
if (process.argv[1] && import.meta.url.endsWith(path.basename(process.argv[1]))) main().catch(e => { console.error(e.message); process.exit(1); });
