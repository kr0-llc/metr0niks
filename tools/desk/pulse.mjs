// The feedback pulse: one orchestrated run that Claude drives and kr0 only kicks off.
//   pull (optional)  fetch the latest player reports into the repo (a failure is noted, the run goes on)
//   triage           group the unrouted reports into triage + request groups (tools/desk/triage.mjs), committed to main
//   presort          Claude Sonnet suggests a tier and rank per group (kept beside kr0's own priority)
//   summary          Claude Sonnet writes a short pulse summary: what changed, what matters, what to do first
// State lives in the desk store (collection pulse, doc latest) so the page can poll it; it is not in git.
// kr0 stays in charge of: pulling more feedback by hand, committing to the recommendation, adjusting priorities.
import { feedbackIndex } from './feedback.mjs';
import { runClaude } from './ask.mjs';

export const SUMMARY_RULES = `You write the feedback pulse for kr0, who owns every decision on the Metr0niks game. Input: counts, recent days, the request groups with the player counts, kr0's own priorities (may be empty) and Sonnet's suggested tiers. Write a SHORT Markdown summary, at most 180 words, with these headings: "**What changed**" (one or two sentences: new reports, new groups), "**What matters now**" (the top three groups, one line each, with the number of reports), "**Recommendation**" (what to do first and what to hold, in two sentences; flag anything that is a rule question for kr0 rather than a bug), "**Watch**" (one line: a trend, a thin area, or a group with too little detail). Be concrete and plain. No tables. Write kr0 and Metr0niks with a zero.`;

const dayOf = iso => String(iso || '').slice(0, 10);
export function pulseStats(root, store, now = new Date()) {
  const idx = feedbackIndex(root), pri = store ? store.list('priorities').docs : {};
  const days = {}; for (let i = 13; i >= 0; i--) days[new Date(now.getTime() - i * 864e5).toISOString().slice(0, 10)] = 0;
  const by = (k) => idx.reports.reduce((m, r) => { const v = r[k] || 'n/a'; m[v] = (m[v] || 0) + 1; return m; }, {});
  for (const r of idx.reports) { const d = dayOf(r.received); if (d in days) days[d]++; }
  return { counts: idx.counts, lastReport: idx.lastReport, days, byGame: by('game'), byKind: by('kind'),
    groups: idx.groups.map(g => ({ id: g.id, title: g.title, kind: g.kind, game: g.game || '', owner: g.owner ? g.owner.title : '', count: g.count, mine: (pri[g.id] || {}).tier || '', suggested: (pri[g.id] || {}).suggested ? { tier: pri[g.id].suggested.tier, rank: pri[g.id].suggested.rank } : null })) };
}

export function createPulse({ root, store, steps, run = (p, o) => runClaude(p, { ...o, tools: '' }), now = () => new Date(), log = () => {} }) {
  let busy = false;
  const read = () => store.get('pulse', 'latest') || { state: 'idle' };
  const save = st => store.set('pulse', 'latest', st);
  async function go(opts, st) {
    const mark = (name, patch) => { const s = st.steps.find(x => x.name === name); Object.assign(s, patch); st.step = name; save(st); };
    const timed = async (name, fn) => { const t0 = Date.now(); mark(name, { state: 'running' }); try { const detail = await fn(); mark(name, { state: detail && detail.skipped ? 'skipped' : 'done', detail: detail ? detail.text : '', ms: Date.now() - t0 }); return detail; } catch (e) { mark(name, { state: 'failed', detail: String(e.message).slice(0, 200), ms: Date.now() - t0 }); throw e; } };
    try {
      if (opts.pull) { try { await timed('pull', async () => { await steps.pull(); return { text: 'latest reports pulled' }; }); } catch (e) { log('desk: pulse pull failed, continuing:', e.message); } } else mark('pull', { state: 'skipped', detail: 'not asked' });
      const t = await timed('triage', async () => { const r = await steps.triage(); return r.count ? { text: `${r.count} reports into ${r.groups} groups`, count: r.count } : { skipped: true, text: 'nothing new to triage', count: 0 }; });
      await timed('presort', async () => {
        const groups = feedbackIndex(root).groups, pri = store.list('priorities').docs;
        const missing = groups.filter(g => !(pri[g.id] || {}).suggested).length;
        if (!groups.length) return { skipped: true, text: 'no groups yet' };
        if (!t.count && !missing) return { skipped: true, text: 'suggestions are current' };
        const r = await steps.presort(); return { text: `${r.count} groups sorted by Sonnet` };
      });
      await timed('summary', async () => {
        const stats = pulseStats(root, store, now());
        const a = await run(`${SUMMARY_RULES}\n\n# Pulse data\n\n${JSON.stringify(stats)}`, { cwd: root });
        st.summary = String(a.text || '').trim(); st.stats = { reports: stats.counts.reports, unrouted: stats.counts.unrouted, groups: stats.counts.groups };
        return { text: 'summary written' };
      });
      st.state = 'done'; st.finishedAt = now().toISOString();
    } catch (e) { st.state = 'failed'; st.error = String(e.message).slice(0, 300); st.finishedAt = now().toISOString(); }
    finally { busy = false; save(st); }
  }
  return {
    state: read,
    busy: () => busy,
    // Returns at once with the run state; the work goes on in the background and the page polls the store.
    start(opts = {}) {
      if (busy) return { ...read(), already: true };
      busy = true;
      const st = { state: 'running', startedAt: now().toISOString(), pull: !!opts.pull, steps: ['pull', 'triage', 'presort', 'summary'].map(name => ({ name, state: 'pending' })), step: 'pull' };
      save(st);
      go({ pull: !!opts.pull }, st);
      return st;
    },
  };
}
