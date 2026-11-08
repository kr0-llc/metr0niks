// npm test: art specs follow art/README.md, and reference pages show only canon images.
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { ROOT, splitFrontMatter, loadLore } from '../../tools/rag/lib.mjs';

const STATUS = ['spec', 'drafting', 'review', 'canon', 'retired'];
const TARGET = ['concept', 'reference', 'sprite', 'texture', 'mesh', 'ui', 'key-art'];
const TOOL = ['scenario', 'gemini', 'unity', 'hand'];
const REQUIRED = ['id', 'name', 'category', 'status', 'lore_ids', 'target', 'tool', 'credit_budget', 'updated'];
const SECTIONS = ['Why', 'Look', 'Prompt', 'Runs', "kr0's marks"];
const read = p => fs.readFileSync(path.join(ROOT, p), 'utf8').replace(/\r\n/g, '\n');

export function checkSpec(rel, text, loreIds, exists = p => fs.existsSync(path.join(ROOT, p))) {
  const e = [], { fm, body } = splitFrontMatter(text);
  if (!fm) return [`${rel}: no front matter`];
  for (const k of REQUIRED) if (fm[k] === undefined || fm[k] === '') e.push(`missing ${k}`);
  if (!/^ASSET-\d{3}$/.test(fm.id || '')) e.push('id must be ASSET-NNN');
  else if (!path.basename(rel).startsWith(`${fm.id}-`)) e.push(`file name must start with ${fm.id}-`);
  if (!STATUS.includes(fm.status)) e.push(`status ${fm.status}`);
  if (!TARGET.includes(fm.target)) e.push(`target ${fm.target}`);
  if (!TOOL.includes(fm.tool)) e.push(`tool ${fm.tool}`);
  if (!(Number(fm.credit_budget) >= 0 && Number(fm.credit_budget) <= 100)) e.push('credit_budget must be 0 to 100 (more needs kr0)');
  const lore = Array.isArray(fm.lore_ids) ? fm.lore_ids : [];
  if (!lore.length) e.push('lore_ids is empty');
  for (const id of lore) if (!loreIds.has(id)) e.push(`unknown lore id ${id}`);
  for (const r of fm.reference_images || []) if (!exists(r)) e.push(`reference image missing: ${r}`);
  // kr0 2026-11-03: no mesh run without an approved 2D reference. Specs up to ASSET-041 predate the rule.
  if (fm.target === 'mesh' && fm.status !== 'retired' && Number((fm.id || '').slice(6)) > 41) {
    if (!(fm.reference_images || []).length) e.push('mesh spec needs reference_images (the approved 2D reference)');
    if (fm.reference_approved_by !== 'kr0') e.push('mesh spec needs reference_approved_by: kr0');
  }
  const canon = Array.isArray(fm.canon) ? fm.canon : [];
  if (fm.status === 'canon' && !canon.length) e.push('status canon needs files under canon:');
  if (fm.status !== 'canon' && canon.length) e.push('canon files listed but status is not canon');
  for (const c of canon) { if (!exists(c)) e.push(`canon file missing: ${c}`); if (/\/(drafts|_retired)\//.test(c)) e.push(`canon file in drafts or _retired: ${c}`); }
  for (const it of Array.isArray(fm.canon_tags) ? fm.canon_tags : []) { const f = String(it).split('|')[0].trim(); if (!canon.includes(f)) e.push(`canon_tags names a file not under canon: ${f}`); }
  if (fm.tags !== undefined && !(Array.isArray(fm.tags) && fm.tags.every(x => /^[a-z0-9][a-z0-9-]*$/.test(String(x))))) e.push('tags must be a list of lowercase words (a-z, 0-9, hyphen)');
  for (const s of SECTIONS) if (!new RegExp(`^## ${s}\\s*$`, 'm').test(body)) e.push(`missing section ## ${s}`);
  if (fm.status === 'canon' && /^## kr0's marks\s*\n+None yet/m.test(body)) e.push("canon without kr0's marks");
  return e.map(m => `${rel}: ${m}`);
}

let n = 0; const t = (name, fn) => { fn(); n++; };
const loreIds = new Set(loadLore().map(x => x.fm.id).filter(Boolean));
const specs = fs.readdirSync(path.join(ROOT, 'art/specs')).filter(f => f.endsWith('.md') && !f.startsWith('_')).map(f => `art/specs/${f}`);

t('every spec on disk is valid', () => { const errs = specs.flatMap(s => checkSpec(s, read(s), loreIds)); assert.deepEqual(errs, []); });
t('spec ids are unique', () => { const ids = specs.map(s => splitFrontMatter(read(s)).fm.id); assert.equal(new Set(ids).size, ids.length); });
t('template has every section', () => { const b = read('art/specs/_template.md'); for (const s of SECTIONS) assert.match(b, new RegExp(`^## ${s}`, 'm')); });

const good = read('art/specs/ASSET-001-breaker-concept.md');
t('a draft listed as canon is refused', () => {
  const bad = good.replace(/^status: .*$/m, 'status: canon').replace('canon: []', 'canon: [art/drafts/ASSET-001/r1/a.webp]').replace(/^## kr0's marks[\s\S]*$/m, "## kr0's marks\n\nNone yet.\n");
  const errs = checkSpec('art/specs/ASSET-001-x.md', bad, loreIds, () => true).join('\n');
  assert.match(errs, /drafts or _retired/); assert.match(errs, /kr0's marks/);
});
t('unknown lore id is refused', () => assert.match(checkSpec('art/specs/ASSET-001-x.md', good.replace('frame.breaker', 'frame.nope'), loreIds).join(), /unknown lore id/));
t('a new mesh spec without an approved reference is refused', () => {
  const m = good.replace('id: ASSET-001', 'id: ASSET-099').replace(/^target: .*$/m, 'target: mesh').replace(/^status: .*$/m, 'status: spec').replace(/^reference_images: .*$/m, 'reference_images: []');
  const errs = checkSpec('art/specs/ASSET-099-x.md', m, loreIds).join('\n');
  assert.match(errs, /reference_images/); assert.match(errs, /reference_approved_by/);
});
t('budget over 100 needs kr0', () => assert.match(checkSpec('art/specs/ASSET-001-x.md', good.replace('credit_budget: 20', 'credit_budget: 500'), loreIds).join(), /credit_budget/));

t('reference pages show only canon images', () => {
  const chars = path.join(ROOT, 'art/characters');
  for (const c of fs.readdirSync(chars)) {
    const p = path.join(chars, c, 'reference.html');
    if (!fs.existsSync(p)) continue;
    const srcs = [...fs.readFileSync(p, 'utf8').matchAll(/src="([^"]+)"/g)].map(m => m[1]).filter(s => !/^(https?:|data:)/.test(s) && !s.endsWith('.js'));
    for (const s of srcs) assert.match(s, /(^|\/)canon\//, `art/characters/${c}/reference.html shows ${s}, not a canon image`);
  }
});

t('art-director keeps its limits', () => {
  const a = read('.claude/agents/art-director.md');
  assert.match(a, /^tools: Read, Grep, Glob, Write, Edit, Bash$/m);
  for (const s of ['credit_budget', 'Never delete art', 'reference.html', '_retired/', 'Never spawn agents']) assert.ok(a.includes(s), s);
});

console.log(`art spec check: ${n} checks pass (${specs.length} specs)`);
