// Send priorities: kr0's tier on each request group goes to the crew as a commit on main, like a Submit for marks.
//   writes feedback/human/web/<date>-priorities-<time>.json (what a thread reads) and .md (what kr0 reads),
//   one entry per group kr0 sorted since the last send (a changed tier is sent again), with its owner thread from
//   feedback/routes.json, the report ids, and Sonnet's suggestion beside kr0's decision;
//   commits and pushes to main (the same retry as Submit), marks each group `sent` in the desk store, and fires the
//   routine (DESK_FIRE_URL) when one is set up. The coordinator routes the tiers to the owner threads.
import fs from 'node:fs';
import path from 'node:path';
import { feedbackIndex } from './feedback.mjs';
import { gitIn } from './submit.mjs';

const TIER_LABEL = { now: 'Now', next: 'Next', later: 'Later', none: 'Not planned' };
const ORDER = ['now', 'next', 'later', 'none'];

export function pendingPriorities(root, store) {
  const groups = feedbackIndex(root).groups, pri = store.list('priorities').docs;
  return groups.filter(g => (pri[g.id] || {}).tier && !(((pri[g.id] || {}).sent || {}).tier === pri[g.id].tier)).map(g => ({ g, p: pri[g.id] }))
    .sort((a, b) => ORDER.indexOf(a.p.tier) - ORDER.indexOf(b.p.tier) || (b.g.count || 0) - (a.g.count || 0));
}

export function createPrioritiesSender({ root, store, git = gitIn(root), fire = null, now = () => new Date(), log = () => {}, pushRetries = 5 }) {
  let busy = false;
  const fn = async function sendPriorities() {
    if (busy) throw Object.assign(new Error('a send is already running'), { status: 429 });
    const todo = pendingPriorities(root, store);
    if (!todo.length) return { ok: true, count: 0, message: 'No new priorities to send.' };
    busy = true;
    try {
      const at = now().toISOString(), day = at.slice(0, 10), hm = at.slice(11, 16).replace(':', '');
      const base = `${day}-priorities-${hm}`, dir = path.join(root, 'feedback/human/web');
      const items = todo.map(({ g, p }) => ({ id: g.id, title: g.title, kind: g.kind, game: g.game || '', scene: g.scene || '', owner: g.owner || null, tier: p.tier,
        reports: g.reports, count: g.count, summary: g.summary || '', suggested: p.suggested ? { tier: p.suggested.tier, rank: p.suggested.rank, why: p.suggested.why } : null, agreed: !!(p.suggested && p.suggested.tier === p.tier) }));
      const md = [`# kr0's feedback priorities, ${day} ${hm.slice(0, 2)}:${hm.slice(2)} UTC`, '', `${items.length} request groups sorted on the Project Desk. The tier is kr0's decision (Sonnet's suggestion is beside it). The coordinator passes each group to its owner thread.`, '']
        .concat(ORDER.flatMap(t => { const rows = items.filter(i => i.tier === t); return rows.length ? [`## ${TIER_LABEL[t]} (${rows.length})`, '', '| Group | Game | Owner | Reports | Sonnet said |', '| --- | --- | --- | --- | --- |', ...rows.map(i => `| ${i.title} (\`${i.id}\`) | ${i.game || ''}${i.scene ? ' · ' + i.scene : ''} | ${i.owner ? i.owner.title : 'coordinator routes'} | ${i.count} | ${i.suggested ? TIER_LABEL[i.suggested.tier] + (i.agreed ? ' (agreed)' : ' (kr0 changed it)') : 'n/a'} |`), ''] : []; })).join('\n');
      // By owner: the part a coordinator routes from (each owner thread gets its own groups).
      const ownerKey = i => i.owner && i.owner.thread ? i.owner.thread : '';
      const owners = [...new Set(items.map(ownerKey))];
      const byOwner = owners.map(k => { const rows = items.filter(i => ownerKey(i) === k); return { thread: k, title: k ? rows[0].owner.title : 'No owner thread yet (coordinator picks)', items: rows.map(i => ({ id: i.id, title: i.title, tier: i.tier, game: i.game, scene: i.scene, reports: i.reports })) }; });
      const routing = byOwner.map(o => `${o.title}${o.thread ? ' (' + o.thread + ')' : ''}:\n` + o.items.map(i => `- ${TIER_LABEL[i.tier]}: ${i.title} [${i.id}] reports ${i.reports.map(r => r.slice(-8)).join(', ')}`).join('\n')).join('\n\n');
      const mdFull = md + '\n## By owner\n\n' + byOwner.map(o => `### ${o.title}${o.thread ? ' (`' + o.thread + '`)' : ''}\n\n` + o.items.map(i => `- **${TIER_LABEL[i.tier]}**: ${i.title} (\`${i.id}\`)`).join('\n')).join('\n\n') + '\n';
      fs.mkdirSync(dir, { recursive: true });
      fs.writeFileSync(path.join(dir, base + '.json'), JSON.stringify({ at, status: 'new', note: 'Written by the Project Desk. The coordinator passes each owner its groups, then sets \"status\": \"received\" (and received_at) here and pushes.', by_owner: byOwner, items }, null, 2) + '\n');
      fs.writeFileSync(path.join(dir, base + '.md'), mdFull);
      const rel = [`feedback/human/web/${base}.json`, `feedback/human/web/${base}.md`];
      const br = await git(['rev-parse', '--abbrev-ref', 'HEAD']);
      if (br !== 'main') throw new Error(`the desk clone is on ${br}, not main`);
      await git(['fetch', '-q', 'origin', 'main']);
      await git(['merge', '--ff-only', '-q', 'origin/main']);
      await git(['add', '--', ...rel]);
      await git(['commit', '-q', '-m', `Feedback: kr0's priorities for ${items.length} request group(s)`]);
      for (let attempt = 1; ; attempt++) {
        try { await git(['push', '-q', 'origin', 'HEAD:main']); break; }
        catch (e) { log(`desk: priorities push try ${attempt} failed: ${e.message}`); if (attempt >= pushRetries) throw e; await git(['fetch', '-q', 'origin', 'main']); await git(['rebase', '-q', 'origin/main']); }
      }
      const commit = await git(['rev-parse', '--short', 'HEAD']);
      for (const { g, p } of todo) store.update('priorities', g.id, { sent: { tier: p.tier, at, commit, file: rel[0] } });
      let notified = 'off';
      if (fire) notified = await fire({ text: `Review Desk: kr0 sent ${items.length} feedback priorities, commit ${commit}. Read ${rel[1]} on main and pass each group to its owner thread.` });
      return { ok: true, count: items.length, file: rel[1], commit, notified, now: items.filter(i => i.tier === 'now').length, routing: `kr0 sent ${items.length} feedback priorities (commit ${commit}, ${rel[1]}). Pass each owner its groups:\n\n${routing}` };
    } finally { busy = false; }
  };
  fn.busy = () => busy;
  return fn;
}
