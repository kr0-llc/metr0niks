// npm run lore:get -- <lore id>: prints one entry and every entry or content line that links to it.
import fs from 'node:fs';
import path from 'node:path';
import { ROOT, loadLore, loadContent } from './lib.mjs';
const id = process.argv[2];
if (!id) { console.error('usage: npm run lore:get -- <id>'); process.exit(2); }
const entries = loadLore();
const e = entries.find(x => x.fm.id === id);
if (!e) { console.error(`no entry ${id}`); process.exit(1); }
console.log(`# ${e.path}\n`);
console.log(fs.readFileSync(path.join(ROOT, e.path), 'utf8'));
const back = entries.filter(x => (x.fm.relations || []).some(r => r && r.id === id));
const lines = loadContent().filter(c => (c.grounded_in || []).includes(id));
console.log(`\n## Linked from (${back.length} entries, ${lines.length} content lines)`);
for (const x of back) console.log(`- ${x.fm.id} [${x.fm.status}] ${(x.fm.relations || []).filter(r => r.id === id).map(r => r.rel).join(', ')}`);
for (const c of lines) console.log(`- ${c.path} ${c.id} [${c.status || 'proposed'}]`);
