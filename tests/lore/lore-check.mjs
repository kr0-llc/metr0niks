// npm test: the lore bible lint passes, each lint rule fires on a broken case, and retrieval behaves.
import assert from 'node:assert/strict';
import { checkLore, buildChunks, buildIndex, search, parseYamlMap } from '../../tools/rag/lib.mjs';

let n = 0;
const t = (name, fn) => { fn(); n++; };
const entry = (fm, p, body = '## Facts\n\n- A fact.\n') => ({ path: p || `lore/terms/${fm.id}.md`, fm, body, bodyLine: 12, hasFrontMatter: true });
const base = (id, extra = {}) => ({ id, type: id.startsWith('char.') ? 'character' : id.split('.')[0], name: id.split('.')[1], status: 'proposed', summary: 'x', updated: '2026-11-02', ...extra });
const errs = (entries, content = []) => checkLore({ entries, content }).errors.join('\n');

t('the real bible passes', () => {
  const r = checkLore();
  assert.equal(r.errors.length, 0, r.errors.join('\n'));
  assert.ok(r.count >= 18);
});
t('front matter parses inline maps and lists', () => {
  const fm = parseYamlMap('id: term.x\naliases: [a, b]\nrelations:\n  - { rel: member_of, id: faction.crew }\nsummary: "A: b"');
  assert.deepEqual(fm.aliases, ['a', 'b']);
  assert.deepEqual(fm.relations, [{ rel: 'member_of', id: 'faction.crew' }]);
  assert.equal(fm.summary, 'A: b');
});
t('missing field is an error', () => assert.match(errs([entry({ ...base('term.a'), summary: '' })]), /missing summary/));
t('id must match type prefix', () => assert.match(errs([entry(base('term.a', { type: 'character' }), 'lore/terms/term.a.md')]), /must look like char\./));
t('file name must match id', () => assert.match(errs([entry(base('term.a'), 'lore/terms/other.md')]), /file name must be term.a.md/));
t('duplicate ids are an error', () => assert.match(errs([entry(base('term.a')), entry(base('term.a'), 'lore/x/term.a.md')]), /duplicate id/));
t('relation to unknown id is an error', () => assert.match(errs([entry(base('term.a', { relations: [{ rel: 'x', id: 'term.zz' }] }))]), /unknown id term.zz/));
t('relation to retired entry is an error', () => assert.match(errs([
  entry(base('term.a', { relations: [{ rel: 'x', id: 'term.b' }] })),
  entry(base('term.b', { status: 'retired' }), 'lore/_retired/term.b.md')]), /relation to retired term.b/));
t('two canon entries cannot share a name', () => assert.match(errs([
  entry(base('term.a', { status: 'canon', name: 'Ghost' })), entry(base('term.b', { status: 'canon', name: 'The Ghost' }))]), /name "The Ghost" also used/));
t('non-canon name clash is only a warning', () => {
  const r = checkLore({ entries: [entry(base('term.a', { name: 'Ghost' })), entry(base('term.b', { name: 'Ghost' }))], content: [] });
  assert.equal(r.errors.length, 0); assert.equal(r.warnings.length, 1);
});
t('_proposed holds only proposed entries', () => assert.match(errs([entry(base('term.a', { status: 'canon' }), 'lore/_proposed/term.a.md')]), /_proposed\/ must be status proposed/));
t('brand spelling needs the zero', () => assert.match(errs([entry(base('term.a'), null, '## Facts\n\n- Metroniks is great.\n')]), /Metr0niks with a zero/));
t('summary is at most 200 characters', () => assert.match(errs([entry(base('term.a', { summary: 'x'.repeat(201) }))]), /over 200/));
t('content line must be grounded', () => assert.match(errs([entry(base('term.a'))], [{ path: 'content/text/a.yaml', id: 'bark.a.1', text: 'Hi', grounded_in: [] }]), /grounded_in is empty/));
t('content line cannot cite a missing id', () => assert.match(errs([entry(base('term.a'))], [{ path: 'content/text/a.yaml', id: 'bark.a.1', text: 'Hi', grounded_in: ['term.q'] }]), /unknown id term.q/));
t('canon line cannot rest on proposed lore', () => assert.match(errs([entry(base('term.a'))], [{ path: 'content/text/a.yaml', id: 'bark.a.1', text: 'Hi', grounded_in: ['term.a'], status: 'canon' }]), /canon line grounded in proposed/));

// Retrieval
const chunks = buildChunks();
const index = buildIndex(chunks);
t('a known query finds its entry in the top 3', () => {
  const ids = search(index, 'warden command walker snipers', { k: 3 }).map(h => h.chunk.lore_id);
  assert.ok(ids.includes('enemy.warden'), ids.join(','));
});
t('retired entries are never indexed', () => assert.ok(chunks.every(c => c.status !== 'retired')));
t('canon-only search returns only canon lore and rules', () => {
  for (const h of search(index, 'crew hackers government', { k: 20, canonOnly: true })) assert.ok(h.chunk.status === 'canon' || h.chunk.kind === 'rule');
});
t('canon outranks proposed for the same text', () => {
  const mk = (id, status) => entry(base(id, { status, name: 'Signal', summary: 'the crew radio signal' }));
  const idx = buildIndex(buildChunks(undefined, { entries: [mk('term.p', 'proposed'), mk('term.c', 'canon')], content: [] }).filter(c => c.kind === 'lore'));
  assert.equal(search(idx, 'crew radio signal', { k: 1 })[0].chunk.lore_id, 'term.c');
});
console.log(`lore-check: ${n} checks pass`);
