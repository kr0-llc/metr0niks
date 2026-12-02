// npm run feedback:fixed -- <report id or its last 8 characters>... [--commit <sha>] [--note "what fixed it"]
// Marks reports fixed in feedback/human/web/fixed.json (the Review Desk hides fixed reports and groups). A commit that names a report's
// short id in its message counts as a fix on its own, so most threads never need this: write "kr0 report 1a2b3c4d" in the commit.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const f = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../../feedback/human/web/fixed.json');
const a = process.argv.slice(2), ids = [];
let commit = '', note = '';
for (let i = 0; i < a.length; i++) { if (a[i] === '--commit') commit = a[++i] || ''; else if (a[i] === '--note') note = a[++i] || ''; else ids.push(a[i]); }
if (!ids.length) { console.error('usage: npm run feedback:fixed -- <id>... [--commit <sha>] [--note "text"]'); process.exit(2); }
const j = fs.existsSync(f) ? JSON.parse(fs.readFileSync(f, 'utf8')) : {};
const at = new Date().toISOString();
for (const id of ids) { if (!/^[0-9A-Za-z_-]{6,80}$/.test(id)) { console.error('bad id ' + id); process.exit(2); } j[id] = { at, commit, note }; }
fs.writeFileSync(f, JSON.stringify(Object.fromEntries(Object.keys(j).sort().map(k => [k, j[k]])), null, 2) + '\n');
console.log(`marked ${ids.length} fixed in feedback/human/web/fixed.json`);
