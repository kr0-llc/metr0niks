#!/usr/bin/env node
// git merge driver "hlprotocol" for unity/Assets/Hardlight/Net/HlBuild.cs (.gitattributes): a normal three-way merge, then every
// conflict whose two sides are each one `Protocol = N;` line is settled with the higher number (that side's whole line, comment
// included). Any other conflict stays, with markers, and the merge stops as usual. Args: %O %A %B (base, ours -> result, theirs).
import { readFileSync, writeFileSync } from 'node:fs';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import { resolve } from 'node:path';

const PROTO = /\bProtocol\s*=\s*(\d+)\s*;/;
// Pure: settle protocol-only conflict hunks in merged text; returns { text, left } (left = conflicts still open).
export function settle(text) {
  let left = 0;
  const out = text.replace(/^<<<<<<< [^\n]*\n([\s\S]*?)^(?:\|\|\|\|\|\|\| [^\n]*\n[\s\S]*?)?=======\n([\s\S]*?)^>>>>>>> [^\n]*\n/gm, (all, a, b) => {
    const la = a.split('\n').filter(Boolean), lb = b.split('\n').filter(Boolean);
    if (la.length === 1 && lb.length === 1 && PROTO.test(la[0]) && PROTO.test(lb[0])) return (+la[0].match(PROTO)[1] >= +lb[0].match(PROTO)[1] ? la[0] : lb[0]) + '\n';
    left++; return all;
  });
  return { text: out, left };
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const [base, ours, theirs] = process.argv.slice(2);
  const r = spawnSync('git', ['merge-file', '-p', '-L', 'ours', '-L', 'base', '-L', 'theirs', ours, base, theirs], { encoding: 'utf8', maxBuffer: 1 << 26 });
  if (r.status < 0 || r.status == null) process.exit(2);
  const { text, left } = settle(r.stdout);
  writeFileSync(ours, text);
  if (r.status > 0 && left === 0) console.error('hlprotocol: both sides bumped the protocol; kept the higher number');
  process.exit(left ? 1 : 0);
}
