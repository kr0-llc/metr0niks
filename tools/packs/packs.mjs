#!/usr/bin/env node
// Shared packs (README.md). One master copy of the git-ignored asset folders, symlinked into the checkouts that need them.
//   npm run packs:link                          link the master into ./unity (this worktree)
//   npm run packs:link -- --project <unity dir> another checkout; --only _DLNK,FlatKit; --replace swaps a real copy for a link
//   npm run packs:seed -- --from <unity dir>    copy what the master lacks out of a checkout that has it (never overwrites, never touches the source)
//   npm run packs:status                        what the master holds and what this checkout has
import fs from 'node:fs'; import path from 'node:path'; import { execFileSync } from 'node:child_process';
import { ENTRIES, masterDir, link, state } from './lib.mjs';

const argv = process.argv.slice(2); const cmd = argv[0] || 'status';
const opt = (n) => { const i = argv.indexOf(n); return i >= 0 ? argv[i + 1] : null; };
const unity = path.resolve(opt('--project') || 'unity'); const master = masterDir();
const only = opt('--only') ? opt('--only').split(',') : null;

if (cmd === 'link') {
  if (!fs.existsSync(path.join(unity, 'Assets'))) { console.error(`no Assets folder in ${unity}`); process.exit(2); }
  for (const r of link(unity, { master, only, replace: argv.includes('--replace') })) console.log(`${r.rel.padEnd(28)} ${r.what}`);
} else if (cmd === 'seed') {
  const from = opt('--from'); if (!from) { console.error('--from <unity dir> needed'); process.exit(2); }
  const assets = path.join(path.resolve(from), 'Assets');
  for (const e of ENTRIES) for (const rel of [e, e + '.meta']) {
    const src = path.join(assets, rel), dst = path.join(master, rel);
    if (fs.existsSync(dst)) { console.log(`${rel.padEnd(28)} master has it`); continue; }
    if (!fs.existsSync(src) || fs.lstatSync(src).isSymbolicLink()) { console.log(`${rel.padEnd(28)} not a real copy in the source`); continue; }
    fs.mkdirSync(path.dirname(dst), { recursive: true });
    console.log(`${rel.padEnd(28)} copying...`);
    execFileSync('cp', ['-a', '--reflink=auto', src, dst], { stdio: 'inherit' });
  }
} else {
  console.log(`master ${master}${fs.existsSync(master) ? '' : '  (missing: run packs:seed)'}`);
  for (const e of ENTRIES) console.log(`${e.padEnd(18)} master ${fs.existsSync(path.join(master, e)) ? 'yes' : 'no '}   here ${state(path.join(unity, 'Assets'), master, e)}`);
}
