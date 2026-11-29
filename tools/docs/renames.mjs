// Rename guard: a push that deletes, moves or renames a path must fix the rules docs that still name it.
// Usage: npm run docs:renames -- [<base ref>]   (default origin/main; if HEAD is the base, the last commit is checked)
// Node only, no dependencies. See tools/docs/README.md.
import fs from 'node:fs';
import path from 'node:path';
import { execFileSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', '..');
const SKILLS = ['metr0niks-crew', 'metr0niks-unity', 'metr0niks-blender', 'rag-eval'];
const BOARD_SECTIONS = ['Goal', 'Next for the crew', 'Open for kr0'];

// Parse `git diff --name-status -M` text into paths that went away. Pure.
export function parseNameStatus(text) {
  const gone = [];                       // { from, to|null }
  for (const line of text.split('\n')) {
    if (!line.trim()) continue;
    const cols = line.split('\t');
    const code = cols[0][0];
    if (code === 'D' && cols[1]) gone.push({ from: cols[1], to: null });
    else if (code === 'R' && cols[1] && cols[2]) gone.push({ from: cols[1], to: cols[2] });
  }
  return gone;
}

// Add parent folders of gone paths that no longer exist. `exists(rel)` says whether a path is in HEAD. Pure.
export function withParents(gone, exists) {
  const out = new Map();
  for (const g of gone) out.set(g.from, g.to);
  for (const g of gone) {
    const parts = g.from.split('/');
    for (let i = parts.length - 1; i >= 1; i--) {
      const dir = parts.slice(0, i).join('/');
      if (out.has(dir) || exists(dir)) continue;
      let now = null;
      if (g.to) {
        const rest = parts.slice(i).join('/');
        if (g.to.endsWith('/' + rest)) now = g.to.slice(0, g.to.length - rest.length - 1);
      }
      out.set(dir, now);
    }
  }
  return [...out].map(([from, to]) => ({ from, to }));
}

function escapeRe(s) { return s.replace(/[.*+?^${}()|[\]\\]/g, '\\$&'); }

// Does `line` name `old` as a whole path (or a folder prefix of one)? Pure.
export function namesPath(line, old) {
  return new RegExp(`(?<![\\w./-])${escapeRe(old)}(?![\\w-]|\\.\\w)`).test(line);
}

export function findHits(docs, gone) {
  const hits = [];
  for (const d of docs) {
    for (const [n, line] of d.lines) {
      for (const g of gone) {
        if (namesPath(line, g.from)) hits.push(`${d.rel}:${n}  ${g.from}  (now: ${g.to || 'removed'})`);
      }
    }
  }
  return hits;
}

function walkReadmes(dir, out) {
  for (const e of fs.readdirSync(dir, { withFileTypes: true })) {
    if (e.name === 'node_modules' || e.name.startsWith('.')) continue;
    const p = path.join(dir, e.name);
    if (e.isDirectory()) walkReadmes(p, out);
    else if (e.name === 'README.md') out.push(path.relative(ROOT, p));
  }
}

function docFiles() {
  const list = ['CLAUDE.md', 'INDEX.md', 'tools/SERVICES.md', 'review/README.md', 'BOARD.md'];
  for (const f of fs.readdirSync(path.join(ROOT, '.claude/agents'))) if (f.endsWith('.md')) list.push(`.claude/agents/${f}`);
  for (const s of SKILLS) list.push(`.claude/skills/${s}/SKILL.md`);
  walkReadmes(path.join(ROOT, 'tools'), list);
  const protoDir = path.join(ROOT, 'design/prototypes');
  if (fs.existsSync(protoDir)) for (const f of fs.readdirSync(protoDir)) if (f.endsWith('.md')) list.push(`design/prototypes/${f}`);
  return [...new Set(list)].filter((r) => fs.existsSync(path.join(ROOT, r)));
}

function loadDocs() {
  return docFiles().map((rel) => {
    const all = fs.readFileSync(path.join(ROOT, rel), 'utf8').split('\n').map((l, i) => [i + 1, l]);
    if (rel !== 'BOARD.md') return { rel, lines: all };
    let on = false;
    const lines = all.filter(([, l]) => {
      const h = l.match(/^## (.+)$/);
      if (h) on = BOARD_SECTIONS.includes(h[1].trim());
      return on;
    });
    return { rel, lines };
  });
}

const git = (...a) => execFileSync('git', a, { cwd: ROOT, encoding: 'utf8' }).trim();

function diffText(base) {
  let head;
  try { head = git('rev-parse', 'HEAD'); } catch { return ''; }
  let b;
  try { b = git('rev-parse', base); } catch { console.error(`docs:renames: base ref ${base} not found`); process.exit(2); }
  const range = b === head ? ['HEAD~1', 'HEAD'] : [`${base}...HEAD`];
  return execFileSync('git', ['diff', '--name-status', '-M', ...range], { cwd: ROOT, encoding: 'utf8' });
}

if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const base = process.argv[2] || 'origin/main';
  const gone = withParents(parseNameStatus(diffText(base)), (rel) => fs.existsSync(path.join(ROOT, rel)));
  const hits = findHits(loadDocs(), gone);
  if (hits.length) {
    console.error(`docs:renames: ${hits.length} stale reference(s) to moved or removed paths`);
    for (const h of hits) console.error(h);
    console.error('Fix every doc that names the old path in the same commit.');
    process.exit(1);
  }
  console.log(`docs:renames: ${gone.length} moved or removed path(s) since ${base}, no stale references`);
}
