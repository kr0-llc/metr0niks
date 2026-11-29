// Doc drift check: repo paths written in backticks in the rules docs must exist.
// Scans CLAUDE.md, .claude/agents/*.md, the repo's own skills, tools/SERVICES.md, INDEX.md and three BOARD.md sections
// (Goal, Next for the crew, Open for kr0). Node only, no dependencies.
// Deliberate references to missing paths go in tests/tools/doc-paths-allow.txt (one path per line, then " # reason").
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', '..');
const SKILLS = ['metr0niks-crew', 'metr0niks-unity', 'metr0niks-blender', 'rag-eval'];
const BOARD_SECTIONS = ['Goal', 'Next for the crew', 'Open for kr0'];
const RETIRED = ['unity/Assets/Metr0niks'];                       // paths that must not come back
const GENERATED = [/^feedback\//, /^art\/drafts\//, /^tools\/[^/]+\/runs\//];
const SKIP_TOKEN = /[*<>$|(){}]|NNN|YYYY|MMDD|:\/\/|\.\.|…/;      // globs, placeholders, URLs (braces are expanded first)

export function expandBraces(s) {
  const m = s.match(/^(.*?)\{([^{}]*)\}(.*)$/);
  if (!m) return [s];
  return m[2].split(',').flatMap((alt) => expandBraces(m[1] + alt + m[3]));
}

export function candidates(span, top) {
  const out = [];
  for (let word of span.split(/\s+/)) {
    word = word.replace(/^[("'=]+/, '').replace(/[)"',;.]+$/, '');
    if (!word) continue;
    word = word.replace(/#.*$/, '').replace(/:\d+(-\d+)?$/, '');
    if (!word || word.startsWith('~') || word.startsWith('/')) continue;
    const first = word.split('/')[0];
    if (!top.has(first)) continue;
    if (!word.includes('/') && !/\.[A-Za-z0-9]+$/.test(word)) continue;       // a bare folder-like word is not a path claim
    for (const w of expandBraces(word)) {
      if (SKIP_TOKEN.test(w)) continue;
      out.push(w.replace(/\/+$/, ''));
    }
  }
  return out;
}

function loadAllow() {
  const f = path.join(ROOT, 'tests/tools/doc-paths-allow.txt');
  if (!fs.existsSync(f)) return [];
  return fs.readFileSync(f, 'utf8').split('\n').map((l) => l.replace(/\s#.*$/, '').trim()).filter((l) => l && !l.startsWith('#'));
}

function boardLines(text) {
  const keep = [];
  let on = false;
  text.split('\n').forEach((line, i) => {
    const h = line.match(/^## (.+)$/);
    if (h) on = BOARD_SECTIONS.includes(h[1].trim());
    if (on) keep.push([i + 1, line]);
  });
  return keep;
}

export function scan() {
  const top = new Set(fs.readdirSync(ROOT));
  const allow = loadAllow();
  const files = ['CLAUDE.md', 'tools/SERVICES.md', 'INDEX.md', 'BOARD.md'];
  for (const f of fs.readdirSync(path.join(ROOT, '.claude/agents'))) if (f.endsWith('.md')) files.push(`.claude/agents/${f}`);
  for (const s of SKILLS) files.push(`.claude/skills/${s}/SKILL.md`);
  const misses = [];
  let checked = 0;
  for (const rel of files) {
    const text = fs.readFileSync(path.join(ROOT, rel), 'utf8');
    const lines = rel === 'BOARD.md' ? boardLines(text) : text.split('\n').map((l, i) => [i + 1, l]);
    for (const [n, line] of lines) {
      for (const m of line.matchAll(/`([^`\n]+)`/g)) {
        for (const p of candidates(m[1], top)) {
          if (GENERATED.some((re) => re.test(p))) continue;
          checked++;
          if (allow.some((a) => p === a || (a.endsWith('/') && (p + '/').startsWith(a)))) continue;
          const retired = RETIRED.find((r) => p === r || p.startsWith(r + '/'));
          if (retired) { misses.push(`${rel}:${n}  ${p}  (retired path)`); continue; }
          if (!fs.existsSync(path.join(ROOT, p))) misses.push(`${rel}:${n}  ${p}`);
        }
      }
    }
  }
  return { misses, checked };
}

if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const { misses, checked } = scan();
  if (misses.length) {
    console.error(`doc-paths: ${misses.length} missing path(s) of ${checked} checked`);
    for (const m of misses) console.error(m);
    console.error('Fix the doc, or add the path to tests/tools/doc-paths-allow.txt with a reason.');
    process.exit(1);
  }
  // Team table parity: a row for every agent file, a file for every row.
  const claude = fs.readFileSync(path.join(ROOT, 'CLAUDE.md'), 'utf8');
  const agents = new Set(fs.readdirSync(path.join(ROOT, '.claude/agents')).filter((f) => f.endsWith('.md')).map((f) => f.replace(/\.md$/, '')));
  const rows = [...claude.matchAll(/^\| ([a-z][a-z-]*) \| (?!What lives)/gm)].map((m) => m[1]).filter((r) => !['Agent', 'Folder'].includes(r));
  const teamRows = rows.slice(0, rows.indexOf('design') < 0 ? rows.length : rows.indexOf('design'));
  const bad = [...agents].filter((a) => !teamRows.includes(a)).map((a) => `.claude/agents/${a}.md has no row in the CLAUDE.md team table`)
    .concat(teamRows.filter((r) => !agents.has(r)).map((r) => `CLAUDE.md team table row ${r} has no .claude/agents/${r}.md`));
  if (bad.length) { for (const b of bad) console.error(b); process.exit(1); }
  console.log(`doc-paths: ${checked} paths in the rules docs all exist`);
}
