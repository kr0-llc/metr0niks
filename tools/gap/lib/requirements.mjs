// Reads the design docs into a list of requirements.
// design/backlog.md: every table row is one requirement the game does not have yet (expected: missing).
// design/gdd.md: every ## or ### section is something the game already does (expected: present).
// A requirement is { id, title, rule, area, source, expect, docRef }.
import { readFileSync } from 'node:fs';

export const slug = (s) => s.toLowerCase().replace(/\(.*?\)/g, '').replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '');

function cells(line) {
  return line.trim().replace(/^\||\|$/g, '').split('|').map((c) => c.trim());
}

export function parseBacklog(text, file = 'design/backlog.md') {
  const out = [];
  let area = null; let header = null; let lab = false;   // a lab section (Metro Lab) is a lab, not the game: its rows are not gaps
  text.split('\n').forEach((line, i) => {
    const h = line.match(/^##\s+(.+)/);
    if (h) { area = h[1].trim(); header = null; lab = /\blab\b/i.test(area); return; }
    if (!line.trim().startsWith('|')) { header = null; return; }
    const c = cells(line);
    if (!header) { header = c; return; }
    if (c.every((x) => /^-+$/.test(x))) return;
    const [title, rule] = c;
    if (!title || lab) return;
    // The Contracts and Settings rows hold several features in one cell: split them so each can be scored alone.
    const parts = splitCompound(title, rule);
    for (const p of parts) {
      out.push({ id: slug(`${area}-${p.title}`), title: p.title, rule: p.rule, area, source: 'backlog', expect: 'missing', docRef: `${file}:${i + 1}` });
    }
  });
  return out;
}

function splitCompound(title, rule) {
  if (title === 'Settings') return rule.split(/,(?![^()]*\))/).map((r) => ({ title: `Settings: ${r.trim().replace(/\s*\(.*\)$/, "")}`, rule: r.trim() }));   // commas inside ( ) stay; the title drops the note
  return [{ title, rule }];
}

export function parseGdd(text, file = 'design/gdd.md') {
  const out = [];
  let top = null;
  text.split('\n').forEach((line, i) => {
    const h2 = line.match(/^##\s+(.+)/); const h3 = line.match(/^###\s+(.+)/);
    if (h2) top = h2[1].trim();
    const title = h3 ? h3[1].trim() : h2 ? h2[1].trim() : null;
    if (!title || ['Overview', 'Glossary', 'Links', 'World and story'].includes(title)) return;
    out.push({ id: slug(`gdd-${title}`), title, rule: '', area: top, source: 'gdd', expect: 'present', docRef: `${file}:${i + 1}` });
  });
  return out;
}

export function loadRequirements(root) {
  const backlog = parseBacklog(readFileSync(`${root}/design/backlog.md`, 'utf8'));
  const gdd = parseGdd(readFileSync(`${root}/design/gdd.md`, 'utf8'));
  return [...gdd, ...backlog];
}
