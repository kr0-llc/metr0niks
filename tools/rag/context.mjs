// npm run rag:context -- "<task>" [--for <agent>] [--k 8] [--art 5] [--ids char.dz33,frame.runner] [--max 14000]
// Builds the RAG context block that goes at the TOP of an agent's prompt, before the task:
//   1. World rules, always: premise, tone, names, voice, lengths, banned (lore/bible.md, lore/style.md);
//      for visual agents also the ink style pillars and palette.
//   2. The sections that answer the task, full text, with path:line and canon/proposed status.
//   3. Art: canon image paths with tags, the reference page, what the image shows; drafts marked not canon.
//   4. NPC cards for every character the task or the hits name: voice profile, backstory, relationship flags.
// Deterministic: the same repo and task give the same block. The crew skill pastes it under "RAG context:".
import fs from 'node:fs';
import path from 'node:path';
import { ROOT, buildChunks, buildIndex, search, loadLore, loadArt } from './lib.mjs';
import { npcCard } from './npc.mjs';

const VISUAL = new Set(['art-director', 'juicer', 'city-planner', 'critic', 'playtester']);
const read = p => fs.readFileSync(path.join(ROOT, p), 'utf8').replace(/\r\n/g, '\n');
const sectionOf = (file, heading) => {
  const m = read(file).match(new RegExp(`^## ${heading}\\s*\\n([\\s\\S]*?)(?=^## |$(?![\\s\\S]))`, 'm'));
  return m ? m[1].trim() : '';
};
const clip = (s, n) => (s.length > n ? s.slice(0, n).replace(/\s+\S*$/, '') + ' …' : s);

export function contextPack(task, { agent = '', k = 8, art = null, ids = [], max = 14000 } = {}) {
  const chunks = buildChunks(), index = buildIndex(chunks), lore = loadLore(), assets = loadArt();
  const visual = VISUAL.has(agent) || /\b(art|sheet|image|concept|model|mesh|look|colou?r|shader|ink)\b/i.test(task);
  if (art === null) art = visual ? 5 : 3;
  const out = [`## RAG context: ${task}`, '',
    'Binding: `canon` lore, rules (GDD/TDD) and `art canon` files. Usable but say so: `proposed` lore, concepts, art under review. Never reference a draft image as canon.', ''];

  out.push('### World rules (always loaded)', '');
  for (const [f, h] of [['lore/bible.md', 'Premise'], ['lore/bible.md', 'Tone'], ['lore/style.md', 'Names'], ['lore/style.md', 'Voice'], ['lore/style.md', 'Lengths'], ['lore/style.md', 'Banned']])
    { const s = sectionOf(f, h); if (s) out.push(`**${h}** (${f}): ${s.replace(/\n+/g, ' ')}`); }
  if (visual) for (const h of ['Pillars', 'Palette']) { const s = sectionOf('art/style/hardlight-ink.md', h); if (s) out.push(`**Ink ${h.toLowerCase()}** (art/style/hardlight-ink.md): ${clip(s.replace(/\n+/g, ' '), 900)}`); }
  out.push('');

  const hits = search(index, task, { k, kinds: ['lore', 'rule', 'prototype', 'style', 'lore-doc', 'content', 'proposal', 'concept', 'decision', 'verdict'] });
  out.push('### Sections that answer the task', '');
  for (const h of hits) {
    const c = h.chunk, tag = c.kind === 'lore' ? `${c.status} ${c.lore_id}` : c.kind;
    out.push(`- [${tag}] ${c.path}:${c.line} ${c.heading || ''}\n  ${clip(c.text.replace(/\s+/g, ' '), 700)}`);
  }
  out.push('');

  const want = new Set(ids);
  for (const h of hits) if (h.chunk.lore_id) want.add(h.chunk.lore_id);
  const artHits = art ? search(index, task, { k: art, kinds: ['art'] }).filter(h => h.chunk.asset_id) : [];
  const forced = assets.filter(a => a.lore_ids.some(id => ids.includes(id)) && !artHits.some(h => h.chunk.asset_id === a.asset_id));
  const artRows = [...artHits.map(h => assets.find(a => a.asset_id === h.chunk.asset_id)), ...forced].filter(Boolean);
  if (artRows.length) {
    out.push('### Art (images to load as reference)', '');
    for (const a of artRows) {
      const canon = a.art_status === 'canon';
      out.push(`- **${a.asset_id} ${a.name}** (${canon ? 'art canon' : `${a.art_status}, NOT canon`}; lore ${a.lore_ids.join(', ') || 'none'}; spec ${a.path})`);
      if (a.canon.length) out.push(`  images: ${a.canon.map(c => (a.canon_tags[c]?.length ? `${c} [${a.canon_tags[c].join(' ')}]` : c)).join(', ')}`);
      else if (a.drafts.length) out.push(`  drafts only (not canon): ${a.drafts.slice(-2).join(', ')}`);
      if (a.reference) out.push(`  reference page: ${a.reference}`);
      if (a.look) out.push(`  shows: ${clip(a.look.replace(/\s+/g, ' '), 400)}`);
      if (a.marks) out.push(`  kr0's marks: ${clip(a.marks.replace(/\s+/g, ' '), 300)}`);
    }
    out.push('');
  }

  const chars = lore.filter(e => e.fm.type === 'character' && e.fm.status !== 'retired');
  const named = chars.filter(e => want.has(e.fm.id) || [e.fm.name, ...(e.fm.aliases || [])].some(n => n && new RegExp(`\\b${String(n).replace(/[.*+?^${}()|[\]\\]/g, '\\$&')}\\b`, 'i').test(task)));
  if (named.length) out.push('### NPC cards (voice, backstory, relationship flags)', '', ...named.map(e => npcCard(e) + '\n'));

  let text = out.join('\n').trimEnd() + '\n';
  if (text.length > max) text = text.slice(0, max).replace(/\n[^\n]*$/, '') + '\n(context cut at --max; run npm run lore:ask for more)\n';
  return text;
}

if (process.argv[1]?.endsWith('context.mjs')) {
  const a = process.argv.slice(2), opt = {}, words = [];
  for (let i = 0; i < a.length; i++) {
    if (a[i] === '--for') opt.agent = a[++i];
    else if (a[i] === '--k') opt.k = Number(a[++i]);
    else if (a[i] === '--art') opt.art = Number(a[++i]);
    else if (a[i] === '--ids') opt.ids = a[++i].split(',');
    else if (a[i] === '--max') opt.max = Number(a[++i]);
    else words.push(a[i]);
  }
  if (!words.length) { console.error('usage: npm run rag:context -- "<task>" [--for <agent>] [--k 8] [--art 5] [--ids a,b] [--max 14000]'); process.exit(2); }
  process.stdout.write(contextPack(words.join(' '), opt));
}
