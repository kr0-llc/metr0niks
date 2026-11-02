// npm run lore:build: writes the RAG chunks to .cache/rag-index.json (gitignored).
import fs from 'node:fs';
import path from 'node:path';
import { ROOT, buildChunks } from './lib.mjs';
const chunks = buildChunks();
const out = path.join(ROOT, '.cache/rag-index.json');
fs.mkdirSync(path.dirname(out), { recursive: true });
fs.writeFileSync(out, JSON.stringify({ built: new Date().toISOString(), chunks }, null, 0));
const by = chunks.reduce((a, c) => ((a[c.kind] = (a[c.kind] || 0) + 1), a), {});
console.log(`${chunks.length} chunks -> .cache/rag-index.json`, by);
