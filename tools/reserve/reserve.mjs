#!/usr/bin/env node
// npm run reserve -- <gdd|tdd|lore|protocol> ["why"]: hands out the next decision id or protocol number so two threads never take
// the same one. Next = 1 + the highest of origin/main, this checkout and the machine's ledger (~/.local/share/metr0niks-reserve,
// shared by every checkout on kr0-linux, taken under a lock). A cloud thread has no ledger: it gets main's next and a note.
// tools/git/README.md.
import { fileURLToPath } from 'node:url';
import { dirname, join, resolve } from 'node:path';
import { readFileSync, writeFileSync, mkdirSync, openSync, closeSync, unlinkSync, statSync, existsSync } from 'node:fs';
import { spawnSync } from 'node:child_process';
import { homedir } from 'node:os';

const ROOT = resolve(dirname(fileURLToPath(import.meta.url)), '../..');
export const KINDS = {
  gdd: { file: 'decisions/gdd-decisions.md', re: /\bGDD-D(\d+)\b/g, fmt: (n) => `GDD-D${n}` },
  tdd: { file: 'decisions/tdd-decisions.md', re: /\bTDD-D(\d+)\b/g, fmt: (n) => `TDD-D${n}` },
  lore: { file: 'decisions/lore-decisions.md', re: /\bLORE-D(\d+)\b/g, fmt: (n) => `LORE-D${n}` },
  protocol: { file: 'unity/Assets/Hardlight/Net/HlBuild.cs', re: /\bProtocol\s*=\s*(\d+)\s*;/g, fmt: (n) => String(n) },
};
// Pure: the highest number a text holds for a kind (decision logs: row ids only, the first cell of a table row).
export function highest(kind, text) {
  const k = KINDS[kind]; let max = 0;
  const src = kind === 'protocol' ? text : text.split('\n').filter((l) => l.startsWith('| ')).map((l) => l.split('|')[1] || '').join('\n');
  for (const m of src.matchAll(k.re)) max = Math.max(max, +m[1]);
  return max;
}
const git = (args) => spawnSync('git', args, { cwd: ROOT, encoding: 'utf8', maxBuffer: 1 << 26 });

export function main(argv) {
  const kind = argv[0], why = argv.slice(1).join(' ');
  if (!KINDS[kind]) { console.error('usage: npm run reserve -- <gdd|tdd|lore|protocol> ["why"]'); return 2; }
  const k = KINDS[kind];
  git(['fetch', '-q', 'origin', 'main']);
  const onMain = highest(kind, git(['show', `origin/main:${k.file}`]).stdout || '');
  let here = 0; try { here = highest(kind, readFileSync(join(ROOT, k.file), 'utf8')); } catch {}
  const dir = process.env.RESERVE_DIR || join(homedir(), '.local/share/metr0niks-reserve');
  const shared = process.env.RESERVE_DIR || existsSync(join(homedir(), 'Developer/Metr0niks-run-1')) || existsSync(dir);
  let n = Math.max(onMain, here) + 1;
  if (shared) {
    mkdirSync(dir, { recursive: true }); const lock = join(dir, 'lock');
    for (let i = 0; ; i++) {
      try { closeSync(openSync(lock, 'wx')); break; } catch {
        try { if (Date.now() - statSync(lock).mtimeMs > 30e3) unlinkSync(lock); } catch {}
        if (i > 200) { console.error('reserve: ledger lock busy'); return 1; }
        Atomics.wait(new Int32Array(new SharedArrayBuffer(4)), 0, 0, 100);
      }
    }
    try {
      const p = join(dir, 'ledger.json'); let L = {}; try { L = JSON.parse(readFileSync(p, 'utf8')); } catch {}
      const rows = L[kind] || []; n = Math.max(n, 1 + Math.max(0, ...rows.map((r) => r.n)));
      const branch = git(['rev-parse', '--abbrev-ref', 'HEAD']).stdout.trim();
      L[kind] = [...rows, { n, branch, checkout: ROOT, why, at: new Date().toISOString() }].slice(-200);
      writeFileSync(p, JSON.stringify(L, null, 1));
    } finally { try { unlinkSync(lock); } catch {} }
  }
  console.log(k.fmt(n));
  console.error(`reserved ${k.fmt(n)} (main has ${onMain}${shared ? '' : '; no machine ledger here, so another cloud thread may take the same one: check main before you push'})`);
  return 0;
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) process.exit(main(process.argv.slice(2)));
