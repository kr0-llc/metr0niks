// npm run lore:npc -- <char id>   voice profile, backstory and every relationship flag (both ways)
// npm run lore:npc -- --all        one row per character: profile gaps and flags toward everyone else
// --json for machine-readable output (the context pack and the critic use the same functions).
import { loadLore, npcProfile, relationsOf } from './lib.mjs';
const args = process.argv.slice(2), json = args.includes('--json');
const entries = loadLore();
const chars = entries.filter(e => e.fm.type === 'character' && e.fm.status !== 'retired');
const name = id => entries.find(e => e.fm.id === id)?.fm.name || id;

export function npcCard(e) {
  const p = npcProfile(e), rels = relationsOf(e.fm.id, entries);
  const line = r => `- ${r.dir === 'out' ? `${p.name} -> ${name(r.other)}` : `${name(r.other)} -> ${p.name}`} (\`${r.other}\`): ${r.rel}${r.flag ? `, **${r.flag}**` : ', no flag'}${r.note ? `. ${r.note}` : ''}`;
  return [`## ${p.name} (\`${p.id}\`, ${p.status})`, p.summary,
    `- Personality: ${p.personality || '(missing)'}`, `- Speech: ${p.speech || '(missing)'}`, `- Behavior: ${p.behavior || '(missing)'}`,
    p.samples.length ? `- Sample lines: ${p.samples.join(' ')}` : '- Sample lines: (none)',
    `- Backstory: ${p.backstory ? p.backstory.replace(/\s+/g, ' ') : '(missing)'}`,
    'Relationships:', ...(rels.length ? rels.map(line) : ['- (none)'])].join('\n');
}

if (process.argv[1]?.endsWith('npc.mjs')) {
  const id = args.find(a => !a.startsWith('--'));
  if (args.includes('--all')) {
    if (json) console.log(JSON.stringify(chars.map(e => ({ ...npcProfile(e), relations: relationsOf(e.fm.id, entries) })), null, 2));
    else for (const e of chars) console.log(npcCard(e) + '\n');
  } else if (id) {
    const e = chars.find(x => x.fm.id === id);
    if (!e) { console.error(`no character ${id}. Characters: ${chars.map(c => c.fm.id).join(', ')}`); process.exit(1); }
    console.log(json ? JSON.stringify({ ...npcProfile(e), relations: relationsOf(id, entries) }, null, 2) : npcCard(e));
  } else { console.error('usage: npm run lore:npc -- <char id> | --all [--json]'); process.exit(2); }
}
